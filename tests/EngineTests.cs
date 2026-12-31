using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
namespace TypeLingo;
static class EngineTests
{
    sealed class Fake:HttpMessageHandler{
        public int Calls;
        public string Last="";
        public string Google="[[[\"Good \"],[\"day\"]]]";
        public string Backup="{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"Hi &amp; bye\"}}";
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            Calls++;Last=request.RequestUri!.AbsoluteUri;
            var text=request.RequestUri.Host=="translate.googleapis.com"?Google:Backup;
            return Task.FromResult(new HttpResponseMessage(text=="429"?HttpStatusCode.TooManyRequests:HttpStatusCode.OK){Content=new StringContent(text)});
        }
    }
    public static async Task Run(Action<bool> check,bool live){
        var fake=new Fake();
        using var client=new HttpClient(fake);
        var engine=new Translator(client);
        Task<Result> Run(string text,Route route=Route.Auto,Mode mode=Mode.Auto,CancellationToken token=default)=>
            engine.Translate(text,false,mode,route,token);
        async Task Reject<T>(Task<Result> request) where T:Exception{
            try{await request;check(false);}catch(T){check(true);}
        }
        check((await Run("سلام & +")).Text=="Good day");
        check(fake.Calls==1&&fake.Last.Contains("sl=fa&tl=en")&&fake.Last.Contains("%26%20%2B"));
        await Reject<InvalidOperationException>(Run("abc",mode:Mode.Offline));
        await Reject<ArgumentException>(Run("  "));
        await Reject<ArgumentException>(Run(new string('x',1001)));
        await Reject<OperationCanceledException>(Run("test",token:new CancellationToken(true)));
        check(fake.Calls==1);
        fake.Google="429";
        check((await Run("سلام")).Text=="Hi & bye"&&fake.Calls==3);
        await Reject<HttpRequestException>(Run("test",Route.Google));
        check(fake.Calls==4);
        fake.Google="[]";
        check((await Run("سلام")).Provider=="MyMemory");
        await Reject<ArgumentException>(Run(new string('س',251),Route.MyMemory));
        await engine.Translate("hello",true,Mode.Online,Route.MyMemory,default);
        check(fake.Last.Contains("langpair=en%7Cfa"));
        fake.Backup="{\"responseStatus\":403}";
        await Reject<JsonException>(Run("abc"));
        fake.Backup="""{"responseStatus":200,"responseData":{"translatedText":"bad"},"matches":[{"segment":"سلام","quality":74,"translation":"Hi"},{"segment":"other","quality":98,"translation":"ignored"}]}""";
        check((await Run("سلام",Route.MyMemory)).Text=="Hi");
        if(!live)return;
        using var real=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
        foreach(var route in new[]{Route.Google,Route.MyMemory})
        foreach(bool reverse in new[]{true,false}){
            var result=await new Translator(real).Translate(reverse?"Hello":"سلام",reverse,Mode.Online,route,default);
            Console.WriteLine($"{route} {reverse}: {result.Text}");
            check(reverse?result.Text.Contains("سلام"):result.Text.ToLowerInvariant().Trim(' ','.','!') is "hello" or "hi" or "hey");
        }
    }
}
