"""Linux TypeLingo pure policy, preferences and inline draft planner.
This module never opens the clipboard, collects keystrokes, or stores drafts.
"""
from __future__ import annotations
import difflib
import json
import os
from pathlib import Path
import re
import tempfile
import unicodedata
from dataclasses import dataclass

VERSION = "1.0.0"
MAX_LENGTH = 1000
ROOT = Path(os.environ.get("TYPELINGO_ROOT", Path(__file__).resolve().parents[1]))
DATA = Path(os.environ.get("XDG_DATA_HOME", str(Path.home()/".local/share"))) / "TypeLingo"
CONFIG = Path(os.environ.get("XDG_CONFIG_HOME", str(Path.home()/".config"))) / "TypeLingo"
DEFAULT = dict(enabled=False, start_enabled=False, direction="fa_en", mode="auto", route="auto",
               delay=1000, online_consent=False, language="en", theme="system",
               battery_saver=False, excluded=[], autostart=False)

# No sub-field redaction: protected drafts are skipped in their entirety.
_GUARD = re.compile(r"""
(?:\b[a-z][a-z0-9+.-]{1,15}://|\bwww\.|\b(?:mailto|tel|file|data):|@)
|(?<!\w)(?:[a-z0-9-]+\.)+[a-z]{2,24}(?!\w)
|(?:\d[\s\-().+\u200c]*){4}
|\b(?:password|passwd|passphrase|passcode|secret|token|api[ _-]?key|otp|pin|verification[ _-]?code|private[ _-]?key|credit[ _-]?card|recovery[ _-]?code|access[ _-]?key|client[ _-]?secret)\b
|(?:رمز|گذرواژه|کلمه[\s\u200c]*عبور|کد[\s\u200c]*(?:تأیید|تایید|ملی|امنیتی|یکبارمصرف)|شماره[\s\u200c]*(?:کارت|تلفن|حساب|همراه)|کلید[\s\u200c]*(?:خصوصی|API))
|-----BEGIN[\s\S]{0,40}PRIVATE\s+KEY-----
|\b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\b(?:sk|ghp|github_pat)[_-][A-Za-z0-9_-]{12,}\b|\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.
|`|=>|</?[a-z][a-z0-9:-]*(?:\s[^<>]*)?>|\b[a-z]:\\|(?:^|\n)\s*(?:\$\s|\#!|//|/\*)
|\b(?:class|struct|interface|namespace|enum)\s+[\w.]+\s*\{
|\b(?:def|function|fn|func)\s+[\w.]+\s*\([^\r\n]*\)\s*(?:[:{]|=>)
|(?:^|\n)\s*(?:using\s+[\w.]+\s*;|from\s+[\w.]+\s+import\s+\w|import\s+[\w.]+\s*(?:;|$)|(?:const|let|var|int|string|bool|float|double)\s+\w+\s*=|\#include\s*[<"])
|(?:^|\n)\s*(?:git\s+(?:clone|status|pull|push|commit|checkout|switch|add|fetch|log|diff|rebase|merge|reset)|(?:npm|pnpm|yarn|pip|pip3)\s+(?:install|add|run|uninstall|update)|dotnet\s+(?:build|publish|run|test|restore)|docker(?:\s+compose)?\s+(?:run|build|up|down|pull|exec)|(?:ls|grep|curl|wget|chmod|chown|mkdir|rm|sudo|ssh|scp)\s+(?:-|[~/]))
|(?:^|\n)\s*[a-z_][a-z0-9_]*\s*=\s*(?:["']|[0-9]|\[|\{|[a-z_][a-z0-9_]*\()
|\b(?:select\s+[^;\r\n]{1,100}\s+from\s+\w+|insert\s+into\s+\w+|update\s+\w+\s+set\s+|delete\s+from\s+\w+)
|\{\s*"[^"\r\n]{1,100}"\s*:|\b\w+\s*\([^\r\n]*\)\s*;
|(?:^|\n)\s*(?:print|console\.log|System\.Console\.WriteLine|echo|printf)\s*\([^\r\n]*\)\s*;?\s*(?:$|\n)
|\b\w+\s*(?:\+\+|--|:=|==|!=|&&|\|\|)|\b\w+\s*=\s*[^\r\n;]+;
""", re.IGNORECASE | re.VERBOSE)
_METADATA = re.compile(r"password|passwd|passphrase|passcode|credential|authentication|secret|token|otp|verification|two.?factor|one.?time|\bpin\b|email|e.?mail|user.?name|login|phone|telephone|mobile|credit.?card|card.?number|cvv|cvc|bank|account.?number|address|url|uri|location|recipient|terminal|console|shell|source.?code|editor.?code|رمز|گذرواژه|ایمیل|نام.?کاربری|شماره.?تلفن|شماره.?کارت|کد.?تایید|کد.?تأیید", re.I)
DENIED_APPS = frozenset(("gnome-terminal", "konsole", "xterm", "kitty", "alacritty", "wezterm", "foot", "tilix",
                        "terminal", "keepassxc", "keepass", "bitwarden", "1password", "seahorse", "gnome-keyring-daemon",
                        "gcr-prompter", "polkit-gnome-authentication-agent-1", "gnome-shell", "kscreenlocker_greet",
                        "code", "codium", "code-insiders", "gedit", "kate", "mousepad", "geany", "vim", "nvim", "emacs",
                        "sublime_text", "idea", "pycharm", "firefox", "firefox-esr", "chromium", "chrome", "google-chrome",
                        "brave", "brave-browser", "opera", "msedge", "microsoft-edge", "thunderbird", "libreoffice", "soffice.bin"))

