using System;
using System.IO;
using TypeLingo;
static class CompatibilityTests
{
    public static void Run(Action<bool> check,string directory){
        (string,AppFamily)[] apps={
            ("chrome",AppFamily.Chrome),("chrome.exe",AppFamily.Chrome),("Firefox",AppFamily.Firefox),("msedge",AppFamily.Edge),
            ("Telegram.exe",AppFamily.Telegram),("ChatGPT",AppFamily.ChatGPT),("WhatsApp.Root",AppFamily.WhatsApp),
            ("Discord",AppFamily.Discord),("notepad",AppFamily.Notepad),("WINWORD",AppFamily.Word),
            ("outlook",AppFamily.Outlook),("olk",AppFamily.Outlook),("Code",AppFamily.VSCode),("Slack",AppFamily.Slack),
            ("DiscordCanary",AppFamily.Discord),("Code - Insiders",AppFamily.VSCode)};
        foreach(var (name,app) in apps){
            check(AppCompatibility.Identify(name)==app);
            check(AppCompatibility.Enabled(true,app,name,[]));
            check(!AppCompatibility.Enabled(true,app,name,AppExclusions.Normalize([name])));
            check(!AppCompatibility.Enabled(false,app,name,[]));
        }
        foreach(var unknown in new[]{"explorer","cmd","powershell","msedgewebview2","chromehelper","passwordmanager","unknown",""})
            check(AppCompatibility.Identify(unknown)==AppFamily.Unknown);
        foreach(var browser in new[]{AppFamily.Chrome,AppFamily.Firefox,AppFamily.Edge}){
            check(AppCompatibility.AutoControl(browser,true,false,true,true,false,"message","Message"));
            check(!AppCompatibility.AutoControl(browser,true,false,true,false,true,"message","Message")); // browser chrome
            check(!AppCompatibility.AutoControl(browser,false,true,true,true,true,"message","Message")); // document-wide write
            check(!AppCompatibility.AutoControl(browser,true,false,false,true,true,"message","Message"));
        }
        foreach(var app in new[]{AppFamily.Telegram,AppFamily.ChatGPT,AppFamily.WhatsApp,AppFamily.Discord,AppFamily.Word,AppFamily.Outlook,AppFamily.Slack,AppFamily.Notepad}){
            check(AppCompatibility.AutoControl(app,true,false,true,false,true,"message","Message"));
            check(!AppCompatibility.AutoControl(app,true,false,true,true,false,"message","Message"));
            check(!AppCompatibility.AutoControl(app,true,false,false,true,true,"message","Message"));
        }
        check(AppCompatibility.AutoControl(AppFamily.Notepad,false,true,true,true,true,"note","Text editor"));
        check(!AppCompatibility.AutoControl(AppFamily.Word,false,true,true,true,true,"document","Document"));
        check(!AppCompatibility.AutoControl(AppFamily.Outlook,false,true,true,true,true,"body","Document"));
        check(!AppCompatibility.AutoControl(AppFamily.VSCode,true,false,true,true,true,"inputarea","Editor content"));
        check(!AppCompatibility.AutoControl(AppFamily.VSCode,true,false,true,true,true,"terminal","Terminal"));
        check(AppCompatibility.AutoControl(AppFamily.VSCode,true,false,true,true,true,"chat","Chat prompt"));
        check(!AppCompatibility.AutoControl(AppFamily.Unknown,true,false,true,true,true,"chat","Chat prompt"));
        check(AppCompatibility.ProviderAllowed(AppFamily.Chrome,"chrome",false,false,false));
        check(!AppCompatibility.ProviderAllowed(AppFamily.Chrome,"firefox",false,true,true));
        check(!AppCompatibility.ProviderAllowed(AppFamily.Telegram,"telegram",false,false,false));
        check(AppCompatibility.ProviderAllowed(AppFamily.Telegram,"telegram",false,true,false));
        check(AppCompatibility.ProviderAllowed(AppFamily.ChatGPT,"msedgewebview2",false,true,true));
        check(!AppCompatibility.ProviderAllowed(AppFamily.ChatGPT,"msedgewebview2",false,true,false));
        check(!AppCompatibility.ProviderAllowed(AppFamily.ChatGPT,"msedgewebview2",false,false,true));
        check(!AppCompatibility.ProviderAllowed(AppFamily.Chrome,"msedgewebview2",false,true,true));
        check(!AppCompatibility.ProviderAllowed(AppFamily.Unknown,"msedgewebview2",false,true,true));
        check(AppCompatibility.HostFrame("ApplicationFrameHost")&&!AppCompatibility.HostFrame("explorer"));
        check(FieldPolicy.AcceptSelection(false,true,true,"message","Message"));
        check(!FieldPolicy.AcceptSelection(null,true,true,"message","Message"));
        check(!FieldPolicy.AcceptSelection(true,true,true,"message","Message"));
        check(!FieldPolicy.AcceptSelection(false,false,true,"message","Message"));
        check(!FieldPolicy.AcceptSelection(false,true,false,"message","Message"));
        check(!FieldPolicy.AcceptSelection(false,true,true,"generic","Edit"));
        check(!FieldPolicy.AcceptSelection(false,true,true,"message","Password"));
        check(MonitorCadence.Wait(false,false,false,Phase.Disabled,false,1)==System.Threading.Timeout.Infinite);
        check(MonitorCadence.Wait(true,true,true,Phase.Ready,false,1)==550);
        check(MonitorCadence.Wait(true,true,true,Phase.Ready,true,1)==1100);
        check(MonitorCadence.Wait(true,false,false,Phase.Waiting,false,1)==800);
        check(MonitorCadence.Wait(true,false,false,Phase.Waiting,true,1)==1500);
        check(MonitorCadence.Wait(true,true,true,Phase.Editing,false,10)==10);
        check(MonitorCadence.Wait(true,true,true,Phase.Editing,true,10)==10);
        check(MonitorCadence.Wait(true,true,true,Phase.Translating,false,1)==65);
        check(MonitorCadence.Wait(true,true,true,Phase.Translating,true,1)==110);
        var gate=new PauseGate();var token=gate.Arm();gate.Change(token,1000,1000);
        check(gate.Remaining(1100)==900&&gate.Remaining(2000)==1&&gate.Poll(2000)==Phase.Paused);
        var pref=new Preferences();check(!pref.BatterySaver);
        pref.SetBatterySaver(true);
        var file=Path.Combine(directory,"perf-prefs.json");pref.Save(file);
        pref=Preferences.Load(file);check(pref.BatterySaver);
        var preset=pref.Shortcuts;check(preset.Selection.Display=="Ctrl + Shift + F10");
        check((preset with{Enable=preset.Selection}).Valid()&&(preset with{Enable=preset.Selection}).Selection.IsNone);
        check(!(preset with{QuickTranslate=preset.Enable}).Valid());
        check(pref.SetShortcuts(preset with{QuickTranslate=new KeyGesture(3,0x51)}));
        pref.Save(file);pref=Preferences.Load(file);check(pref.Shortcuts.Selection.Display=="Ctrl + Alt + Q");
        check(pref.SetShortcuts(pref.Shortcuts with{QuickTranslate=KeyGesture.None}));
        pref.Save(file);pref=Preferences.Load(file);check(pref.Shortcuts.Selection.IsNone);
        if(RepoSource.Exists("FieldMonitor.cs")){
            var monitor=RepoSource.Read("FieldMonitor.cs");var win=RepoSource.Read("WindowsCompatibility.cs");
            var selection=RepoSource.Read("QuickSelection.cs");var inline=RepoSource.Read("InlineMonitor.cs");
            check(monitor.Contains("Automation.AddAutomationFocusChangedEventHandler")&&monitor.Contains("MonitorCadence.Wait"));
            check(monitor.Contains("ValuePattern.ValueProperty")&&monitor.Contains("gate.Change")&&monitor.Contains("wake.Set()"));
            check(monitor.Contains("current.Excluded.SequenceEqual")&&monitor.Contains("current.Battery==battery"));
            check(win.Contains("Descendant(pid,focusPid)")&&win.Contains("AutomationElement.FromHandle(win)")&&win.Contains("AppExclusions.Contains(c.Excluded,provider)"));
            check(win.Contains("Flag(focus,ValuePattern.IsReadOnlyProperty)")&&win.Contains("ValuePattern.Pattern")&&inline.Contains("Inspect(c,window,current,false"));
            check(selection.Contains("p.GetSelection()")&&selection.Contains("GetText(Translator.MaxLength+1)")&&selection.Contains("ContentGuard.IsProtected(text)"));
            check(selection.Contains("Inspect(c,win,focus,true")&&!selection.Contains("Clipboard.Set")&&!selection.Contains("SendInput"));
            check(RepoSource.Read("MainWindow.xaml.cs").Contains("keySelection=RegisterGesture(6,p.Selection)")&&RepoSource.Read("TranslateUI.cs").Contains("TranslateDialog(result.Text,true)"));
            check(RepoSource.Read("MainWindow.xaml.cs").Contains("image.Freeze()")&&RepoSource.Read("GuideUI.cs").Contains("GuideLeading(text)"));
            var hook=RepoSource.Read("ForegroundWake.cs");
            check(hook.Contains("SetWinEventHook(3,3")&&hook.Contains("ForegroundSignal()")&&hook.Contains("UnhookWinEvent"));
            check(File.Exists("tools/Measure-TypeLingo.ps1"));
        }
        Console.WriteLine("Cadence: attached idle fallback 75 ms → 550 ms; saver 1100 ms (event wakeups are additional; not a Windows CPU benchmark).");
    }
}
