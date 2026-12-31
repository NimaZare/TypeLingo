"""AT-SPI event-driven external focused field adapter; no keyboard hooks, clipboard, or synthetic key presses."""
from __future__ import annotations
import os
from pathlib import Path
import threading
from core import Draft, MAX_LENGTH, metadata_safe, protected

class Monitor:
    EVENTS=("object:state-changed:focused","object:text-changed","window:deactivate","window:activate")
    def __init__(self,Atspi,GLib,preferences,translate,status,show_result=None):
        self.A,self.G=Atspi,GLib
        self.prefs,self.translate,self.status=preferences,translate,status
        self.show_result=show_result
        self.listener=None;self.registered=[]
        self.focus=None;self.draft=None;self.timer=0;self.cancel=None;self.writing=None
        self.screen_locked=False
        # A diagnostic callback is installed only by the explicit synthetic smoke test.
        # Messages are fixed reason codes; no accessible names, values, or drafts.
        self.diagnostic=None
    def start(self):
        if self.listener:return True
        try:
            self.A.init()
            self.listener=self.A.EventListener.new(self.on_event)
            for event in self.EVENTS:
                if not self.listener.register(event):raise RuntimeError("AT-SPI registration failed")
                self.registered.append(event)
            return True
        except Exception:
            self.stop();return False
    def stop(self):
        self.reset()
        if self.listener:
            for e in self.registered:
                try:self.listener.deregister(e)
                except Exception:pass
        self.registered=[];self.listener=None
    def reset(self,keep_focus=False):
        if self.timer:self.G.source_remove(self.timer);self.timer=0
        if self.cancel:self.cancel.set();self.cancel=None
        if not keep_focus:
            self.focus=None;self.draft=None;self.writing=None
    def set_locked(self,locked):
        self.screen_locked=bool(locked)
        if locked:self.reset()
    def trace(self,reason):
        if self.diagnostic is not None:self.diagnostic(reason)
    def reject(self,reason):
        self.trace("reject:"+reason)
        return None
    def valid(self,field):
        """Prove eligibility and active/focused state without reading text."""
        if not self.prefs()["enabled"] or self.screen_locked or field is None:return self.reject("disabled-locked-no-field")
        try:
            stage="clear-cache"
            field.clear_cache()
            stage="process-id"
            pid=field.get_process_id()
            if pid<=0 or pid==os.getpid():return self.reject("same-or-invalid-pid")
            stage="proc-owner"
            if os.stat(f"/proc/{pid}").st_uid!=os.getuid():return self.reject("foreign-user")
            stage="proc-executable"
            exe=Path(os.readlink(f"/proc/{pid}/exe")).name.lower()
            stage="application"
            app=field.get_application()
            appname=app.get_name().strip().lower()
            if not exe or not appname:return self.reject("empty-app-identity")
            exclusions=self.prefs()["excluded"]
            if exe in exclusions or appname in exclusions:return self.reject("app-excluded")
            stage="role"
            role=field.get_role()
            if role not in (self.A.Role.ENTRY,self.A.Role.TEXT):return self.reject("not-entry-or-text")
            stage="states"
            states=field.get_state_set();st=self.A.StateType
            missing=[name for name in ("FOCUSED","EDITABLE","SENSITIVE","SHOWING","VISIBLE","ENABLED") if not states.contains(getattr(st,name))]
            if missing:return self.reject("missing-state:"+",".join(missing))
            if any(states.contains(x) for x in (st.DEFUNCT,st.READ_ONLY,st.STALE)):return self.reject("defunct-readonly-stale")
            stage="metadata"
            attributes=field.get_attributes()
            if not isinstance(attributes,dict):return self.reject("metadata-not-dict")
            name=(field.get_name() or "")+"\n"+(field.get_description() or "")
            identifiable=bool(name.strip())
            if not metadata_safe(name,attributes,exe) or not metadata_safe(appname,{},appname):return self.reject("sensitive-metadata-or-app")
            # Label relations may expose a password/phone/address descriptor
            # not present in the editable object's own metadata.
            stage="label-relations"
            for relation in field.get_relation_set():
                if relation.get_relation_type() in (self.A.RelationType.LABELLED_BY,self.A.RelationType.DESCRIBED_BY):
                    for i in range(min(relation.get_n_targets(),12)):
                        item=relation.get_target(i)
                        label=item.get_name() or ""
                        if not metadata_safe(label,{},exe):return self.reject("sensitive-label")
                        identifiable|=bool(label.strip())
            if not identifiable:return self.reject("unnamed-field")
            stage="ancestry"
            node=field
            active=False
            for _ in range(32):
                if node is None:break
                node.clear_cache()
                r=node.get_role()
                if r in (self.A.Role.TERMINAL,self.A.Role.PASSWORD_TEXT):return self.reject("sensitive-ancestor")
                if r in (self.A.Role.FRAME,self.A.Role.WINDOW,self.A.Role.DIALOG):
                    if node.get_state_set().contains(st.ACTIVE):active=True
                if r==self.A.Role.APPLICATION:break
                node=node.get_parent()
            if not active:return self.reject("no-active-window")
            stage="interfaces"
            text=field.get_text_iface()
            edit=field.get_editable_text_iface()
            if text is None or edit is None:return self.reject("missing-interfaces")
            self.trace("eligible-field")
            return text,edit
        except Exception as error:
            return self.reject("exception:"+stage+":"+type(error).__name__)
    def read(self,field):
        pair=self.valid(field)
        if pair is None:return None
        try:
            text,_=pair
            count=text.get_character_count()
            if count<0 or count>MAX_LENGTH:return self.reject("invalid-text-length")
            # PyGObject Accessible implements several interfaces. Its
            # deprecated zero-argument Accessible.get_text shadows Text.get_text
            # in the MRO, so dispatch explicitly to the Text interface.
            value=self.A.Text.get_text(text,0,count)
            return value if isinstance(value,str) and len(value)==count else self.reject("inconsistent-text-count")
        except Exception as error:return self.reject("read-exception:"+type(error).__name__)
    def on_event(self,event,*_):
        # Intentionally never inspect event.any_data (which can contain text).
        try:
            kind=event.type.lower();src=event.source
            if self.diagnostic is not None:
                event_kind=next((k for k in self.EVENTS if kind.startswith(k)),"other")
                self.trace("event:"+event_kind)
            if not self.prefs()["enabled"]:return
            if kind.startswith("window:"):
                self.reset();return
            if kind.startswith("object:state-changed:focused"):
                if bool(event.detail1):
                    if src!=self.focus:
                        self.reset()
                        if self.valid(src):
                            self.focus=src;self.draft=Draft(self.prefs()["direction"])
                elif src==self.focus:self.reset()
                return
            if not kind.startswith("object:text-changed"):return
            if self.valid(src) is None:
                if src==self.focus:self.reset()
                return
            if src!=self.focus:
                self.reset();self.focus=src;self.draft=Draft(self.prefs()["direction"])
            self.reset(keep_focus=True)
            if self.writing is None:self.status("typing","")
            self.timer=self.G.timeout_add(self.prefs()["delay"],self.on_pause)
        except Exception as error:self.trace("event-exception:"+type(error).__name__);self.reset()
    def on_pause(self):
        self.timer=0
        self.trace("pause")
        field=self.focus
        current=self.read(field)
        if current is None:self.reset();return False
        if self.writing is not None and current==self.writing:
            self.writing=None;self.trace("own-write");return False
        self.writing=None
        if protected(current):self.trace("protected-draft");self.draft.clear();self.status("ready","");return False
        if self.draft is None:self.trace("no-draft");return False
        plan=self.draft.plan(current)
        if plan is None:self.trace("no-translation-plan");self.status("ready","");return False
        snapshot=self.prefs().copy()
        # If selected text exists or the cursor is not at the end, keep the
        # user's ongoing editing untouched. Explicit selection is separate.
        pair=self.valid(field)
        if pair is None:return False
        try:
            text=pair[0]
            if text.get_n_selections()>0 or text.get_caret_offset()!=len(current):
                self.trace("selection-or-caret-not-end");self.status("ready","");return False
        except Exception as error:self.trace("caret-read-exception:"+type(error).__name__);return False
        cancel=threading.Event()
        self.cancel=cancel
        self.trace("translation-dispatched");self.status("working","")
        def task():
            try: result,provider=self.translate.execute(plan,snapshot,lambda:not cancel.is_set())
            except Exception:
                self.G.idle_add(self.failed,cancel);return
            self.G.idle_add(self.apply,field,current,plan,result,provider,cancel)
        threading.Thread(target=task,daemon=True).start()
        return False
    def failed(self,cancel):
        self.trace("translation-failed")
        if not cancel.is_set() and self.cancel is cancel:
            self.cancel=None;self.status("error","")
        return False
    def apply(self,field,original,plan,result,provider,cancel):
        if cancel.is_set() or self.cancel is not cancel or field!=self.focus:self.trace("apply-stale");return False
        self.cancel=None
        if self.read(field)!=original:self.trace("apply-value-changed");return False
        pair=self.valid(field)
        if pair is None:return False
        text,edit=pair
        try:
            if text.get_n_selections()>0 or text.get_caret_offset()!=len(original):self.trace("apply-caret-or-selection-changed");return False
            if result!=original:
                self.writing=result # queued follow-on events will skip this value.
                if not edit.set_text_contents(result):raise RuntimeError("Field rejected replacement")
                self.draft.commit(plan,result)
                if not text.set_caret_offset(len(result)):raise RuntimeError("Caret move rejected")
            else:self.draft.commit(plan,result)
            self.trace("replacement-completed");self.status("offline" if "Argos" in provider else "online",provider)
        except Exception as error:self.trace("apply-exception:"+type(error).__name__);self.status("error","")
        return False
    def undo(self):
        field=self.focus
        if self.draft is None:return False
        current=self.read(field)
        if current is None:return False
        original=self.draft.undo(current)
        if original is None:return False
        pair=self.valid(field)
        if not pair:return False
        try:
            self.reset(keep_focus=True)
            self.writing=original
            if not pair[1].set_text_contents(original):return False
            pair[0].set_caret_offset(len(original))
            self.draft.clear()
            self.status("ready","")
            return True
        except Exception:return False
    def selection(self):
        if self.show_result is None:return False
        field=self.focus
        pair=self.valid(field)
        if pair is None:return False
        try:
            text=pair[0]
            if text.get_n_selections()!=1:return False
            whole=self.read(field)
            if whole is None or protected(whole):return False
            region=self.A.Text.get_selection(text,0)
            start,end=region.start_offset,region.end_offset
            if start<0 or end<=start or end>len(whole):return False
            selected=whole[start:end]
            snapshot=self.prefs().copy()
            self.reset(keep_focus=True)
            cancel=threading.Event();self.cancel=cancel
            self.status("working","")
            def apply_selected(result,provider):
                if cancel.is_set() or self.cancel is not cancel or self.read(field)!=whole:return False
                self.cancel=None
                now=self.valid(field)
                if not now:return False
                try:
                    region=self.A.Text.get_selection(now[0],0)
                    if (region.start_offset,region.end_offset)!=(start,end):return False
                    self.status("offline" if "Argos" in provider else "online",provider)
                    self.show_result(result,provider)
                except Exception:self.status("error","")
                return False
            def task():
                try:result,provider=self.translate.translate(selected,snapshot,lambda:not cancel.is_set())
                except Exception:self.G.idle_add(self.failed,cancel);return
                self.G.idle_add(apply_selected,result,provider)
            threading.Thread(target=task,daemon=True).start()
            return True
        except Exception:return False