def clean(value: str) -> str:
    return unicodedata.normalize("NFKC", "".join(c for c in value if unicodedata.category(c) != "Cf"))

def protected(text: str) -> bool:
    return (not isinstance(text, str) or len(text) > MAX_LENGTH or
            any(unicodedata.category(c) in {"Cc", "Cs"} and c not in "\r\n\t" for c in text)
            or bool(_GUARD.search(clean(text))))

def metadata_safe(name: str, attributes: dict[str,str], app: str) -> bool:
    if not app or app.lower() in DENIED_APPS or _METADATA.search(clean(name or "")):
        return False
    for k, v in attributes.items():
        key, val = str(k).lower(), str(v).lower()
        if key in {"password", "protected", "secret", "sensitive"}:
            if val not in {"false", "0", "no"}: return False
        if key in {"input-type", "input-purpose", "type", "text-input-type", "autocomplete", "html-input-type"} and val not in {"", "text", "normal", "free-form", "none", "off", "no"}:
            return False
        if key in {"name", "placeholder", "placeholder-text", "description", "class", "id", "role", "accessible-name"} and _METADATA.search(clean(val)):
            return False
    return True

def normalized_exclusions(values):
    if isinstance(values, str): values = re.split(r"[,\n]",values)
    if not isinstance(values, (tuple, list, set)): return []
    return sorted({v.strip().lower() for v in values if isinstance(v,str) and re.fullmatch(r"[\w. +\-]{1,80}",v.strip())})[:128]

def validated(values):
    p = DEFAULT.copy()
    if not isinstance(values,dict): return p
    for key in ("enabled","start_enabled","online_consent","battery_saver","autostart"):
        if type(values.get(key)) is bool: p[key] = values[key]
    for k, allowed in dict(direction=("fa_en","en_fa"),mode=("auto","online","offline"),route=("auto","google","mymemory"),
                           language=("en","fa"),theme=("system","dark","light")).items():
        if values.get(k) in allowed: p[k] = values[k]
    if type(values.get("delay")) is int: p["delay"] = max(300,min(5000,values["delay"]))
    p["excluded"] = normalized_exclusions(values.get("excluded",[]))
    if p["enabled"] and p["mode"] != "offline" and not p["online_consent"]: p["enabled"] = False
    return p

def load(path=None):
    path = path or CONFIG/"preferences.json"
    try: return validated(json.loads(path.read_text(encoding="utf-8")))
    except (OSError,ValueError,TypeError): return DEFAULT.copy()

def save(p, path=None):
    path = path or CONFIG/"preferences.json"
    path.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
    fd, name = tempfile.mkstemp(dir=path.parent,prefix=".prefs-")
    try:
        with os.fdopen(fd,"w",encoding="utf-8") as f:
            payload=validated(p)
            payload["enabled"]=False # Never persist transient activation.
            json.dump(payload,f,ensure_ascii=False,indent=2)
        os.replace(name,path)
    finally:
        if os.path.exists(name): os.unlink(name)

def source_letter(c,direction):
    return c.isalpha() and (("\u0600"<=c<="\u06ff") if direction=="fa_en" else ("A"<=c<="Z" or "a"<=c<="z"))

def has_source(text,direction):
    return any(source_letter(c,direction) for c in text)

@dataclass
class Plan:
    undo: str
    pieces: list[tuple[str,bool]]
    rebuildable: bool

class Draft:
    def __init__(self,direction):
        self.direction=direction
        self.clear()
    def clear(self):
        self.original=self.translated=None
        self.rebuildable=False
    def commit(self,plan,result):
        self.original,self.translated,self.rebuildable=plan.undo,result,plan.rebuildable
    def undo(self,current):
        return self.original if current==self.translated else None
    def plan(self,current):
        if not current.strip(): self.clear(); return None
        if current==self.translated: return None
        if protected(current):
            self.original=None; self.rebuildable=False
            return None
        if not has_source(current,self.direction):
            self.rebuildable=False
            return None
        if self.translated is None:
            return Plan(current,[(current,True)],True)
        if self.rebuildable and self.original and current.startswith(self.translated):
            suffix=current[len(self.translated):]
            if has_source(suffix,self.direction) and not any(c.isalpha() and not source_letter(c,self.direction) for c in suffix):
                whole=self.original+suffix
                if not protected(whole): return Plan(whole,[(whole,True)],True)
        self.rebuildable=False
        edited=[True]*len(current)
        for a,b,n in difflib.SequenceMatcher(None,self.translated,current,autojunk=False).get_matching_blocks():
            edited[b:b+n]=[False]*n
        parts=[]
        begin=end=-1
        cursor=0
        def flush():
            nonlocal begin,end,cursor
            if begin<0:return
            if cursor<begin:parts.append((current[cursor:begin],False))
            parts.append((current[begin:end+1],True));cursor=end+1;begin=end=-1
        i=0
        while i<len(current):
            if source_letter(current[i],self.direction):
                start=i; istouched=edited[i]
                while i+1<len(current) and (source_letter(current[i+1],self.direction) or current[i+1]=="\u200c" or unicodedata.category(current[i+1]) in {"Mn","Mc"}):
                    i+=1;istouched|=edited[i]
                if not istouched: flush(); i+=1;continue
                if begin<0:begin=start
                while i+1<len(current) and edited[i+1] and current[i+1] in ".!?؟،,;؛:": i+=1
                end=i
            elif current[i].isalpha():flush()
            i+=1
        flush()
        if cursor<len(current):parts.append((current[cursor:],False))
        if len(parts)>32 or not any(t for _,t in parts):return None
        return Plan(current,parts,False)
