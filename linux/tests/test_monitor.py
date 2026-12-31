"""Synthetic adapter policy tests; actual GTK/AT-SPI integration is --smoke-test."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import threading
import os
import unittest
from types import SimpleNamespace as NS
from unittest.mock import Mock,patch
from monitor import Monitor
from core import Draft,DEFAULT

S=NS(FOCUSED="f",EDITABLE="e",SENSITIVE="s",SHOWING="sh",VISIBLE="v",ENABLED="en",DEFUNCT="d",READ_ONLY="ro",STALE="st",ACTIVE="a")
R=NS(ENTRY="entry",TEXT="text",TERMINAL="terminal",PASSWORD_TEXT="password",FRAME="frame",WINDOW="window",DIALOG="dialog",APPLICATION="app")
RT=NS(LABELLED_BY="label",DESCRIBED_BY="desc")
class TextInterface:
    @staticmethod
    def get_text(field,start,end):
        field.reads+=1
        return field.value[start:end]
    @staticmethod
    def get_selection(field,index):
        return field.selection
class Field:
    def __init__(self,name="Message",role="text",value="سلام"):
        self.name=name;self.role=role;self.value=value;self.attrs={};self.active=True;self.focused=True
        self.editable=True;self.reads=0;self.writes=[];self.caret=len(value);self.set_caret_ok=True
    def clear_cache(self):pass
    def get_role(self):return self.role
    def get_process_id(self):return 99999
    def get_application(self):return NS(get_name=lambda:"demo")
    def get_name(self):return self.name
    def get_description(self):return ""
    def get_attributes(self):return self.attrs
    def get_relation_set(self):return []
    def get_state_set(self):
        states={"s","sh","v","en"}
        if self.focused:states.add("f")
        if self.editable:states.add("e")
        return NS(contains=lambda v:v in states)
    def get_parent(self):
        return NS(clear_cache=lambda:None,get_role=lambda:"frame",
            get_state_set=lambda:NS(contains=lambda v:v=="a" and self.active),get_parent=lambda:None)
    def get_text_iface(self):return self
    def get_editable_text_iface(self):return self
    def get_character_count(self):return len(self.value)
    # PyGObject Accessible.get_text shadows the actual Text interface.
    # Calling this zero-argument method with offsets must fail, just like GI.
    def get_text(self):return self
    def get_selection(self):return self
    def get_n_selections(self):return 0
    def get_caret_offset(self):return self.caret
    def set_text_contents(self,result):self.value=result;self.writes.append(result);return True
    def set_caret_offset(self,off):self.caret=off;return self.set_caret_ok

class MonitorTests(unittest.TestCase):
    def setUp(self):
        self.p=DEFAULT.copy();self.p.update(enabled=True,mode="offline")
        self.G=Mock()
        self.m=Monitor(NS(StateType=S,Role=R,RelationType=RT,Text=TextInterface),self.G,lambda:self.p,Mock(),Mock())
        self.exe=patch("monitor.os.readlink",return_value="/usr/bin/chat")
        self.exe.start()
        self.owner=patch("monitor.os.stat",return_value=NS(st_uid=os.getuid()))
        self.owner.start()
    def tearDown(self):self.owner.stop();self.exe.stop()
    def test_named_editable_field(self):
        f=Field();self.assertEqual(self.m.read(f),"سلام");self.assertEqual(f.reads,1)
    def test_dispatch_uses_text_interface_not_accessible_shadow(self):
        f=Field()
        with self.assertRaises(TypeError):f.get_text(0,4)
        self.assertEqual(self.m.read(f),"سلام")
        self.assertEqual(f.reads,1)
    def test_unsafe_fields_never_read(self):
        for f in (Field(name="Password"),Field(name=""),Field(role=R.PASSWORD_TEXT),Field(role=R.TERMINAL)):
            self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
        for property in ("focused","editable","active"):
            f=Field();setattr(f,property,False)
            self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
        f=Field();f.attrs={"input-purpose":"phone"}
        self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
    def test_other_uid_rejected(self):
        f=Field()
        with patch("monitor.os.stat",return_value=NS(st_uid=os.getuid()+1)):
            self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
    def test_exclusions_and_lock(self):
        f=Field();self.p["excluded"]=["chat"]
        self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
        self.p["excluded"]=[];self.m.set_locked(True)
        self.assertIsNone(self.m.read(f));self.assertEqual(f.reads,0)
    def test_replacement_revalidation_and_caret(self):
        f=Field();self.m.focus=f;self.m.draft=Draft("fa_en");p=self.m.draft.plan(f.value)
        cancel=threading.Event();self.m.cancel=cancel
        self.m.apply(f,"سلام",p,"Hello","Argos",cancel)
        self.assertEqual(f.writes,["Hello"]);self.assertEqual(f.caret,5);self.assertEqual(self.m.draft.undo("Hello"),"سلام")
    def test_stale_focus_or_cancel_no_write(self):
        f=Field();self.m.focus=f;self.m.draft=Draft("fa_en");p=self.m.draft.plan(f.value)
        for scenario in ("cancel","focus","value","unfocus"):
            f.value="سلام";f.focused=True;self.m.focus=f
            c=threading.Event();self.m.cancel=c
            if scenario=="cancel":c.set()
            elif scenario=="focus":self.m.focus=Field()
            elif scenario=="value":f.value="سلام!"
            else:f.focused=False
            self.m.apply(f,"سلام",p,"Hello","Argos",c)
            self.assertEqual(f.writes,[])
    def test_undo_preserved_when_caret_fails(self):
        f=Field();f.set_caret_ok=False;self.m.focus=f;self.m.draft=Draft("fa_en")
        p=self.m.draft.plan(f.value);c=threading.Event();self.m.cancel=c
        self.m.apply(f,"سلام",p,"Hello","Argos",c)
        self.assertEqual(self.m.draft.undo("Hello"),"سلام")

if __name__=="__main__":unittest.main()
