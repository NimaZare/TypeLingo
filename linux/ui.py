"""GTK3 desktop UI for TypeLingo, matching the approved Aurora palette."""
from __future__ import annotations
import os
from pathlib import Path
import shlex
import threading
from core import DATA, CONFIG, ROOT, VERSION, normalized_exclusions, load, save
from engines import Offline, Translator, PACKS, Cancelled
from monitor import Monitor

def run(args):
    import gi
    gi.require_version("Gtk","3.0")
    gi.require_version("Atspi","2.0")
    from gi.repository import Gtk,Gdk,GLib,Gio,Atspi,GdkPixbuf
    ok,_=Gtk.init_check()
    if not ok:raise RuntimeError("A graphical desktop session is required")

    asset=ROOT/"src/TypeLingo.App/Assets"
    def icon(name,size=24):
        p=asset/(name+".png")
        try:return Gtk.Image.new_from_pixbuf(GdkPixbuf.Pixbuf.new_from_file_at_scale(str(p),size,size,True))
        except Exception:return Gtk.Image.new_from_icon_name("applications-accessories", Gtk.IconSize.BUTTON)

    class App(Gtk.Application):
        def __init__(self):
            super().__init__(application_id="ir.nimazare.TypeLingo.Smoke" if os.environ.get("TYPELINGO_SMOKE_CHILD")=="1" else "ir.nimazare.TypeLingo",flags=Gio.ApplicationFlags.HANDLES_COMMAND_LINE)
            self.p=load();self.p["enabled"]=False
            self.local=Offline();self.trans=Translator(self.local)
            self.monitor=Monitor(Atspi,GLib,lambda:self.p,self.trans,self.status,self.show_result)
            self.window=None;self.tray=None;self.status_label=None;self.status_image=None
            self.status_state="off";self.provider="";self.pack_job=None;self.progress=None
            self.progress_value=0;self.pack_label=None;self.screen_bus=None
            self.page="Home";self.started=False;self.smoke=False
        def L(self,en,fa):return fa if self.p["language"]=="fa" else en
        def do_startup(self):
            Gtk.Application.do_startup(self)
            self.hold();self.css()
            GLib.timeout_add_seconds(10,lambda:(self.local.idle(),True)[1])
        def css(self):
            css=Gtk.CssProvider()
            dark=self.p["theme"]=="dark" or (self.p["theme"]=="system" and Gtk.Settings.get_default().get_property("gtk-application-prefer-dark-theme"))
            # Aurora remains the product identity in both themes.
            bg,fg,card,border,sidebar=("#0c173c","#ffffff","#22395d","#638ac7","#15254c") if dark or self.p["theme"]=="system" else ("#eaf2ff","#15274e","#f3f7ff","#9fbce0","#d7e5fb")
            css.load_from_data(f"""
                window.typelingo {{background:{bg}; color:{fg};}}
                .sidebar {{background:{sidebar}; padding:14px;}}
                .card {{background:{card};border:1px solid {border};border-radius:16px;padding:12px;}}
                .section {{font-size:18px;font-weight:bold;}}
                .brand {{font-size:25px;font-weight:bold;color:#5faaff;}}
                .major {{font-size:21px;font-weight:bold;}}
                .subtitle {{font-size:12px;}}
                label {{color:{fg};}}
                button {{border-radius:10px;padding:8px;}}
                .nav button {{padding:9px;background-image:none;background-color:transparent;color:{fg};}}
                .nav button:hover {{background-color:{card};}}
                .nav button.active {{background-image:linear-gradient(90deg,#225aa0,#563897);color:white;}}
                .nav button.active label {{color:white;}}
                .danger {{color:#cb334f;}}
                .donate {{background-image:linear-gradient(90deg,#225aa0,#6133ae);color:white;}}
                scrolledwindow {{border:0;}}
            """.encode())
            Gtk.StyleContext.add_provider_for_screen(Gdk.Screen.get_default(),css,Gtk.STYLE_PROVIDER_PRIORITY_APPLICATION)
            self.css_provider=css
        def do_activate(self):
            self.ensure_window();self.window.show_all();self.window.present()
        def do_command_line(self,cmd):
            options=set(cmd.get_arguments()[1:])
            self.ensure_window()
            if not self.started:
                self.started=True
                if self.p["start_enabled"] and (self.p["mode"]=="offline" or self.p["online_consent"]):
                    self.activate_translation(True,ask=False)
                self.watch_lock()
            if "--quit" in options:self.shutdown();return 0
            if "--disable" in options:self.activate_translation(False,ask=False);return 0
            if "--enable" in options:self.activate_translation(True,ask=False);return 0 if self.p["enabled"] else 1
            if "--toggle" in options:self.activate_translation(not self.p["enabled"],ask=False);return 0 if self.p["enabled"] else 1
            if "--swap" in options:self.update("direction","en_fa" if self.p["direction"]=="fa_en" else "fa_en");return 0
            if "--undo" in options:return 0 if self.monitor.undo() else 1
            if "--selection" in options:return 0 if self.monitor.selection() else 1
            if "--background" not in options:self.activate()
            return 0
        def ensure_window(self):
            if self.window:return
            self.window=Gtk.ApplicationWindow(application=self,title="TypeLingo")
            self.window.set_default_size(850,620);self.window.set_resizable(False)
            self.window.get_style_context().add_class("typelingo")
            try:self.window.set_icon_from_file(str(asset/"brand.png"))
            except Exception:pass
            self.window.connect("delete-event",self.hide_or_exit)
            self.tray=Gtk.StatusIcon.new_from_file(str(asset/"gray.png"))
            self.tray.set_tooltip_text("TypeLingo · "+self.L("Disabled","خاموش"))
            self.tray.connect("activate",lambda *_: self.window.hide() if self.window.get_visible() else self.activate())
            self.tray.connect("popup-menu",self.tray_menu)
            self.render()
        def hide_or_exit(self,*_):
            # GNOME Shell may hide Gtk.StatusIcon; do not strand the user.
            if self.tray and self.tray.is_embedded():self.window.hide();return True
            self.shutdown();return True
        def shutdown(self):
            self.monitor.stop()
            if self.pack_job:self.pack_job.set()
            self.local.stop()
            if self.tray:self.tray.set_visible(False)
            self.quit()
        def watch_lock(self):
            try:
                bus=Gio.bus_get_sync(Gio.BusType.SESSION,None);self.screen_bus=bus
                for interface in ("org.freedesktop.ScreenSaver","org.gnome.ScreenSaver","org.cinnamon.ScreenSaver"):
                    bus.signal_subscribe(None,interface,"ActiveChanged",None,None,Gio.DBusSignalFlags.NONE,
                        lambda b,s,o,i,sig,params,*r:self.monitor.set_locked(params.unpack()[0]),None)
            except Exception:pass
        def tray_menu(self,tray,button,activate_time):
            menu=Gtk.Menu()
            for title,action in ((self.L("Disable" if self.p["enabled"] else "Enable","خاموش" if self.p["enabled"] else "روشن"),lambda:self.activate_translation(not self.p["enabled"])),
                (self.L("Swap languages","جابه‌جایی زبان"),lambda:self.update("direction","en_fa" if self.p["direction"]=="fa_en" else "fa_en")),
                (self.L("Cycle mode","تغییر حالت"),lambda:self.update("mode",{"auto":"online","online":"offline","offline":"auto"}[self.p["mode"]])),
                (self.L("Exit","خروج"),self.shutdown)):
                item=Gtk.MenuItem(label=title);item.connect("activate",lambda _,a=action:a());menu.append(item)
            menu.show_all();menu.popup(None,None,Gtk.StatusIcon.position_menu,tray,button,activate_time)
        def dialog(self,text,question=False):
            dialog=Gtk.MessageDialog(transient_for=self.window,modal=True,
                message_type=Gtk.MessageType.QUESTION if question else Gtk.MessageType.INFO,
                buttons=Gtk.ButtonsType.YES_NO if question else Gtk.ButtonsType.OK,text=text)
            result=dialog.run();dialog.destroy();return result==Gtk.ResponseType.YES
        def show_result(self,result,provider):
            self.activate()
            dialog=Gtk.Dialog(title=self.L("Selected-text translation","ترجمه متن انتخابی"),transient_for=self.window,modal=False)
            dialog.set_default_size(500,250);dialog.add_button(self.L("Close","بستن"),Gtk.ResponseType.CLOSE)
            view=Gtk.TextView();view.set_editable(False);view.set_wrap_mode(Gtk.WrapMode.WORD_CHAR);view.get_buffer().set_text(result)
            scroll=Gtk.ScrolledWindow();scroll.add(view);dialog.get_content_area().pack_start(scroll,True,True,8)
            dialog.get_content_area().pack_start(self.label(provider),False,False,5)
            dialog.connect("response",lambda d,*_:d.destroy());dialog.show_all()
        def consent(self):
            if self.p["online_consent"]:return True
            if self.dialog(self.L("Online translation sends eligible draft text to Google Translate and/or MyMemory. Do you allow this? You can withdraw permission in Settings. Offline mode never sends drafts.",
                "ترجمه آنلاین متن مجاز را به گوگل و/یا MyMemory ارسال می‌کند. اجازه می‌دهید؟ این مجوز در تنظیمات قابل لغو است. حالت آفلاین متن را ارسال نمی‌کند."),True):
                self.p["online_consent"]=True;save(self.p);return True
            return False
        def activate_translation(self,value,ask=True):
            if value:
                if self.p["mode"]!="offline" and not self.p["online_consent"]:
                    if not ask or not self.consent():
                        self.status("off","");return
                if self.p["mode"]=="offline" and not self.local.installed(self.p["direction"]):
                    if ask:self.dialog(self.L("Install the selected offline language pack first.","ابتدا بسته آفلاین زبان انتخابی را نصب کنید."))
                    return
                self.p["enabled"]=True
                if not self.monitor.start():
                    self.p["enabled"]=False
                    if ask:self.dialog(self.L("AT-SPI unavailable. Enable desktop accessibility and restart TypeLingo.","AT-SPI در دسترس نیست. دسترسی‌پذیری دسکتاپ را فعال کرده و برنامه را باز کنید."))
                    self.status("error","")
                else:self.status("ready","")
            else:
                self.p["enabled"]=False;self.monitor.stop();self.status("off","")
            if self.window:self.render()
        def update(self,k,v,render=True):
            self.monitor.reset()
            self.p[k]=v
            if self.p["enabled"] and (self.p["mode"]!="offline" and not self.p["online_consent"] or self.p["mode"]=="offline" and not self.local.installed(self.p["direction"])):
                self.p["enabled"]=False;self.monitor.stop();self.status("off","")
            if k=="autostart":self.autostart(v)
            save(self.p)
            if k=="theme":self.css()
            if render:self.render()
        def autostart(self,value):
            path=CONFIG.parent/"autostart/typelingo.desktop"
            if not value:path.unlink(missing_ok=True);return
            path.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
            entry=Path(os.environ.get("TYPELINGO_LAUNCHER",str(Path(__file__).resolve().parent/"typelingo.py")))
            executable=shlex.quote(str(entry)) if entry.name!="typelingo.py" else "/usr/bin/python3 "+shlex.quote(str(entry))
            path.write_text("[Desktop Entry]\nType=Application\nName=TypeLingo\nExec="+executable+" --background\nTerminal=false\n")
        def status(self,state,provider):
            self.status_state,self.provider=state,provider
            colors={"off":"gray","ready":"green","typing":"orange","working":"orange","online":"green","offline":"blue","error":"red"}
            labels={"off":self.L("Translation disabled","ترجمه خاموش است"),"ready":self.L("Ready","آماده ترجمه"),
                "typing":self.L("Typing…","در حال تایپ…"),"working":self.L("Translating…","در حال ترجمه…"),"online":self.L("Online active","آنلاین فعال"),
                "offline":self.L("Offline active","آفلاین فعال"),"error":self.L("Translation unavailable","ترجمه ناموفق")}
            title=labels.get(state,state)
            if self.status_label:self.status_label.set_text(title)
            if self.status_image:
                try:self.status_image.set_from_pixbuf(GdkPixbuf.Pixbuf.new_from_file_at_scale(str(asset/(colors.get(state,"gray")+".png")),32,32,True))
                except Exception:pass
            if self.tray:self.tray.set_from_file(str(asset/(colors.get(state,"gray")+".png")));self.tray.set_tooltip_text("TypeLingo · "+title)
        def label(self,text,cls=None,wrap=False):
            l=Gtk.Label(label=text);l.set_line_wrap(wrap);l.set_justify(Gtk.Justification.CENTER)
            if wrap:l.set_max_width_chars(62)
            if cls:l.get_style_context().add_class(cls)
            return l
        def button(self,title,action,image=None):
            b=Gtk.Button()
            if image:
                box=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=8);box.set_center_widget(self.label(title));box.pack_start(icon(image),False,False,0);b.add(box)
            else:b.set_label(title)
            b.connect("clicked",lambda _:action());return b
        def card(self,*widgets):
            c=Gtk.Box(orientation=Gtk.Orientation.VERTICAL,spacing=8)
            c.get_style_context().add_class("card")
            for w in widgets:c.pack_start(w,False,False,0)
            return c
        def combo(self,options,key):
            c=Gtk.ComboBoxText()
            for k,label in options:c.append(k,label)
            if key=="delay" and str(self.p[key]) not in [k for k,_ in options]:c.append(str(self.p[key]),str(self.p[key]/1000)+" s")
            c.set_active_id(str(self.p[key]));c.connect("changed",lambda w:self.update(key,int(w.get_active_id()) if key=="delay" else w.get_active_id()))
            return c
        def check(self,name,key):
            box=Gtk.CheckButton(label=name);box.set_active(bool(self.p[key]));box.connect("toggled",lambda w:self.update(key,w.get_active()));return box
        def go(self,page):
            self.page=page;self.render()
        def render(self):
            old=self.window.get_child()
            if old:self.window.remove(old)
            self.status_label=self.status_image=self.progress=self.pack_label=None
            outer=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=0)
            outer.set_direction(Gtk.TextDirection.LTR)
            self.window.add(outer)
            side=Gtk.Box(orientation=Gtk.Orientation.VERTICAL,spacing=10);side.set_size_request(202,-1)
            side.get_style_context().add_class("sidebar");side.get_style_context().add_class("nav")
            header=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=7);header.pack_start(icon("brand",33),False,False,0);header.pack_start(self.label("TypeLingo","major"),False,False,0)
            side.pack_start(header,False,False,0)
            for page,title,img in (("Home",self.L("Home","خانه"),"home"),("Language packs",self.L("Language packs","بسته‌های زبان"),"packs"),
                ("Settings",self.L("Settings","تنظیمات"),"settings"),("Shortcuts",self.L("Shortcuts","میانبرها"),"shortcuts"),
                ("Updates",self.L("Updates","به‌روزرسانی"),"update"),("Guide",self.L("Guide","راهنما"),"guide"),("About",self.L("About","درباره"),"about")):
                b=self.button(title,lambda p=page:self.go(p),img)
                if page==self.page:b.get_style_context().add_class("active")
                side.pack_start(b,False,False,0)
            side.pack_end(self.button("GitHub ↗",lambda:self.open_link("https://github.com/NimaZare/TypeLingo"),"git"),False,False,0)
            side.pack_end(self.button(self.L("Donate","حمایت مالی"),lambda:self.open_link("https://nimazare.ir/"),"heart"),False,False,0)
            outer.pack_start(side,False,False,0)
            scroll=Gtk.ScrolledWindow();scroll.set_policy(Gtk.PolicyType.NEVER,Gtk.PolicyType.AUTOMATIC);outer.pack_start(scroll,True,True,0)
            page=Gtk.Box(orientation=Gtk.Orientation.VERTICAL,spacing=12);page.set_margin_start(13);page.set_margin_end(13);page.set_margin_top(12);page.set_margin_bottom(12)
            scroll.add(page)
            page.set_direction(Gtk.TextDirection.RTL if self.p["language"]=="fa" else Gtk.TextDirection.LTR)
            if self.page=="Home":self.home(page)
            elif self.page=="Language packs":self.packs(page)
            elif self.page=="Settings":self.settings(page)
            elif self.page=="Shortcuts":self.shortcuts(page)
            elif self.page=="Updates":self.updates(page)
            elif self.page=="Guide":self.guide(page)
            else:self.about(page)
            outer.show_all()
            self.status(self.status_state,self.provider)
        def pack(self,page,*widgets):
            for w in widgets:page.pack_start(w,False,False,0)
        def home(self,page):
            top=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=6)
            top.set_center_widget(self.label("TypeLingo","brand"))
            top.pack_end(self.button("FA" if self.p["language"]=="en" else "EN",lambda:self.update("language","fa" if self.p["language"]=="en" else "en")),False,False,0)
            banner=Gtk.Image.new_from_pixbuf(GdkPixbuf.Pixbuf.new_from_file_at_scale(str(asset/"banner.png"),610,150,True))
            self.pack(page,top,banner)
            self.status_label=self.label("", "major");self.status_image=icon("gray",32)
            power=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=10)
            power.set_center_widget(self.status_label);power.pack_end(self.button(self.L("Enable" if not self.p["enabled"] else "Disable","روشن" if not self.p["enabled"] else "خاموش"),lambda:self.activate_translation(not self.p["enabled"]),"power"),False,False,0);power.pack_start(self.status_image,False,False,0)
            self.pack(page,self.card(power,self.label(self.L("Translate after typing pauses","ترجمه پس از مکث تایپ"))))
            modes=Gtk.Grid(column_spacing=8,column_homogeneous=True)
            modes.attach(self.card(self.label(self.L("Typing delay","مکث تایپ")),self.combo([(str(x),str(x/1000)+" s") for x in (300,500,750,1000,1500,2000,3000,5000)],"delay")),0,0,1,1)
            modes.attach(self.card(self.label(self.L("Translation mode","حالت ترجمه")),self.combo([("auto","⚡ "+self.L("Automatic","خودکار")),("online","🌐 "+self.L("Online","آنلاین")),("offline","📦 "+self.L("Offline","آفلاین"))],"mode")),1,0,1,1)
            modes.attach(self.card(self.label(self.L("Direction","جهت ترجمه")),self.combo([("fa_en","🇮🇷 → 🇬🇧"),("en_fa","🇬🇧 → 🇮🇷")],"direction")),2,0,1,1)
            self.pack(page,modes)
            provider={"auto":"Google / MyMemory","google":"Google Translate","mymemory":"MyMemory"}[self.p["route"]]
            self.pack(page,self.card(self.label(self.L("Translation engine","موتور ترجمه")+": "+("Argos Offline" if self.p["mode"]=="offline" else provider)),
               self.label(self.L("Offline pack","بسته آفلاین")+": "+self.L("Installed","نصب شده") if self.local.installed(self.p["direction"]) else self.L("Offline pack not installed","بسته آفلاین نصب نشده است"))))
            self.pack(page,self.card(self.label(self.L("Quick shortcuts","میانبرها"),"section"),self.button(self.L("Configure desktop shortcuts","تنظیم میانبرهای دسکتاپ"),lambda:self.go("Shortcuts"),"keys")))
        def packs(self,page):
            self.pack(page,self.label(self.L("Language packs","بسته‌های زبان"),"section"))
            for k in PACKS:
                box=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=5)
                for title,action in ((self.L("Download / resume","دانلود / ادامه"),lambda k=k:self.install_pack(k)),
                    (self.L("Import","وارد کردن"),lambda k=k:self.import_pack(k)),(self.L("Remove","حذف"),lambda k=k:self.remove_pack(k))):
                    box.pack_start(self.button(title,action),True,True,0)
                self.pack(page,self.card(self.label(("Persian → English" if k=="fa_en" else "English → Persian")+" · "+(self.L("Installed","نصب شده") if self.local.installed(k) else self.L("Not installed","نصب نشده"))),
                  self.label(str(round(PACKS[k][0]/1_000_000))+" MB"),box))
            self.progress=Gtk.ProgressBar();self.progress.set_fraction(self.progress_value/100);self.progress.set_show_text(True)
            self.pack_label=self.label(self.L("Paused downloads can be resumed.","دانلود متوقف شده قابل ادامه است."),wrap=True)
            self.pack(page,self.progress,self.pack_label,self.button(self.L("Pause current download","مکث دانلود"),lambda:self.pack_job.set() if self.pack_job else None))
            self.pack(page,self.label(self.L("Offline requires the optional Python runtime; installation instructions are in the Linux guide.","برای ترجمه آفلاین، نصب محیط اختیاری پایتون طبق راهنمای لینوکس لازم است."),wrap=True))
        def import_pack(self,k):
            d=Gtk.FileChooserDialog(title=self.L("Choose a verified .argosmodel pack","فایل بسته زبان"),parent=self.window,action=Gtk.FileChooserAction.OPEN)
            d.add_buttons(Gtk.STOCK_CANCEL,Gtk.ResponseType.CANCEL,Gtk.STOCK_OPEN,Gtk.ResponseType.OK)
            name=d.get_filename() if d.run()==Gtk.ResponseType.OK else None;d.destroy()
            if name:self.install_pack(k,name)
        def install_pack(self,k,filename=None):
            if self.pack_job:return
            self.pack_job=threading.Event();job=self.pack_job
            def progress(value):
                self.progress_value=value
                if self.progress:self.progress.set_fraction(value/100)
                return False
            def done(message):
                self.pack_job=None
                if self.page=="Language packs":self.render()
                if self.pack_label:self.pack_label.set_text(message)
                return False
            def task():
                try:self.local.install(k,filename,lambda v:GLib.idle_add(progress,v),lambda:not job.is_set());message=self.L("Pack ready","بسته آماده است")
                except Cancelled:message=self.L("Paused","متوقف شده")
                except Exception:message=self.L("Download/import failed; check network, file and space.","دانلود/وارد کردن ناموفق بود؛ شبکه، فایل و فضا را بررسی کنید.")
                GLib.idle_add(done,message)
            threading.Thread(target=task,daemon=True).start()
        def remove_pack(self,k):
            if self.pack_job:return
            if not self.dialog(self.L("Delete the selected language pack?","بسته انتخابی حذف شود؟"),True):return
            self.activate_translation(False)
            self.local.remove(k);self.render()
        def settings(self,page):
            self.pack(page,self.label(self.L("Settings","تنظیمات"),"section"),
              self.card(self.label(self.L("Language / theme","زبان / پوسته")),
                self.combo([("en","English"),("fa","فارسی")],"language"),self.combo([("system",self.L("System","سیستم")),("dark",self.L("Dark","تیره")),("light",self.L("Light","روشن"))],"theme")),
              self.card(self.label(self.L("Online provider","موتور آنلاین")),self.combo([("auto","Google / MyMemory"),("google","Google"),("mymemory","MyMemory")],"route"),
                self.button(self.L("Revoke online authorization" if self.p["online_consent"] else "Authorize online translation","لغو مجوز آنلاین" if self.p["online_consent"] else "مجوز آنلاین"),lambda:self.update("online_consent",False) if self.p["online_consent"] else (self.consent() and self.render()))),
              self.card(self.check(self.L("Start with desktop login","اجرا با ورود به دسکتاپ"),"autostart"),
                self.check(self.L("Activate translation at startup","ترجمه هنگام اجرا"),"start_enabled"),
                self.check(self.L("Battery saver","صرفه‌جویی باتری"),"battery_saver")))
            entry=Gtk.Entry();entry.set_text(", ".join(self.p["excluded"]));entry.set_placeholder_text("app-name, other-app")
            self.pack(page,self.card(self.label(self.L("Excluded applications (exact executable names)","برنامه‌های مستثنا (نام دقیق فایل اجرایی)")),
               entry,self.button(self.L("Save exclusions","ذخیره استثناها"),lambda:self.update("excluded",normalized_exclusions(entry.get_text())))))
        def shortcuts(self,page):
            self.pack(page,self.label(self.L("Desktop shortcuts","میانبرهای دسکتاپ"),"section"),
                self.label(self.L("Add these commands in your desktop keyboard-shortcut settings. TypeLingo does not hook all keys; the desktop handles shortcuts. Use the launcher path from your installation.","این فرمان‌ها را در تنظیمات میانبرهای دسکتاپ ثبت کنید. TypeLingo کلیدها را شنود نمی‌کند. از مسیر اجرا در بسته نصب استفاده کنید."),wrap=True))
            for title,cmd in ((self.L("Enable","فعال"),"enable"),(self.L("Disable","غیرفعال"),"disable"),(self.L("Toggle","تغییر وضعیت"),"toggle"),
                (self.L("Swap","جابه‌جایی زبان"),"swap"),(self.L("Undo last translation","بازگردانی آخرین ترجمه"),"undo"),(self.L("Translate selected text","ترجمه متن انتخابی"),"selection")):
                entry=Gtk.Entry();entry.set_editable(False);entry.set_text("typelingo --"+cmd)
                self.pack(page,self.card(self.label(title),entry))
        def open_link(self,url):
            Gtk.show_uri_on_window(self.window,url,Gdk.CURRENT_TIME)
        def updates(self,page):
            self.pack(page,self.label(self.L("Updates","به‌روزرسانی"),"section"),self.card(self.label("TypeLingo "+VERSION),
               self.label(self.L("Official packages are built automatically on GitHub Actions. The release page contains checksums and packages. No automatic executable installation.","بسته‌های رسمی توسط GitHub Actions ساخته می‌شوند. برای دریافت و بررسی هش، به صفحه انتشار بروید."),wrap=True),
               self.button(self.L("Open official releases","انتشارهای رسمی"),lambda:self.open_link("https://github.com/NimaZare/TypeLingo/releases"))))
        def guide(self,page):
            self.pack(page,self.label(self.L("Guide","راهنما"),"section"))
            notes=[("gray",self.L("Disabled","خاموش")),("orange",self.L("Typing / translating","تایپ / ترجمه")),("green",self.L("Ready / online","آماده / آنلاین")),
              ("blue",self.L("Offline active","آفلاین فعال")),("red",self.L("Error until next change","خطا تا تغییر بعدی"))]
            for img,title in notes:
                row=Gtk.Box(orientation=Gtk.Orientation.HORIZONTAL,spacing=10);row.pack_start(icon(img,26),False,False,0);row.pack_start(self.label(title),False,False,0)
                self.pack(page,self.card(row))
            self.pack(page,self.card(self.label(self.L("Automatic: Google, then MyMemory, then optional local Argos if available. Online: configured online provider only. Offline: installed CPU model only.","خودکار: گوگل، سپس MyMemory، سپس آرگوس در صورت نصب. آنلاین: فقط موتور آنلاین انتخابی. آفلاین: صرفاً مدل محلی."),wrap=True)),
              self.card(self.label(self.L("Linux supports compatible AT-SPI plain text fields only. Passwords, sensitive metadata, terminals, browsers and code editors are skipped. Wayland coverage varies; no forced keystrokes or clipboard.","لینوکس فقط کادرهای متنی سازگار با AT-SPI را پشتیبانی می‌کند. رمز، اطلاعات حساس، ترمینال، مرورگر و ویرایشگر کد مستثنا هستند. پوشش Wayland متغیر است."),wrap=True)))
        def about(self,page):
            self.pack(page,self.card(icon("brand",82),self.label("TypeLingo "+VERSION,"brand"),self.label("Think in your language. Type in any language."),
               self.label(self.L("MIT License · free and open source","مجوز MIT · آزاد و متن‌باز")),self.button("Nima Zare · nimazare.ir",lambda:self.open_link("https://nimazare.ir/"))),
               self.card(icon("windows",38),self.label("Windows 10 / 11 · x64")),
               self.card(icon("linux",38),self.label("Linux x64 · GTK / AT-SPI preview"),self.label(self.L("Compatible accessible fields; see Linux guide","کادرهای سازگار؛ راهنمای لینوکس"))),
               self.card(icon("macos",38),self.label("macOS · "+self.L("Coming soon","به‌زودی"))))

    app=App()
    if "--smoke-test" in args:
        from smoke import run_smoke
        return run_smoke(app,Gtk,GLib,Atspi)
    return app.run(["typelingo"]+args)
