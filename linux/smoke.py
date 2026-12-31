"""CI acceptance: real separate GTK process and AT-SPI replacement.
Uses a deterministic translator in this safety-integration test; separate CI
tests run both pinned actual translation engines (never present this as real
model inference).
"""
import subprocess
import sys
from pathlib import Path

class SyntheticTranslator:
    def __init__(self):self.calls=[]
    def execute(self,plan,p,current):
        self.calls.append(plan.undo)
        if plan.undo!="سلام دوست من":raise AssertionError("unexpected draft")
        if not current():raise RuntimeError("cancelled")
        return "Synthetic translation result","Test adapter"

def run_smoke(app,Gtk,GLib,Atspi):
    app.register(None)
    app.ensure_window()
    app.window.show_all()
    for lang in ("fa","en"):
        app.p["language"]=lang
        for page in ("Home","Language packs","Settings","Shortcuts","Updates","Guide","About"):
            app.page=page;app.render()
    app.p.update(enabled=True,mode="offline",delay=400)
    translator=SyntheticTranslator();app.monitor.translate=translator
    app.monitor.diagnostic=lambda reason:print("AT-SPI smoke:",reason,flush=True)
    if not app.monitor.start():
        print("AT-SPI listener registration failed",file=sys.stderr);return 1
    app.window.hide()
    fixture=subprocess.Popen([sys.executable,str(Path(__file__).resolve().parent/"fixture.py")])
    outcome=[1]
    def poll():
        code=fixture.poll()
        if code is None:return True
        outcome[0]=0 if code==0 and translator.calls==["سلام دوست من"] else 1
        print("AT-SPI smoke: fixture exit =",code,"provider call count =",len(translator.calls),flush=True)
        Gtk.main_quit();return False
    GLib.timeout_add(100,poll)
    def timeout():
        if fixture.poll() is None:fixture.terminate()
        Gtk.main_quit();return False
    GLib.timeout_add_seconds(15,timeout)
    try:Gtk.main()
    finally:
        if fixture.poll() is None:fixture.terminate();fixture.wait(timeout=3)
        app.monitor.stop();app.local.stop()
        app.window.destroy()
    if outcome[0]==0:print("GTK UI (both locales/all pages), native AT-SPI focused replacement, end caret and password refusal passed.")
    else:print("GTK/AT-SPI smoke acceptance failed.",file=sys.stderr)
    return outcome[0]
