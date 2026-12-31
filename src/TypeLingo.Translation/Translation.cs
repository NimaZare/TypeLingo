using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace TypeLingo;

public enum Route { Auto, Google, MyMemory }
public record Result(string Text,string Provider);
public sealed class Translator(HttpClient http,ILocalTranslation? local=null,OnlineAccess? access=null)
{
    public const int MaxLength=1000;
    public bool HasPack(bool reverse)=>local?.Ready(reverse)==true;
    public async Task<Result> Translate(string text,bool reverse,Mode mode,Route route,CancellationToken token,Func<bool>? stillCurrent=null){
        RequireCurrent(token,stillCurrent);
        if(string.IsNullOrWhiteSpace(text)||text.Length>MaxLength)throw new ArgumentException("Length");
        if(!Enum.IsDefined(mode)||!Enum.IsDefined(route))throw new ArgumentException("Invalid mode or provider");
        if(ContentGuard.IsProtected(text))throw new ProtectedContentException();
        if(mode==Mode.Offline){
            if(!HasPack(reverse))throw new InvalidOperationException("Language pack required");
            RequireCurrent(token,stillCurrent);
            return await local!.Translate(text,reverse,token).ConfigureAwait(false);
        }
        try{return await Remote(text,reverse,mode,route,token,stillCurrent).ConfigureAwait(false);}
        catch(Exception ex) when(mode==Mode.Auto&&!token.IsCancellationRequested&&HasPack(reverse)&&
                ex is HttpRequestException or JsonException or OperationCanceledException or ArgumentException){
            RequireCurrent(token,stillCurrent);
            if(access?.Allowed==false)throw new OnlinePermissionException();
            return await local!.Translate(text,reverse,token).ConfigureAwait(false);
        }
    }
    async Task<Result> Remote(string text,bool reverse,Mode mode,Route route,CancellationToken token,Func<bool>? stillCurrent)
    {
        RequireCurrent(token,stillCurrent);
        if(mode==Mode.Offline)throw new InvalidOperationException("Offline");
        if(string.IsNullOrWhiteSpace(text)||text.Length>MaxLength)throw new ArgumentException("Length");
        string from=reverse?"en":"fa",to=reverse?"fa":"en";
        var query=Uri.EscapeDataString(text);
        if(route!=Route.MyMemory){
            try{
                var uri=$"https://translate.googleapis.com/translate_a/single?client=gtx&sl={from}&tl={to}&dt=t&q={query}";
                using var doc=await Request(uri,token,stillCurrent).ConfigureAwait(false);
                var root=doc.RootElement;
                if(root.ValueKind!=JsonValueKind.Array||root.GetArrayLength()==0||root[0].ValueKind!=JsonValueKind.Array)
                    throw new JsonException();
                var result=new StringBuilder();
                foreach(var row in root[0].EnumerateArray()){
                    if(row.ValueKind!=JsonValueKind.Array||row.GetArrayLength()==0||row[0].ValueKind!=JsonValueKind.String)throw new JsonException();
                    result.Append(row[0].GetString());
                }
                if(string.IsNullOrWhiteSpace(result.ToString()))throw new JsonException();
                RequireCurrent(token,stillCurrent);
                return new(result.ToString(),"Google Translate");
            }
            catch(Exception ex) when(route==Route.Auto && !token.IsCancellationRequested &&
                ex is HttpRequestException or JsonException or OperationCanceledException){}
        }
        RequireCurrent(token,stillCurrent);
        if(Encoding.UTF8.GetByteCount(text)>500)throw new ArgumentException("MyMemory");
        var endpoint=$"https://api.mymemory.translated.net/get?q={query}&langpair={from}%7C{to}";
        using var reply=await Request(endpoint,token,stillCurrent).ConfigureAwait(false);
        var data=reply.RootElement;
        if(data.ValueKind!=JsonValueKind.Object||!data.TryGetProperty("responseStatus",out var status)||status.ToString()!="200"||
           (data.TryGetProperty("quotaFinished",out var quota)&&quota.ValueKind==JsonValueKind.True)||
           !data.TryGetProperty("responseData",out var body)||body.ValueKind!=JsonValueKind.Object||
           !body.TryGetProperty("translatedText",out var value)||value.ValueKind!=JsonValueKind.String||
           string.IsNullOrWhiteSpace(value.GetString()))throw new JsonException();
        RequireCurrent(token,stillCurrent);
        var selected=value.GetString()!;
        // Prefer quality-rated, exact source matches over unreviewed subtitle fragments.
        int best=0;
        if(data.TryGetProperty("matches",out var matches)&&matches.ValueKind==JsonValueKind.Array)
            foreach(var item in matches.EnumerateArray()){
                if(item.ValueKind!=JsonValueKind.Object||!item.TryGetProperty("segment",out var segment)||
                    segment.ValueKind!=JsonValueKind.String||segment.GetString()!=text||
                    !item.TryGetProperty("quality",out var q)||!int.TryParse(q.ToString(),out int score)||score<=best||
                    !item.TryGetProperty("translation",out var candidate)||candidate.ValueKind!=JsonValueKind.String||
                    string.IsNullOrWhiteSpace(candidate.GetString()))continue;
                best=score;selected=candidate.GetString()!;
            }
        return new(WebUtility.HtmlDecode(selected),"MyMemory");
    }
    static void RequireCurrent(CancellationToken token,Func<bool>? stillCurrent){
        token.ThrowIfCancellationRequested();
        if(stillCurrent?.Invoke()==false)throw new OperationCanceledException();
    }
    Task<JsonDocument> Request(string uri,CancellationToken token,Func<bool>? stillCurrent)=>
        access==null?RequestCore(uri,token,stillCurrent):access.Run(t=>RequestCore(uri,t,stillCurrent),token);
    async Task<JsonDocument> RequestCore(string uri,CancellationToken token,Func<bool>? stillCurrent){
        RequireCurrent(token,stillCurrent);
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        using var response=await http.GetAsync(uri,timeout.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false));
    }
}
