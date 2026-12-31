"""Pinned model install and FA/EN translation. No draft telemetry."""
from __future__ import annotations
import hashlib
import html
import json
import os
from pathlib import Path
import selectors
import shutil
import subprocess
import sys
import tempfile
import threading
import time
import urllib.parse
import urllib.request
import zipfile
from core import DATA, ROOT, protected

PACKS={
    "fa_en":(118419119,"ee79b584708fefff1cf61181fcb89b9c207b3bfeb2287c5610c3399dd034074c"),
    "en_fa":(124013736,"9960466e7c3ea1732ef8a2260e8f25581498e9b4c3319b442ee1ea8ba0264466"),
}
MEMBERS=("metadata.json","README.md","sentencepiece.model","model/shared_vocabulary.txt","model/model.bin")
class Cancelled(Exception):pass

def check(current):
    if not current(): raise Cancelled()

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs): return None

def request_json(url,current):
    check(current)
    request=urllib.request.Request(url,headers={"User-Agent":"TypeLingo/1.0.0","Accept":"application/json"})
    with urllib.request.build_opener(NoRedirect()).open(request,timeout=8) as reply:
        payload=reply.read(1_000_001)
    if len(payload)>1_000_000: raise ValueError("Provider response too large")
    check(current)
    return json.loads(payload)

def online(text,direction,route,current):
    source,target=direction.split("_")
    query=urllib.parse.quote(text,safe="")
    if route!="mymemory":
        try:
            data=request_json(f"https://translate.googleapis.com/translate_a/single?client=gtx&sl={source}&tl={target}&dt=t&q={query}",current)
            if not isinstance(data,list) or not data or not isinstance(data[0],list): raise ValueError()
            if any(not isinstance(row,list) or not row or not isinstance(row[0],str) for row in data[0]): raise ValueError()
            result="".join(row[0] for row in data[0])
            if not result.strip(): raise ValueError()
            return result,"Google Translate"
        except Cancelled: raise
        except (ValueError,TypeError,KeyError,IndexError,OSError):
            if route!="auto": raise
    check(current)
    if len(text.encode("utf-8"))>500: raise ValueError("MyMemory length limit")
    data=request_json(f"https://api.mymemory.translated.net/get?q={query}&langpair={source}%7C{target}",current)
    if str(data.get("responseStatus"))!="200" or data.get("quotaFinished") is True: raise ValueError("MyMemory unavailable")
    result=data["responseData"]["translatedText"]
    score=0
    for item in data.get("matches",[]):
        if item.get("segment")!=text:continue
        try: quality=int(item.get("quality",0))
        except (ValueError,TypeError):continue
        candidate=item.get("translation")
        if quality>score and isinstance(candidate,str) and candidate.strip():
            result,score=candidate,quality
    if not isinstance(result,str) or not result.strip():raise ValueError("Empty translation")
    check(current)
    return html.unescape(result),"MyMemory"

