using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
namespace TypeLingo;

// Exact, case-insensitive executable names, not wildcard/path rules. Future
// compatibility adapters can use the same exclusion check.
public static class AppExclusions
{
    public const int Limit=128;
    public static bool TryNormalize(string? value,out string name){
        name="";
        var s=value?.Trim()??"";
        if(s.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))s=s[..^4].TrimEnd();
        if(s.Length is <1 or >80||s is "." or ".."||s.EndsWith('.')||
           s.Any(c=>char.IsControl(c)||c is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' or '\0'||
               System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))return false;
        name=s.ToLowerInvariant();return true;
    }
    public static string[] Normalize(IEnumerable<string?>? list){
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(list!=null)foreach(var item in list){
            if(TryNormalize(item,out var name))names.Add(name);
            if(names.Count>=Limit)break;
        }
        return names.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static bool Contains(IEnumerable<string> list,string processName)=>
        TryNormalize(processName,out var name)&&list.Contains(name,StringComparer.OrdinalIgnoreCase);
}

// Conservative whole-draft protection: no masking placeholders or fragments of
// private content are transmitted. The original value is left untouched.
public static class ContentGuard
{
    static readonly Regex Guard=new(
        @"(?ix)
        (?:\b[a-z][a-z0-9+.-]{1,15}:\/\/|\bwww\.|\b(?:mailto|tel|file|data):|@)
        | (?<![\p{L}\p{N}])(?:[a-z0-9-]+\.)+(?:[a-z]{2,24})(?=$|[^\p{L}\p{N}])
        | (?:\p{Nd}[\s\-().+\u200c]*){4}
        | \b(?:password|passwd|passphrase|passcode|secret|token|api[ _-]?key|otp|pin|verification[ _-]?code|private[ _-]?key|credit[ _-]?card|recovery[ _-]?code|access[ _-]?key|client[ _-]?secret)\b
        | (?:رمز|گذرواژه|کلمه[\s\u200c]*عبور|کد[\s\u200c]*(?:تأیید|تایید|ملی|امنیتی|یکبارمصرف)|شماره[\s\u200c]*(?:کارت|تلفن|حساب|همراه)|کلید[\s\u200c]*(?:خصوصی|API))
        | -----BEGIN[\s\S]{0,40}PRIVATE\s+KEY-----
        | \b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\b(?:sk|ghp|github_pat)[_-][A-Za-z0-9_-]{12,}\b|\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.
        | `|=>|</?[a-z][a-z0-9:-]*(?:\s[^<>]*)?>|\b[a-z]:\\|(?:^|\n)\s*(?:\$\s|\#\!|//|/\*)
        | \b(?:class|struct|interface|namespace|enum)\s+[\w.]+\s*\{
        | \b(?:def|function|fn|func)\s+[\w.]+\s*\([^\r\n]*\)\s*(?:[:{]|=>)
        | (?:^|\n)\s*(?:using\s+[\w.]+\s*;|from\s+[\w.]+\s+import\s+\w|import\s+[\w.]+\s*(?:;|$)|(?:const|let|var|int|string|bool|float|double)\s+\w+\s*=|\#include\s*[<""])
        | (?:^|\n)\s*(?:git\s+(?:clone|status|pull|push|commit|checkout|switch|add|fetch|log|diff|rebase|merge|reset)|(?:npm|pnpm|yarn|pip|pip3)\s+(?:install|add|run|uninstall|update)|dotnet\s+(?:build|publish|run|test|restore)|docker(?:\s+compose)?\s+(?:run|build|up|down|pull|exec)|(?:ls|grep|curl|wget|chmod|chown|mkdir|rm|sudo|ssh|scp)\s+(?:-|[~/]))
        | (?:^|\n)\s*[a-z_][a-z0-9_]*\s*=\s*(?:[""]|[0-9]|\[|\{|[a-z_][a-z0-9_]*\()
        | \b(?:select\s+[^;\r\n]{1,100}\s+from\s+\w+|insert\s+into\s+\w+|update\s+\w+\s+set\s+|delete\s+from\s+\w+)
        | \{\s*""[^""\r\n]{1,100}""\s*:|\b\w+\s*\([^\r\n]*\)\s*;
        | (?:^|\n)\s*(?:print|console\.log|System\.Console\.WriteLine|Console\.WriteLine|echo|printf)\s*\([^\r\n]*\)\s*;?\s*(?:$|\n)
        | \b\w+\s*(?:\+\+|--|:=|==|!=|&&|\|\|)|\b\w+\s*=\s*[^\r\n;]+;
        ",RegexOptions.Compiled|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(30));
    public static bool IsProtected(string text){
        // Treat malformed/very long material as unsafe, and scan past invisible
        // formatting characters (except normal word joining/whitespace).
        if(text.Length>Translator.MaxLength)return true;
        var normalized=new StringBuilder(text.Length);
        foreach(char ch in text){
            var kind=System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if(kind==System.Globalization.UnicodeCategory.Format)continue;
            if(char.IsControl(ch)&&ch is not ('\r' or '\n' or '\t'))return true;
            normalized.Append(ch);
        }
        try{return Guard.IsMatch(normalized.ToString().Normalize(NormalizationForm.FormKC));}
        catch(ArgumentException){return true;}catch(RegexMatchTimeoutException){return true;}
    }
}
public sealed class ProtectedContentException : InvalidOperationException
{
    public ProtectedContentException():base("Protected text; no translation request was made."){}
}
public sealed class OnlinePermissionException : InvalidOperationException
{
    public OnlinePermissionException():base("Online translation has not been authorized."){}
}

// Locks the start of each actual HTTPS request against permission revocation.
// A request already sent cannot be recalled; revoking cancels pending work and
// prevents all new requests, including a secondary provider.
public sealed class OnlineAccess(Func<bool>? canSend=null)
{
    readonly object sync=new();
    bool enabled;
    public bool Allowed{get{lock(sync)return enabled&&canSend?.Invoke()!=false;}}
    System.Threading.CancellationTokenSource lifetime=new();
    public void Update(bool allow){
        System.Threading.CancellationTokenSource? old=null;
        lock(sync){
            if(enabled==allow)return;
            enabled=allow;
            if(!allow){old=lifetime;lifetime=new();}
        }
        if(old!=null){try{old.Cancel();}finally{old.Dispose();}}
    }
    public async System.Threading.Tasks.Task<T> Run<T>(Func<System.Threading.CancellationToken,System.Threading.Tasks.Task<T>> request,System.Threading.CancellationToken token){
        System.Threading.CancellationTokenSource linked;
        System.Threading.Tasks.Task<T> pending;
        lock(sync){
            if(!enabled||canSend?.Invoke()==false)throw new OnlinePermissionException();
            linked=System.Threading.CancellationTokenSource.CreateLinkedTokenSource(token,lifetime.Token);
            try{linked.Token.ThrowIfCancellationRequested();pending=request(linked.Token);}
            catch{linked.Dispose();throw;}
        }
        using(linked){
            try{
                var result=await pending.ConfigureAwait(false);
                if(linked.IsCancellationRequested){if(result is IDisposable disposable)disposable.Dispose();linked.Token.ThrowIfCancellationRequested();}
                return result;
            }catch(OperationCanceledException) when(!token.IsCancellationRequested&&linked.IsCancellationRequested){
                throw new OnlinePermissionException();
            }
        }
    }
}
