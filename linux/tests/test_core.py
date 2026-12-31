import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
import tempfile
import unittest
from unittest.mock import patch
from core import *
from engines import *

class PolicyTests(unittest.TestCase):
    def test_draft_protection(self):
        for text in ("name@example.com","my token is s3cret","شماره تلفن من","رمز من","1234","۰۱۲۳","https://example.org",
                     "my API key","git clone x","sudo -u abc","var value = 3","a\x00b","x"*1001,"\u200bpass\u200bword"):
            with self.subTest(text=text):self.assertTrue(protected(text))
        for text in ("سلام دوست من","Hello my friend.","عدد یک","I am fine.","می‌روم"):
            self.assertFalse(protected(text))
    def test_metadata(self):
        for name,attrs,app in (("Password",{},"chat"),("Message",{"input-type":"email"},"chat"),("Message",{"protected":"true"},"chat"),
             ("Message",{},"firefox"),("Message",{},"konsole"),("Message",{},"code"),("رمز",{},"chat"),("Message",{},"")):
            self.assertFalse(metadata_safe(name,attrs,app))
        self.assertTrue(metadata_safe("Message",{"input-type":"text"},"chat"))
    def test_prefs_fail_closed(self):
        self.assertFalse(validated({"enabled":True,"online_consent":False})["enabled"])
        self.assertTrue(validated({"enabled":True,"mode":"offline"})["enabled"])
        self.assertEqual(validated({"delay":100000})["delay"],5000)
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"settings.json";save({"enabled":True,"mode":"offline","excluded":["A","a","../x"],"online_consent":True},p)
            self.assertEqual(load(p)["excluded"],["a"]);self.assertFalse(load(p)["enabled"])
            self.assertEqual(p.stat().st_mode&0o777,0o600)
            p.write_text("invalid");self.assertFalse(load(p)["online_consent"])
    def test_draft_continuation_and_undo(self):
        d=Draft("fa_en");p=d.plan("سلام")
        self.assertTrue(p.rebuildable);d.commit(p,"Hello")
        self.assertEqual(d.undo("Hello"),"سلام");self.assertIsNone(d.undo("Hello!"))
        self.assertIsNone(d.plan("Hello"))
        p=d.plan("Hello دوست من");self.assertEqual(p.pieces,[("سلام دوست من",True)])
        d.commit(p,"Hello my friend")
        d.plan("Hello my kind friend")
        p=d.plan("Hello my kind friend سلام")
        self.assertEqual(p.pieces,[("Hello my kind friend ",False),("سلام",True)])
    def test_mixed_added_source_preserves_target(self):
        d=Draft("fa_en");d.commit(d.plan("سلام"),"Hello")
        p=d.plan("Hello dear دوست")
        self.assertEqual(p.pieces,[("Hello dear ",False),("دوست",True)])
    def test_reverse(self):
        d=Draft("en_fa");self.assertIsNone(d.plan("سلام"));self.assertEqual(d.plan("Hello").pieces,[("Hello",True)])
    def test_no_network_without_consent(self):
        with tempfile.TemporaryDirectory() as d:
            t=Translator(Offline(Path(d)))
            p=DEFAULT.copy()
            with patch("engines.online") as net:
                with self.assertRaises(ValueError):t.translate("سلام",p,lambda:True)
                net.assert_not_called()
            p["online_consent"]=True
            with patch("engines.online") as net:
                with self.assertRaises(ValueError):t.translate("Password",p,lambda:True)
                with self.assertRaises(Cancelled):t.translate("سلام",p,lambda:False)
                net.assert_not_called()
    def test_offline_never_network(self):
        with tempfile.TemporaryDirectory() as d:
            local=Offline(Path(d));p=DEFAULT.copy();p["mode"]="offline"
            with patch("engines.online") as net,patch.object(local,"translate",return_value=("Hello","Argos")):
                self.assertEqual(Translator(local).translate("سلام",p,lambda:True),("Hello","Argos"))
                net.assert_not_called()
    def test_import_rejects_unpinned(self):
        with tempfile.TemporaryDirectory() as d:
            root=Path(d);fake=root/"fake.argosmodel";fake.write_bytes(b"bad")
            local=Offline(root/"models")
            with self.assertRaises(ValueError):local.install("fa_en",fake)
            self.assertFalse(local.installed("fa_en"))
    def test_provider_fallback_and_cancel(self):
        with patch("engines.request_json",side_effect=[OSError(),{"responseStatus":200,"responseData":{"translatedText":"Hello &amp; world"}}]) as req:
            self.assertEqual(online("سلام","fa_en","auto",lambda:True),("Hello & world","MyMemory"))
            self.assertEqual(req.call_count,2)
        with patch("engines.request_json",side_effect=Cancelled()) as req:
            with self.assertRaises(Cancelled):online("سلام","fa_en","auto",lambda:True)
            self.assertEqual(req.call_count,1)

if __name__=="__main__":unittest.main()
