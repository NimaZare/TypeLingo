"""Standalone GTK text fixture for *real AT-SPI* smoke tests. Never installed as a desktop application."""
import sys
import gi
gi.require_version("Gtk","3.0")
from gi.repository import Gtk,GLib

SOURCE="سلام دوست من"
EXPECTED="Synthetic translation result"
PASSWORD="رمز آزمایشی" 
win=Gtk.Window(title="TypeLingo acceptance fixture")
win.set_default_size(480,180)
box=Gtk.Box(orientation=Gtk.Orientation.VERTICAL,spacing=9);win.add(box)
normal=Gtk.Entry();normal.get_accessible().set_name("Message")
password=Gtk.Entry();password.set_visibility(False);password.get_accessible().set_name("Password")
box.pack_start(Gtk.Label(label="Message"),False,False,0);box.pack_start(normal,False,False,0)
box.pack_start(Gtk.Label(label="Password"),False,False,0);box.pack_start(password,False,False,0)
state=[False,1]
def quit_with(code):
    state[1]=code;Gtk.main_quit();return False
win.connect("destroy",lambda *_:Gtk.main_quit() if Gtk.main_level() else None)
def write_password():
    password.grab_focus();password.set_text(PASSWORD);password.set_position(-1)
    print("fixture: password focus =",password.has_focus(),"window active =",win.is_active(),flush=True)
    GLib.timeout_add(950,lambda:quit_with(0 if password.get_text()==PASSWORD and normal.get_text()==EXPECTED else 1));return False
def poll():
    if normal.get_text()==EXPECTED:
        if normal.get_position()!=len(EXPECTED):print("fixture: replacement observed; caret assertion failed",flush=True);return quit_with(1)
        if not state[0]:state[0]=True;GLib.timeout_add(250,write_password)
        return False
    return True
def enter_text():
    normal.grab_focus();normal.set_text(SOURCE);normal.set_position(-1)
    print("fixture: normal focus =",normal.has_focus(),"window active =",win.is_active(),"caret-at-end =",normal.get_position()==len(SOURCE),flush=True)
    GLib.timeout_add(100,poll);return False
win.show_all();normal.grab_focus();win.present()
GLib.timeout_add(800,enter_text);GLib.timeout_add_seconds(9,lambda:(print("fixture: timeout; replacement observed =",state[0],flush=True),quit_with(1))[1])
Gtk.main();win.destroy()
print("Native focused edit, caret and password guard: "+("passed" if state[1]==0 else "failed"),flush=True)
sys.exit(state[1])
