using System;
namespace TypeLingo;
[Flags] public enum Browser { None=0, Chrome=1, Firefox=2 }
public enum Phase { Disabled, Waiting, Excluded, Ready, Editing, Paused, Unavailable, Translating, Replaced, Failed, WriteFailed, InvalidReply, PackMissing, TooLong, Restored }
public static class FieldPolicy
{
    static readonly string[] Excluded={"password","passwd","pwd","passphrase","apikey","credit","taxid","ccnumber","address","signon","signin","signup","confirmation","recovery","birth","bank","privatekey","wallet","captcha","کدملی","شناسه","passcode","secret","otp","onetime","2fa","mfa","verification","pin","card","cvv","cvc","iban","billing","payment","token","securitycode","auth","login","username","email","phone","mobile","account","ssn","رمز","تایید","کارت","موبایل","ایمیل","رایانامه","شمارهتلفن","شمارههمراه","تلفن","کدتأیید","کدتایید","گذرواژه","e-mail","telephone","nationalid","socialsecurity","contactnumber","postalcode","پستالکترونیکی","شمارهتماس","کلمهعبور","passkey","securityanswer","securityquestion","sortcode","routingnumber","iban","nationalinsurance","socialinsurance","seedphrase","mnemonic","apikey","secretrecovery","شناسهملی","کدامنیتی","کلیدخصوصی","عبارتبازیابی","شمارهحساب","شمارهشبا","تاریختولد","نشانی","کدپستی"};
    public static Browser Identify(string app)=>app.ToLowerInvariant() switch {
        "chrome"=>Browser.Chrome,"firefox"=>Browser.Firefox,_=>Browser.None};
    public static bool CanMonitor(bool enabled,Browser browser)=>enabled&&browser is Browser.Chrome or Browser.Firefox;
    public static bool CanMonitor(bool enabled,Browser browser,string process,string[] excluded)=>CanMonitor(enabled,browser)&&!AppExclusions.Contains(excluded,process);
    static bool Identifiable(string value){
        var v=value.Trim().Replace(" ","").Replace("_","").Replace("-","");
        if(v.Length<3||System.Linq.Enumerable.Count(v,char.IsLetter)<3)return false;
        // Generic or generated names do not describe purpose. A meaningful
        // accessible label can independently establish identifiable metadata.
        return !System.Text.RegularExpressions.Regex.IsMatch(v,@"(?i)^(?:input|textinput|inputtext|inputfield|field|fld|generic|edit|textbox|text|value|control|element|entry|editabletext|ctl|txt|tb|id|q|typehere|untitled|anonymous)?[0-9]*$")
            &&!Guid.TryParse(value,out _);
    }
    public static bool Accept(bool? password,bool? readOnly,bool editable,bool inDocument,string id,string description=""){
        if(password!=false||readOnly!=false||!editable||!inDocument)return false;
        if(!Identifiable(id)&&!System.Linq.Enumerable.Any(description.Split('|'),Identifiable))return false;
        return !HasSensitiveMetadata(id,description);
    }
    public static bool AcceptSelection(bool? password,bool focused,bool inScope,string id,string description){
        if(password!=false||!focused||!inScope)return false;
        return (Identifiable(id)||System.Linq.Enumerable.Any(description.Split('|'),Identifiable))&&!HasSensitiveMetadata(id,description);
    }
    public static bool HasSensitiveMetadata(string id,string description){
        string Normalize(string value){
            var b=new System.Text.StringBuilder();
            foreach(char c in value.Normalize(System.Text.NormalizationForm.FormKC)){
                var kind=System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if(char.IsWhiteSpace(c)||kind==System.Globalization.UnicodeCategory.Format||kind==System.Globalization.UnicodeCategory.NonSpacingMark||c is '-' or '_')continue;
                b.Append(c=='ي'?'ی':c=='ك'?'ک':c);
            }
            return b.ToString();
        }
        var key=Normalize(id);
        var label=Normalize(description);
        // Very short descriptions should match a distinct word (not e.g. "typing").
        var words=System.Text.RegularExpressions.Regex.Replace(description,@"([a-z])([A-Z])","$1 $2");
        foreach(var term in Excluded){
            if(key.Contains(term,StringComparison.OrdinalIgnoreCase))return true;
            if(term.Length<=3&&System.Text.RegularExpressions.Regex.IsMatch(words,@"(?i)(?<![\p{L}\p{N}])"+System.Text.RegularExpressions.Regex.Escape(term)+@"(?![\p{L}\p{N}])"))return true;
            if(term.Length>3&&label.Contains(term,StringComparison.OrdinalIgnoreCase))return true;
        }
        return false;
    }
}

// Tokens belong to one subscription. A late event from an old field cannot restart a timer.
public sealed class PauseGate
{
    readonly object sync=new();
    long token,deadline;
    bool armed,editing;
    public long Arm(){
        lock(sync){armed=true;editing=false;return ++token;}
    }
    public void Cancel(){lock(sync){++token;armed=editing=false;}}
    public void Change(long generation,long now,int delay){
        lock(sync){
            if(!armed||generation!=token)return;
            var next=now+Math.Clamp(delay,200,3000);
            deadline=editing?Math.Max(deadline,next):next;
            editing=true;
        }
    }
    public long Remaining(long now){lock(sync)return armed&&editing?Math.Max(1,deadline-now):1;}
    public Phase Poll(long now){
        lock(sync){
            if(!armed)return Phase.Waiting;
            if(!editing)return Phase.Ready;
            if(now<deadline)return Phase.Editing;
            editing=false;
            return Phase.Paused;
        }
    }
}
