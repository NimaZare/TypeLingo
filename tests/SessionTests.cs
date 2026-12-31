using System;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net;
using TypeLingo;

static class SessionTests{
    sealed class Provider:HttpMessageHandler{
        public bool FailGoogle,FailBoth;
        public int Calls;public string LastHost="";
        public TaskCompletionSource<HttpResponseMessage>? Delayed;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
            Calls++;LastHost=req.RequestUri!.Host;
            if(Delayed!=null)return Delayed.Task.WaitAsync(token);
            bool google=req.RequestUri!.Host=="translate.googleapis.com";
            var response=new HttpResponseMessage(FailBoth||FailGoogle&&google?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK);
            response.Content=new StringContent(google?"[[[\"hello my friend\"]]]":"{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"hi my friend\"}}");
            return Task.FromResult(response);
        }
    }
    public static async Task Run(Action<bool> check,bool live){
        var latch=new ErrorLatch();
        foreach(var error in new[]{Phase.Failed,Phase.InvalidReply,Phase.WriteFailed,Phase.TooLong,Phase.Unavailable}){
            check(latch.Update(error)==error);
            foreach(var other in new[]{Phase.Ready,Phase.Waiting,Phase.Excluded})check(latch.Update(other)==error);
            check(latch.Update(Phase.Editing)==Phase.Editing);
        }
        const string fa="سلام دوست من";
        var fake=new Provider();
        using var http=new HttpClient(fake);
        var translator=new Translator(http);
        using var flow=new InlineSession(false,Mode.Auto,translator);
        int writes=0,reads=0;
        long edits=1;
        string value=fa,queued="";
        bool defer=false;
        string Read(){reads++;return value;}
        void Write(string before,string after){if(value!=before)throw new InvalidOperationException();writes++;if(defer)queued=after;else value=after;}
        Phase Tick(Phase phase,long time,bool undo=false)=>flow.Poll(phase,time,undo,()=>edits,Read,Write);
        check(Tick(Phase.Ready,0)==Phase.Ready&&reads==0);
        check(Tick(Phase.Editing,10)==Phase.Editing&&reads==0);
        check(Tick(Phase.Paused,1010)==Phase.Paused);
        check(Tick(Phase.Ready,1085)==Phase.Paused&&writes==0);
        check(Tick(Phase.Ready,1260)==Phase.Replaced&&value=="hello my friend");
        check(flow.JustWritten==value&&flow.LastProvider=="Google Translate");
        edits++;
        Tick(Phase.Paused,2085);check(fake.Calls==1);
        check(Tick(Phase.Ready,2100,true)==Phase.Restored&&value==fa);
        check(flow.JustWritten==fa);
        edits++;Tick(Phase.Paused,3200);check(fake.Calls==1);
        fake.FailGoogle=true;edits++;value=fa+"!";
        Tick(Phase.Paused,4300);check(Tick(Phase.Ready,4550)==Phase.Replaced&&value=="hi my friend"&&fake.Calls==3);
        fake.FailBoth=true;value="سلام";edits++;
        Tick(Phase.Paused,5500);check(Tick(Phase.Ready,5750)==Phase.Failed&&value=="سلام");
        fake.FailBoth=fake.FailGoogle=false;
        defer=true;value=fa;edits++;
        Tick(Phase.Paused,6800);check(Tick(Phase.Ready,6900)==Phase.Paused);
        check(Tick(Phase.Ready,7100)==Phase.Translating);
        check(flow.JustWritten==null);
        value=queued;edits++;
        check(Tick(Phase.Editing,7200)==Phase.Replaced);
        check(flow.JustWritten==value);
        check(Tick(Phase.Ready,7300)==Phase.Replaced);
        check(flow.JustWritten==null);
        value="سلام مجدد";edits++;
        Tick(Phase.Paused,8500);Tick(Phase.Ready,8800);
        check(Tick(Phase.Ready,10010)==Phase.WriteFailed);
        var before=writes;
        value=fa;edits++;Tick(Phase.Paused,11000);value="یک پیام تازه";
        Tick(Phase.Ready,11250);check(before==writes);
        fake.Delayed=new();
        edits++;Tick(Phase.Paused,13000);edits++;value="ویرایش";
        check(Tick(Phase.Editing,13100)==Phase.Editing&&writes==before);
        fake.Delayed=null;
        using(var corrected=new InlineSession(false,Mode.Auto,translator)){
            value=fa;edits++;defer=false;
            Phase EditTick(Phase p,long t,bool undo=false)=>corrected.Poll(p,t,undo,()=>edits,Read,Write);
            check(EditTick(Phase.Paused,14000)==Phase.Paused);
            check(EditTick(Phase.Ready,14250)==Phase.Replaced);
            value="Hi, corrected text";edits++;
            check(EditTick(Phase.Editing,14300)==Phase.Editing);
            check(EditTick(Phase.Paused,15300)==Phase.Excluded);
            value+=" سلام";edits++;
            check(EditTick(Phase.Paused,16500)==Phase.Paused);
            check(EditTick(Phase.Ready,16750)==Phase.Replaced&&value=="Hi, corrected text hello my friend");
            check(EditTick(Phase.Ready,17000,true)==Phase.Restored&&value=="Hi, corrected text سلام");
            edits++;value+=" دوباره";
            check(EditTick(Phase.Paused,18300)==Phase.Paused);
            check(EditTick(Phase.Ready,18550)==Phase.Replaced&&value=="Hi, corrected text hello my friend");
        }
        using(var chosen=new InlineSession(false,Mode.Online,translator,Route.MyMemory)){
            value=fa;edits++;var calls=fake.Calls;
            check(chosen.Poll(Phase.Paused,19000,false,()=>edits,Read,Write)==Phase.Paused);
            check(chosen.Poll(Phase.Ready,19250,false,()=>edits,Read,Write)==Phase.Replaced&&chosen.LastProvider=="MyMemory");
            check(fake.Calls==calls+1&&fake.LastHost=="api.mymemory.translated.net");
        }
        using var offline=new InlineSession(false,Mode.Offline,translator,Route.MyMemory);
        var count=fake.Calls;
        offline.Poll(Phase.Paused,0,false,()=>edits,Read,Write);
        check(count==fake.Calls);
        if(!live)return;
        using var real=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
        using var journey=new InlineSession(false,Mode.Online,new Translator(real));
        var gate=new PauseGate();
        var token=gate.Arm();value=fa;defer=false;
        gate.Change(token,0,1000);
        Phase Step(long time)=>journey.Poll(gate.Poll(time),time,false,()=>edits,Read,Write);
        check(Step(999)==Phase.Editing);check(Step(1000)==Phase.Paused);
        Phase result=Phase.Translating;
        for(int i=1;i<=120&&result is Phase.Translating or Phase.Paused;i++){await Task.Delay(90);result=Step(1000+i*90);}
        Console.WriteLine($"Live inline simulation: {result} / {value}");
        check(result==Phase.Replaced&&value.Contains("friend",StringComparison.OrdinalIgnoreCase));
    }
}
