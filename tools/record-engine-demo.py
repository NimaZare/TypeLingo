#!/usr/bin/env python3
"""Record a public sample using the real Linux TypeLingo monitor and translator.

This is a synthetic field-adapter integration test, not a screen recording or
evidence of AT-SPI compatibility. It executes only a fixed, nonprivate sample
and requires explicit consent before its online provider request. On Debian/
Ubuntu, use system Python with python3-gi. Output is timestamped JSON lines.
"""
from __future__ import annotations
import argparse
import json
from pathlib import Path
import sys
import tempfile
import time
from types import SimpleNamespace

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--allow-online", action="store_true",
                    help="Allow the fixed demonstration phrase to be sent to the configured online providers")
args = parser.parse_args()
if not args.allow_online:
    parser.error("The public demo phrase is sent online; rerun with --allow-online to consent.")

from gi.repository import GLib
root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / "linux"))
from core import DEFAULT
from engines import Offline, Translator
from monitor import Monitor

sample = "سلام، امیدوارم روز خوبی داشته باشی."
started = time.monotonic()
events = []
def emit(kind, **data):
    event = dict(t=round(time.monotonic()-started, 3), kind=kind, **data)
    events.append(event)
    print(json.dumps(event, ensure_ascii=False), flush=True)


class DemoField:
    """Explicitly synthetic in-memory adapter; no real desktop field is read."""
    def __init__(self):
        self.value = ""
        self.caret = 0
    def get_character_count(self): return len(self.value)
    def get_text(self, start, end): return self.value[start:end]
    def get_n_selections(self): return 0
    def get_caret_offset(self): return self.caret
    def set_text_contents(self, value):
        self.value = value
        emit("replace", text=self.value)
        return True
    def set_caret_offset(self, n):
        self.caret = n
        emit("caret", at=n, length=len(self.value))
        return True


class DemoMonitor(Monitor):
    def valid(self, candidate):
        # Override only the platform I/O boundary. Production debounce,
        # protected-text checks, cancellation, draft planner and replacement
        # logic remain in Monitor, core, and engines.
        if candidate is field and self.prefs()["enabled"]:
            return candidate, candidate
        return None


field = DemoField()
loop = GLib.MainLoop()
settings = dict(DEFAULT, enabled=True, direction="fa_en", mode="online",
                route="auto", online_consent=True, delay=1000)
outcome = "timeout"


def on_status(state, provider):
    global outcome
    emit("monitor", status=state, provider=provider)
    if state in ("online", "offline", "error"):
        outcome = state
        GLib.timeout_add(50, loop.quit)


def type_character():
    if len(field.value) == len(sample):
        return False
    # Synthetic public sample input, typed into the in-memory test field.
    field.value += sample[len(field.value)]
    field.caret = len(field.value)
    emit("input", text=field.value)
    monitor.on_event(SimpleNamespace(type="object:text-changed:insert",
                                     source=field, detail1=0))
    return len(field.value) < len(sample)


def timeout():
    loop.quit()
    return False


emit("start", adapter="Synthetic field adapter (not desktop UI)",
     delay=settings["delay"], direction=settings["direction"], mode=settings["mode"])
with tempfile.TemporaryDirectory(prefix="typelingo-public-sample-") as model_root:
    offline = Offline(Path(model_root))
    monitor = DemoMonitor(None, GLib, lambda: settings, Translator(offline), on_status)
    GLib.timeout_add(70, type_character)
    GLib.timeout_add_seconds(30, timeout)
    try:
        loop.run()
    finally:
        monitor.reset()
        offline.stop()
    emit("end", outcome=outcome)
if outcome != "online" or field.value == sample or not field.value or field.get_caret_offset() != len(field.value):
    raise SystemExit("Demo did not complete real online replacement and end-caret test.")
