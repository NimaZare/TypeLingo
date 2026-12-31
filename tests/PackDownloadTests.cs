using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using TypeLingo;
static class PackDownloadTests
{
    sealed class Fake(byte[] data):HttpMessageHandler{
        public long? Seen;public bool IgnoreRange,RejectRange,WrongRange;public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
            Calls++;Seen=req.Headers.Range?.Ranges.Single().From;
            if(RejectRange&&Seen.HasValue)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));
            long start=IgnoreRange?0:Seen??0;
            var response=new HttpResponseMessage(start>0?HttpStatusCode.PartialContent:HttpStatusCode.OK);
            response.Content=new ByteArrayContent(data[(int)start..]);
            if(start>0)response.Content.Headers.ContentRange=new ContentRangeHeaderValue(start+(WrongRange?1:0),data.Length-1,data.Length);
            return Task.FromResult(response);
        }
    }
    sealed class CancelWhenStarted(CancellationTokenSource source):IProgress<int>{
        public void Report(int value){if(value>0)source.Cancel();}
    }
    public static async Task Run(Action<bool> check,string directory){
        var bytes=Enumerable.Range(0,300000).Select(i=>(byte)(i%251)).ToArray();
        var digest=Convert.ToHexString(SHA256.HashData(bytes));
        var file=Path.Combine(directory,"resume.partial");
        var uri=new Uri("https://test.invalid/model");
        var fake=new Fake(bytes);
        using var http=new HttpClient(fake);
        await File.WriteAllBytesAsync(file,bytes[..1000]);
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Seen==1000&&fake.Calls==1&&File.ReadAllBytes(file).SequenceEqual(bytes));
        await PackDownload.Verify(file,bytes.Length,digest,default);check(true);
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Calls==1);
        fake.IgnoreRange=true;await File.WriteAllBytesAsync(file,bytes[..1700]);
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Seen==1700&&File.ReadAllBytes(file).SequenceEqual(bytes));
        fake.IgnoreRange=false;fake.RejectRange=true;await File.WriteAllBytesAsync(file,bytes[..600]);
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Seen==null&&File.ReadAllBytes(file).SequenceEqual(bytes));
        fake.RejectRange=false;fake.WrongRange=true;await File.WriteAllBytesAsync(file,bytes[..400]);
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Seen==null&&File.ReadAllBytes(file).SequenceEqual(bytes));
        fake.WrongRange=false;File.Delete(file);using var pause=new CancellationTokenSource();
        try{await PackDownload.Fetch(http,uri,file,bytes.Length,new CancelWhenStarted(pause),pause.Token);check(false);}
        catch(OperationCanceledException){check(PackDownload.PartialBytes(file,bytes.Length)>0&&new FileInfo(file).Length<bytes.Length);}
        long saved=new FileInfo(file).Length;
        await PackDownload.Fetch(http,uri,file,bytes.Length,new Progress<int>(),default);
        check(fake.Seen==saved&&File.ReadAllBytes(file).SequenceEqual(bytes));
        await PackDownload.Verify(file,bytes.Length,digest,default);check(true);
        bytes[0]^=1;await File.WriteAllBytesAsync(file,bytes);
        try{await PackDownload.Verify(file,bytes.Length,digest,default);check(false);}
        catch(InvalidDataException){check(true);}
    }
}
