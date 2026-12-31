using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TypeLingo;
static class ProtectionTests
{
    sealed class Provider:HttpMessageHandler{
        public int Calls;
        public Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>>? Override;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
            Calls++;
            return Override?.Invoke(req,token)??Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){
                Content=new StringContent("[[[\"hello\"]]]")});
        }
    }
    sealed class Local:ILocalTranslation{
        public int Calls;
        public bool Ready(bool reverse)=>true;
        public Task<Result> Translate(string t,bool reverse,CancellationToken token){
            Calls++;return Task.FromResult(new Result("local","Argos • Offline"));
        }
    }
    public static async Task Run(Action<bool> check,string directory){
        string file=Path.Combine(directory,"security-preferences.json");
        var p=Preferences.Load(file);
        check(!p.OnlineApproved&&!p.CanEnable&&p.ExcludedApps.Length==0);
        p.Toggle();check(!p.Enabled);
        p.SetStartEnabled(true);p.BeginSession();check(!p.Enabled);
        p.Choose(Mode.Offline);p.BeginSession();check(p.Enabled&&!p.OnlineApproved);
        p.Choose(Mode.Auto);check(!p.Enabled);
        p.SetOnlineApproval(true);p.Toggle();check(p.Enabled&&p.OnlineApproved);
        p.AddExcludedApp("Chrome.EXE");check(p.IsExcluded("CHROME")&&p.IsExcluded("chrome.exe"));
        check(!p.AddExcludedApp("chrome")&&p.AddExcludedApp("Firefox.exe")&&p.AddExcludedApp("My Test App.exe"));
        check(p.ExcludedApps.SequenceEqual(new[]{"chrome","firefox","my test app"}));
        var copy=p.ExcludedApps;copy[0]="other";check(p.IsExcluded("chrome"));
        foreach(var bad in new[]{"","  ","*.exe","C:\\apps\\test.exe","../test","test?","test|a","a/b","a\u200b","..","x.","a:b",new string('a',81)})
            check(!p.AddExcludedApp(bad));
        p.Save(file);p=Preferences.Load(file);
        check(p.IsExcluded("chrome")&&p.IsExcluded("Firefox")&&p.IsExcluded("MY TEST APP.EXE")&&p.OnlineApproved);
        check(p.RemoveExcludedApp("CHROME.exe")&&!p.IsExcluded("chrome")&&!p.RemoveExcludedApp("chrome"));
        p.SetOnlineApproval(false);check(!p.Enabled&&!p.OnlineApproved);
        p.Save(file);p=Preferences.Load(file);p.BeginSession();check(!p.Enabled&&!p.OnlineApproved&&p.IsExcluded("firefox"));
        File.WriteAllText(file,"{\"Enabled\":true,\"Selected\":1,\"Delay\":1000,\"StartEnabled\":true}");
        p=Preferences.Load(file);p.BeginSession();check(!p.Enabled&&!p.OnlineApproved&&p.StartEnabled);
        File.WriteAllText(file,"{\"Enabled\":true,\"Selected\":1,\"Delay\":1000,\"OnlineConsent\":999,\"ExcludedApps\":[\"chrome.exe\",\"CHROME\",\"*\",null]}");
        p=Preferences.Load(file);check(!p.Enabled&&!p.OnlineApproved&&p.ExcludedApps.SequenceEqual(new[]{"chrome"}));
        check(FieldPolicy.CanMonitor(true,Browser.Chrome,"chrome",[]));
        check(!FieldPolicy.CanMonitor(true,Browser.Chrome,"Chrome",["chrome"]));
        check(FieldPolicy.CanMonitor(true,Browser.Firefox,"firefox",["chrome"]));
        check(!FieldPolicy.CanMonitor(false,Browser.Firefox,"firefox",[]));
        check(!FieldPolicy.CanMonitor(true,Browser.None,"notepad",[]));
        foreach(var v in new[]{"","a1","id42","textInput_7","input", "Field_123","textBox01","generic","0000","q","Text","e2df7fdd-88e9-42cd-8a01-a2a13b231d94"})
            check(!FieldPolicy.Accept(false,false,true,true,v," | Edit | "));
        check(FieldPolicy.Accept(false,false,true,true,"message"));
        check(FieldPolicy.Accept(false,false,true,true,"","Compose message"));
        check(!FieldPolicy.Accept(null,false,true,true,"message","Message"));
        check(!FieldPolicy.Accept(false,null,true,true,"message","Message"));
        check(!FieldPolicy.Accept(false,false,true,true,"safe","Security answer"));
        check(FieldPolicy.HasSensitiveMetadata("payment_form","Details"));
        check(FieldPolicy.HasSensitiveMetadata("generic","Seed phrase"));
        check(FieldPolicy.HasSensitiveMetadata("","شماره حساب"));
        check(FieldPolicy.HasSensitiveMetadata("generic","PIN"));
        check(!FieldPolicy.HasSensitiveMetadata("message","Typing your message"));
        string[] sensitive={
            "سلام https://example.org?q=secret", "www.example.com سلام","example.org سلام","@friend سلام",
            "foo@example.com سلام","user@","تلفن ۱۲۳-۴۵۶","Call (123) 456-789", "رقم ١٢٣٤", "1234 سلام",
            "my password is abc","token: value","رمز عبور من تست است","کد تایید من 12","شماره\u200cحساب","کلید خصوصی",
            "api_key = xyz","sk-testabcdefghijklmnop","eyJabcdefghijk.abcdefghijk.xyz","-----BEGIN PRIVATE KEY-----",
            "public class Test { }","def hello():","function hello() {","console.log('hello')","using System;",
            "x => x + 1","<div>سلام</div>","<script>let a=1;</script>","const x = 1;","print('hello')",
            "SELECT name FROM users","{\"value\":1}","C:\\folder\\text","\u200bhttps://example.org","\u0001hello",
            "git status","pip install numpy","dotnet publish","docker compose up","ls -la","x = 1","ghp_abcdefghijklmno","import os","from os import path","abc && def","a++;","data:text/plain,hi"
        };
        foreach(var v in sensitive){
            if(!ContentGuard.IsProtected(v))throw new Exception("Protection check missed synthetic sample: "+v);
            check(new InlineDraft(false).Plan(v)==null);
        }
        foreach(var v in new[]{"سلام دوست من","Hello my friend","امروز باران می‌بارد.","سلام & +","دو ساعت دیگر","Good morning!","I like learning new things.","Where are you?","Hello, world!"})
            check(!ContentGuard.IsProtected(v));
        var handler=new Provider();using var http=new HttpClient(handler);var local=new Local();
        var access=new OnlineAccess();var translator=new Translator(http,local,access);
        async Task Reject<T>(Func<Task<Result>> request) where T:Exception{
            try{await request();check(false);}catch(T){check(true);}
        }
        await Reject<OnlinePermissionException>(()=>translator.Translate("سلام",false,Mode.Auto,Route.Auto,default));
        await Reject<OnlinePermissionException>(()=>translator.Translate("سلام",false,Mode.Online,Route.MyMemory,default));
        check(handler.Calls==0&&local.Calls==0);
        check((await translator.Translate("سلام",false,Mode.Offline,Route.Auto,default)).Text=="local"&&handler.Calls==0);
        access.Update(true);
        foreach(var v in sensitive){
            await Reject<ProtectedContentException>(()=>translator.Translate(v,false,Mode.Auto,Route.Auto,default));
        }
        check(handler.Calls==0&&local.Calls==1);
        check((await translator.Translate("سلام",false,Mode.Online,Route.Google,default)).Text=="hello"&&handler.Calls==1);
        var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        handler.Override=async (_,token)=>{started.TrySetResult();await Task.Delay(Timeout.Infinite,token);throw new Exception("unexpected");};
        var pending=translator.Translate("سلام",false,Mode.Auto,Route.Auto,default);
        await started.Task;
        access.Update(false);
        await Reject<OnlinePermissionException>(()=>pending);
        check(handler.Calls==2&&local.Calls==1); // no backup provider and no fallback inference
        access.Update(true);
        handler.Override=(_,token)=>{token.ThrowIfCancellationRequested();return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));};
        var current=true;handler.Override=(_,_)=>{current=false;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));};
        await Reject<OperationCanceledException>(()=>translator.Translate("سلام",false,Mode.Auto,Route.Auto,default,()=>current));
        check(handler.Calls==3&&local.Calls==1); // stale field can't reach either fallback
        handler.Override=null;
        // Focus/configuration changes cancel the session, clear Undo and prevent writes.
        using var lifetime=new CancellationTokenSource();using var flow=new InlineSession(false,Mode.Online,translator,Route.Google,lifetime.Token);
        string text="سلام";int writes=0;long revision=1;
        check(flow.Poll(Phase.Paused,0,false,()=>revision,()=>text,(a,b)=>{text=b;writes++;})==Phase.Paused);
        lifetime.Cancel();
        check(flow.Poll(Phase.Ready,300,false,()=>revision,()=>text,(a,b)=>{text=b;writes++;})==Phase.Waiting&&writes==0);
        check(flow.JustWritten==null&&flow.LastProvider==null);
        // Protected draft never sends even with explicit online consent.
        using var safeFlow=new InlineSession(false,Mode.Online,translator);
        var calls=handler.Calls;text="سلام foo@example.com";
        check(safeFlow.Poll(Phase.Paused,500,false,()=>revision,()=>text,(a,b)=>writes++)==Phase.Excluded&&calls==handler.Calls&&writes==0);
        // No text history, value, or pending content in preferences.
        var json=File.ReadAllText(file);check(!json.Contains("سلام")&&!json.Contains("foo@example.com"));
        if(RepoSource.Exists("SecurityUI.cs")){
            var sec=RepoSource.Read("SecurityUI.cs");var monitor=RepoSource.Read("FieldMonitor.cs");
            var inline=RepoSource.Read("InlineMonitor.cs");var manual=RepoSource.Read("TranslateUI.cs");
            var home=RepoSource.Read("MainWindow.xaml.cs");var tray=RepoSource.Read("Tray.cs");
            check(sec.Contains("RequestOnlineAccess")&&sec.Contains("vm.SetOnlineApproval(true)"));
            check(sec.Contains("vm.AddExcludedApp")&&sec.Contains("vm.RemoveExcludedApp")&&sec.Contains("Path.GetFileName(picker.FileName)"));
            check(monitor.Contains("c.Excluded")&&monitor.Contains("fieldLifetime")&&monitor.Contains("old.Cancel()"));
            check(RepoSource.Read("WindowsCompatibility.cs").Contains("AppExclusions.Contains(c.Excluded")&&inline.Contains("fieldLifetime!.Token")&&inline.Contains("Inspect(c,window,current,false,out _)"));
            check(manual.Contains("ContentGuard.IsProtected(source)")&&manual.Contains("input.IsUndoEnabled=false;input.Clear();output.Clear()"));
            check(home.Contains("ToggleTranslation")&&tray.Contains("ToggleTranslation")&&!home.Contains("vm.Toggle("));
            check(RepoSource.Read("DetectionUI.cs").Contains("onlineAccess.Update(!sessionLocked&&vm.OnlineApproved&&vm.Selected!=Mode.Offline)"));
            check(RepoSource.Read("InlineMonitor.cs").Contains("pattern.SetValue(value)")&&!inline.Contains("Clipboard"));
        }
    }
}