class Offline:
    def __init__(self,root=None):
        self.root=root or DATA/"Models";self.root.mkdir(parents=True,exist_ok=True,mode=0o700)
        self.lock=threading.RLock();self.pack_locks={k:threading.Lock() for k in PACKS}
        self.proc=None;self.last=0;self.battery=False
        for k in PACKS:
            target=self.location(k);backup=target.with_suffix(".old")
            if not target.exists() and backup.is_dir(): backup.rename(target)
    @staticmethod
    def python():
        override=os.environ.get("TYPELINGO_OFFLINE_PYTHON")
        if override:return override
        venv=DATA/"venv/bin/python"
        return str(venv if venv.is_file() else sys.executable)
    @staticmethod
    def folder(k):return "translate-"+k+"-1_5"
    def location(self,k):return self.root/self.folder(k)
    def partial(self,k):return self.root/(self.folder(k)+".partial")
    def installed(self,k):
        target=self.location(k)
        try:return (target/"complete").read_text()==PACKS[k][1] and (target/"model/model.bin").stat().st_size==132573461 and all((target/n).is_file() for n in MEMBERS)
        except OSError:return False
    def stop(self):
        with self.lock:
            p,self.proc=self.proc,None
            if p:
                try:p.terminate();p.wait(timeout=1)
                except (OSError,subprocess.TimeoutExpired):
                    try:p.kill();p.wait(timeout=1)
                    except (OSError,subprocess.TimeoutExpired):pass
                for stream in (p.stdin,p.stdout):
                    if stream:stream.close()
    def idle(self):
        if self.lock.acquire(blocking=False):
            try:
                if self.proc and time.monotonic()-self.last>(60 if self.battery else 120):self.stop()
            finally:self.lock.release()
    def translate(self,text,k,current,battery=False):
        with self.lock:
            check(current)
            if not self.installed(k):raise ValueError("Language pack required")
            if self.proc and self.battery!=battery:self.stop()
            self.battery=battery
            if not self.proc or self.proc.poll() is not None:
                self.stop()
                self.proc=subprocess.Popen([self.python(),"-I","-B","-u",str(ROOT/"engine/worker.py")],
                  stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL,
                  env={**os.environ,"TYPELINGO_CPU_THREADS":"2" if battery else "4"})
            p=self.proc
            try:
                p.stdin.write(json.dumps({"path":str(self.location(k)),"text":text},ensure_ascii=False).encode("utf-8")+b"\n")
                p.stdin.flush()
                end=time.monotonic()+45;buffer=b""
                with selectors.DefaultSelector() as sel:
                    sel.register(p.stdout,selectors.EVENT_READ)
                    while time.monotonic()<end:
                        check(current)
                        if not sel.select(.1):continue
                        data=os.read(p.stdout.fileno(),8192)
                        if not data:break
                        buffer+=data
                        if len(buffer)>100_000:raise ValueError("Invalid offline response")
                        while b"\n" in buffer:
                            line,buffer=buffer.split(b"\n",1)
                            if line.startswith(b"TL1 "):
                                value=json.loads(line[4:])
                                if not isinstance(value,str) or not value.strip():raise ValueError("Offline worker unavailable")
                                check(current)
                                return value,"Argos Offline"
                raise ValueError("Offline worker timeout")
            except BaseException:
                self.stop();raise
            finally:self.last=time.monotonic()

    def install(self,k,source=None,progress=lambda _:None,current=lambda:True):
        """Resume downloads; verify bytes+SHA before extracting fixed members only.
        A cancelled download leaves the partial archive. Existing model stays intact.
        """
        total,digest=PACKS[k];target=self.location(k)
        with self.pack_locks[k],tempfile.TemporaryDirectory(prefix=".stage-",dir=self.root) as temp:
            temp=Path(temp)
            archive=temp/"import" if source else self.partial(k)
            if source:
                with open(source,"rb") as src,archive.open("wb") as dst:
                    if os.fstat(src.fileno()).st_size!=total:raise ValueError("Wrong model file size")
                    while chunk:=src.read(1024*256):
                        check(current);dst.write(chunk)
            else:
                if archive.exists() and archive.stat().st_size>total:archive.unlink()
                offset=archive.stat().st_size if archive.exists() else 0
                if offset<total:
                    headers={"User-Agent":"TypeLingo/1.0.0"}
                    if offset:headers["Range"]=f"bytes={offset}-"
                    request=urllib.request.Request("https://argos-net.com/v1/"+self.folder(k)+".argosmodel",headers=headers)
                    with urllib.request.urlopen(request,timeout=20) as reply:
                        resumed=offset and reply.status==206
                        if resumed and not str(reply.headers.get("Content-Range","")).startswith(f"bytes {offset}-"):
                            raise ValueError("Invalid resumed response")
                        if not resumed:offset=0
                        with archive.open("ab" if resumed else "wb") as dst:
                            while chunk:=reply.read(1024*256):
                                check(current);offset+=len(chunk)
                                if offset>total: raise ValueError("Invalid download size")
                                dst.write(chunk);progress(int(offset/total*88))
            check(current)
            if archive.stat().st_size!=total: raise ValueError("Incomplete model file")
            sha=hashlib.sha256()
            with archive.open("rb") as src:
                while chunk:=src.read(1024*1024):check(current);sha.update(chunk)
            if sha.hexdigest()!=digest:
                if not source:archive.unlink()
                raise ValueError("Model SHA-256 mismatch")
            stage=temp/"ready";(stage/"model").mkdir(parents=True)
            progress(90)
            with zipfile.ZipFile(archive) as z:
                for name in MEMBERS:
                    check(current)
                    item=z.getinfo(self.folder(k)+"/"+name)
                    if name=="model/model.bin" and item.file_size!=132573461:raise ValueError("Invalid model metadata")
                    if item.file_size>134_000_000:raise ValueError("Invalid member size")
                    with z.open(item) as src,(stage/name).open("wb") as dst:
                        while chunk:=src.read(1024*256):check(current);dst.write(chunk)
            (stage/"complete").write_text(digest)
            with self.lock:
                check(current);self.stop()
                backup=target.with_suffix(".old")
                if not target.exists() and backup.exists():backup.rename(target)
                if backup.exists():shutil.rmtree(backup)
                if target.exists():target.rename(backup)
                try:stage.rename(target)
                except BaseException:
                    if not target.exists() and backup.exists():backup.rename(target)
                    raise
                if backup.exists():shutil.rmtree(backup)
            if not source:archive.unlink(missing_ok=True)
            progress(100)
    def remove(self,k):
        with self.pack_locks[k],self.lock:
            self.stop()
            shutil.rmtree(self.location(k),ignore_errors=True)
            backup=self.location(k).with_suffix(".old")
            shutil.rmtree(backup,ignore_errors=True)
            self.partial(k).unlink(missing_ok=True)

class Translator:
    def __init__(self,local):self.local=local
    def translate(self,text,p,current):
        check(current)
        if not text.strip() or protected(text):raise ValueError("Protected or unsupported text")
        k=p["direction"];mode=p["mode"]
        if mode=="offline":
            return self.local.translate(text,k,current,p["battery_saver"])
        if not p["online_consent"]:raise ValueError("Online permission required")
        try:return online(text,k,p["route"],current)
        except Cancelled:raise
        except (ValueError,TypeError,AttributeError,KeyError,IndexError,OSError):
            check(current)
            if mode=="auto" and self.local.installed(k):
                return self.local.translate(text,k,current,p["battery_saver"])
            raise
    def execute(self,plan,p,current):
        result=[];providers=[]
        for text,should_translate in plan.pieces:
            check(current)
            if should_translate:
                value,provider=self.translate(text,p,current)
                result.append(value if plan.rebuildable else value.strip())
                if provider not in providers:providers.append(provider)
            else:result.append(text)
        check(current)
        output="".join(result)
        if len(output)>MAX_OUTPUT:raise ValueError("Output too long")
        return output," + ".join(providers)
MAX_OUTPUT=4000
