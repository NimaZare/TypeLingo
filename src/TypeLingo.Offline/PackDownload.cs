using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace TypeLingo;
internal static class PackDownload
{
    public static long PartialBytes(string path,long expected){
        try{var f=new FileInfo(path);return f.Exists&&f.Length<=expected?f.Length:0;}
        catch(IOException){return 0;}catch(UnauthorizedAccessException){return 0;}
    }
    public static async Task Fetch(HttpClient web,Uri uri,string path,long expected,IProgress<int> progress,CancellationToken token){
        if(File.Exists(path)&&new FileInfo(path).Length>expected)File.Delete(path);
        long offset=PartialBytes(path,expected);
        progress.Report((int)(offset*88/expected));
        if(offset==expected)return; // Verify the complete file in the caller.
        for(int attempt=0;attempt<2;attempt++){
            token.ThrowIfCancellationRequested();
            using var req=new HttpRequestMessage(HttpMethod.Get,uri);
            if(offset>0)req.Headers.Range=new RangeHeaderValue(offset,null);
            using var res=await web.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
            if(res.StatusCode==HttpStatusCode.RequestedRangeNotSatisfiable&&offset>0){
                File.Delete(path);offset=0;continue;
            }
            res.EnsureSuccessStatusCode();
            if(res.StatusCode==HttpStatusCode.PartialContent){
                var range=res.Content.Headers.ContentRange;
                if(range?.From!=offset||range.Length!=expected||range.To!=expected-1){
                    if(offset>0){File.Delete(path);offset=0;continue;}
                    throw new InvalidDataException("Invalid Content-Range");
                }
            }else if(res.StatusCode==HttpStatusCode.OK){
                offset=0; // Range ignored; overwrite rather than corrupt partial.
                if(res.Content.Headers.ContentLength is long len&&len!=expected)
                    throw new InvalidDataException("Unexpected pack length");
            }else throw new InvalidDataException("Unexpected download response");
            await using var input=await res.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            await using var output=new FileStream(path,offset==0?FileMode.Create:FileMode.Append,FileAccess.Write,FileShare.Read,131072,true);
            if(output.Length!=offset)throw new IOException("Partial file changed");
            byte[] buf=new byte[131072];long total=offset;int percent=-1;
            progress.Report((int)(offset*88/expected));
            int count;
            while((count=await input.ReadAsync(buf,token).ConfigureAwait(false))>0){
                if(total+count>expected)throw new InvalidDataException("Pack exceeds expected size");
                // Finish the buffered write so the next range starts at a known offset.
                await output.WriteAsync(buf.AsMemory(0,count),CancellationToken.None).ConfigureAwait(false);
                total+=count;
                int next=(int)(total*88/expected);if(next!=percent)progress.Report(percent=next);
                token.ThrowIfCancellationRequested();
            }
            if(total!=expected)throw new IOException("Incomplete download");
            return;
        }
        throw new IOException("Could not resume download");
    }
    public static async Task Verify(string path,long size,string digest,CancellationToken token){
        await using var file=File.OpenRead(path);
        if(file.Length!=size)throw new InvalidDataException("Invalid pack length");
        var actual=await SHA256.HashDataAsync(file,token).ConfigureAwait(false);
        if(!Convert.ToHexString(actual).Equals(digest,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Invalid pack hash");
    }
}
