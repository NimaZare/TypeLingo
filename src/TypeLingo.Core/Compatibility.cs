using System;
namespace TypeLingo;

// Explicit process families. A registered family is only a candidate for UIA
// compatibility, never permission to read arbitrary controls in that process.
public enum AppFamily { Unknown,Chrome,Firefox,Edge,Telegram,ChatGPT,WhatsApp,Discord,Notepad,Word,Outlook,VSCode,Slack }
public static class AppCompatibility
{
    public static AppFamily Identify(string name){
        if(!AppExclusions.TryNormalize(name,out var process))return AppFamily.Unknown;
        return process switch{
            "chrome"=>AppFamily.Chrome,"firefox"=>AppFamily.Firefox,"msedge"=>AppFamily.Edge,
            "telegram" or "telegramdesktop"=>AppFamily.Telegram,
            "chatgpt" or "chatgptdesktop"=>AppFamily.ChatGPT,
            "whatsapp" or "whatsapp.root" or "whatsappdesktop"=>AppFamily.WhatsApp,
            "discord" or "discordcanary" or "discordptb"=>AppFamily.Discord,
            "notepad"=>AppFamily.Notepad,"winword"=>AppFamily.Word,
            "outlook" or "olk"=>AppFamily.Outlook,
            "code" or "code - insiders" or "code-insiders"=>AppFamily.VSCode,
            "slack"=>AppFamily.Slack,_=>AppFamily.Unknown};
    }
    public static bool Browser(AppFamily a)=>a is AppFamily.Chrome or AppFamily.Firefox or AppFamily.Edge;
    public static bool HostFrame(string process)=>process.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase);
    public static bool WebViewProvider(string process)=>process.Equals("msedgewebview2",StringComparison.OrdinalIgnoreCase);
    public static bool WebViewHost(AppFamily a)=>a is AppFamily.ChatGPT or AppFamily.WhatsApp or AppFamily.Outlook or AppFamily.Telegram;
    public static bool Enabled(bool active,AppFamily app,string process,string[] exclusions)=>
        active&&app!=AppFamily.Unknown&&!AppExclusions.Contains(exclusions,process);
    public static bool ProviderAllowed(AppFamily host,string provider,bool samePid,bool verifiedRoot,bool verifiedDescendant){
        if(WebViewProvider(provider))return WebViewHost(host)&&verifiedRoot&&verifiedDescendant;
        if(samePid)return host!=AppFamily.Unknown;
        return Identify(provider)==host&&host!=AppFamily.Unknown&&(Browser(host)||verifiedRoot);
    }
    public static bool AutoControl(AppFamily app,bool edit,bool document,bool valuePattern,bool inDocument,bool rootVerified,string id,string metadata){
        if(app==AppFamily.Unknown||!valuePattern)return false;
        if(Browser(app))return edit&&inDocument;
        if(!rootVerified)return false;
        // Word, Outlook and other formatted documents must never be replaced
        // as a whole. Only their standard editable controls are candidates.
        if(!edit&&!(document&&app==AppFamily.Notepad))return false;
        if(app==AppFamily.VSCode){
            var key=(id+" "+metadata).ToLowerInvariant();
            // Restrict the IDE to clearly identified prompt/chat/search inputs;
            // the code editor, terminal and source buffers are never auto-edited.
            if(key.Contains("editorcontent")||key.Contains("inputarea")||key.Contains("terminal")||key.Contains("codeeditor"))return false;
            if(!(key.Contains("chat")||key.Contains("prompt")||key.Contains("message")||key.Contains("search")||key.Contains("quickinput")))return false;
        }
        return true;
    }
}
public static class MonitorCadence
{
    public static int Wait(bool enabled,bool attached,bool eligibleApp,Phase phase,bool battery,long deadlineRemaining){
        if(!enabled)return System.Threading.Timeout.Infinite;
        if(phase==Phase.Unavailable)return battery?1000:600;
        if(!attached)return eligibleApp?(battery?500:250):(battery?1500:800);
        if(phase is Phase.Paused or Phase.Translating)return battery?110:65;
        if(phase==Phase.Editing)return (int)Math.Clamp(deadlineRemaining,1,battery?600:350);
        return battery?1100:550;
    }
}
