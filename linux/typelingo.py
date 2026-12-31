#!/usr/bin/env python3
"""TypeLingo Linux launcher: GTK desktop and explicit headless translation."""
from __future__ import annotations
import argparse
import os
from pathlib import Path
import sys
import tempfile
from urllib.error import HTTPError
from core import VERSION, ROOT
from engines import Offline, Translator, PACKS

def main(argv=None):
    argv=list(sys.argv[1:] if argv is None else argv)
    parser=argparse.ArgumentParser(prog="typelingo",description="TypeLingo · Think in your language. Type in any language.")
    parser.add_argument("--version",action="version",version="TypeLingo "+VERSION)
    group=parser.add_mutually_exclusive_group()
    for key,descr in (("background","Start application without opening the window"),("enable","Enable existing application with granted consent"),
       ("disable","Disable automatic translation"),("toggle","Toggle automatic translation"),("swap","Swap source and destination"),("undo","Undo focused unchanged translation"),
       ("selection","Translate focused, accessible text selection"),("quit","Quit application"),("smoke-test","Isolated graphical AT-SPI acceptance test")):
        group.add_argument("--"+key,action="store_true",help=descr)
    group.add_argument("--install-pack",choices=tuple(PACKS),help="Download SHA-256-pinned offline language pack")
    group.add_argument("--translate",metavar="TEXT",help="Explicitly translate text; prefer --stdin to avoid shell history")
    group.add_argument("--stdin",action="store_true",help="Explicitly translate UTF-8 text read from standard input")
    parser.add_argument("--file",type=Path,help="Import selected .argosmodel file instead of downloading with --install-pack")
    parser.add_argument("--direction",choices=tuple(PACKS),default="fa_en")
    parser.add_argument("--mode",choices=("auto","online","offline"),default="offline")
    parser.add_argument("--route",choices=("auto","google","mymemory"),default="auto")
    parser.add_argument("--allow-online",action="store_true",help="Explicitly authorize sending this command's text to online providers")
    options=parser.parse_args(argv)
    if options.file and not options.install_pack:parser.error("--file needs --install-pack")
    if options.translate is not None or options.stdin:
        if options.mode!="offline" and not options.allow_online:parser.error("--allow-online is required for online requests")
        local=Offline()
        try:
            text=options.translate if options.translate is not None else sys.stdin.read(1001)
            p=dict(direction=options.direction,mode=options.mode,route=options.route,online_consent=options.allow_online,battery_saver=False)
            result,provider=Translator(local).translate(text,p,lambda:True)
            print(result)
            print(provider,file=sys.stderr)
            return 0
        except Exception:
            print("Translation unavailable; check mode, text, permission, network and offline runtime.",file=sys.stderr);return 1
        finally:local.stop()
    if options.install_pack:
        local=Offline()
        try:local.install(options.install_pack,options.file,lambda p:print(f"\r{p:3d}%",end="",file=sys.stderr,flush=True));print("\nLanguage pack verified and installed",file=sys.stderr);return 0
        except (Exception,KeyboardInterrupt) as ex:
            detail=f"HTTP {ex.code}" if isinstance(ex,HTTPError) else type(ex).__name__
            print(f"\nPack install stopped or failed ({detail}); partial download can be resumed.",file=sys.stderr);return 1
        finally:local.stop()
    try:
        if options.smoke_test:
            # Smoke acceptance runs in a child with entirely isolated data.
            # Crucially, no normal preferences are read or saved.
            if os.environ.get("TYPELINGO_SMOKE_CHILD")!="1":
                import subprocess
                with tempfile.TemporaryDirectory(prefix="typelingo-smoke-") as area:
                    env=dict(os.environ,XDG_CONFIG_HOME=area+"/config",XDG_DATA_HOME=area+"/data",TYPELINGO_SMOKE_CHILD="1")
                    return subprocess.run([sys.executable,str(Path(__file__).resolve()),"--smoke-test"],env=env).returncode
        from ui import run
        return run(argv)
    except (RuntimeError,ImportError,ValueError) as ex:
        print("GTK3/AT-SPI desktop unavailable: "+str(ex),file=sys.stderr);return 1
if __name__=="__main__":raise SystemExit(main())
