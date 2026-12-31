using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TypeLingo;

static class OfflineTests
{
    sealed class NoNetwork:HttpMessageHandler{
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            Calls++;
            throw new HttpRequestException("Unavailable");
        }
    }
    public static async Task Run(Action<bool> check,string directory){
        var models=Environment.GetEnvironmentVariable("TYPELINGO_MODELS");
        var executable=Environment.GetEnvironmentVariable("TYPELINGO_PYTHON");
        var script=Path.GetFullPath("engine/worker.py");
        using var store=new Offline(directory,executable,script,TimeSpan.FromMilliseconds(350));
        var bad=Path.Combine(directory,"invalid.argosmodel");
        File.WriteAllText(bad,"not a pack");
        var progress=new Progress<int>();
        var fa=LanguagePack.Persian;var en=LanguagePack.English;
        check(!store.Ready(false)&&!store.Ready(true));
        check(LanguagePack.For(true).Code=="en_fa"&&LanguagePack.For(false).Code=="fa_en");
        try{await store.Install(fa,bad,progress,default);check(false);}catch(InvalidDataException){check(true);}
        check(!store.Installed(fa));
        var blocked=new NoNetwork();
        using var client=new HttpClient(blocked);
        var translator=new Translator(client,store);
        try{await translator.Translate("hello",true,Mode.Offline,Route.Auto,default);check(false);}
        catch(InvalidOperationException){check(blocked.Calls==0);}
        if(models==null)return;
        foreach(var pack in new[]{fa,en}){
            var file=Path.Combine(models,pack.Code+".argosmodel");
            bool download=Environment.GetEnvironmentVariable("TYPELINGO_DOWNLOAD")=="1"||Environment.GetEnvironmentVariable("TYPELINGO_RESUME")=="1";
            if(Environment.GetEnvironmentVariable("TYPELINGO_RESUME")=="1"){
                var partial=Path.Combine(directory,pack.Folder+".partial");
                File.Copy(file,partial,true);
                using(var output=File.OpenWrite(partial))output.SetLength(pack.Bytes-4096);
                check(store.Downloaded(pack)==pack.Bytes-4096);
            }
            await store.Install(pack,download?null:file,progress,default);
            check(store.Downloaded(pack)==0);
            check(store.Installed(pack));
            try{await store.Install(pack,bad,progress,default);check(false);}catch(InvalidDataException){check(store.Installed(pack));}
            try{await store.Install(pack,file,progress,new CancellationToken(true));check(false);}
            catch(OperationCanceledException){check(store.Installed(pack));}
        }
        var english=await translator.Translate("سلام دوست من",false,Mode.Offline,Route.Auto,default);
        for(int i=0;i<50&&store.WorkerRunning;i++)await Task.Delay(50);
        check(!store.WorkerRunning);
        store.SetBatterySaver(true);
        var persian=await translator.Translate("Hello my friend",true,Mode.Offline,Route.Auto,default);
        check(store.WorkerThreadLimit==2);
        store.SetBatterySaver(false);
        Console.WriteLine(english.Text+" / "+persian.Text);
        check(english.Text.Contains("friend")&&persian.Text.Contains("سلام")&&blocked.Calls==0);
        var backup=await translator.Translate("سلام دوست من",false,Mode.Auto,Route.Auto,default);
        check(store.WorkerThreadLimit==4);
        check(backup.Text==english.Text&&blocked.Calls==2);
        using var session=new InlineSession(false,Mode.Offline,translator);
        string text="سلام دوست من";
        Phase Step(Phase p)=>session.Poll(p,Environment.TickCount64,false,()=>1,()=>text,(before,s)=>text=before==text?s:throw new InvalidOperationException());
        var result=Step(Phase.Paused);
        for(int i=0;i<400&&result is Phase.Translating or Phase.Paused;i++){await Task.Delay(25);result=Step(Phase.Ready);}
        check(result==Phase.Replaced&&text==english.Text&&session.JustWritten==text);
        check(blocked.Calls==2);
        await store.Remove(fa);check(!store.Installed(fa)&&store.Installed(en));
        await store.Remove(en);check(!store.Installed(en));
    }
}
