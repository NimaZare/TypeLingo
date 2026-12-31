using System;
using System.Linq;
using System.IO;
using TypeLingo;
static class UiTests
{
    public static void Run(Action<bool> check){
        check(UiPreferences.TryDelay("۱۲۳۴",out var delay)&&delay==1234);
        check(UiPreferences.TryDelay("١٥٠٠",out delay)&&delay==1500);
        check(UiPreferences.TryDelay(" 300 ",out delay)&&delay==300);
        foreach(var bad in new[]{"199","3001","1.5","۱٫۵","-500","abc",""})check(!UiPreferences.TryDelay(bad,out _));
        check(UiPreferences.DelayText(1250,true)=="1.25 s");
        check(UiPreferences.DelayText(1250,false)=="۱٫۲۵ ثانیه");
        check(Palette.IsLight(AppearanceMode.Light,false)&&!Palette.IsLight(AppearanceMode.Dark,true));
        check(Palette.IsLight(AppearanceMode.System,true)&&!Palette.IsLight(AppearanceMode.System,false));
        check(Palette.Color("0C2044",false)=="0C2044"&&Palette.Color("0C2044",true)=="EAF4FF");
        check(Palette.Color("F6FAFF",true)=="20314D"&&Palette.Color("F6FAFF",false)=="F6FAFF");
        check(Palette.Color("102444",true)=="102444");
        static double Luminance(string hex){
            double C(int value){double v=value/255d;return v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);}
            return .2126*C(Convert.ToInt32(hex[..2],16))+.7152*C(Convert.ToInt32(hex[2..4],16))+.0722*C(Convert.ToInt32(hex[4..6],16));
        }
        static double Contrast(string text,string background,bool light){
            double a=Luminance(Palette.Color(text,light)),b=Luminance(Palette.Color(background,light));
            return (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);
        }
        foreach(bool light in new[]{false,true}){
            check(Contrast("F6FAFF","263B68",light)>=4.5);
            check(Contrast("F5FAFF","253961",light)>=4.5);
            check(Contrast("BDF6FF","245B94",light)>=4.5);
        }
        check(UiPreferences.RouteFor(ProviderPreference.Default,Mode.Auto)==Route.Auto);
        check(UiPreferences.RouteFor(ProviderPreference.Default,Mode.Online)==Route.Google);
        check(UiPreferences.RouteFor(ProviderPreference.MyMemory,Mode.Auto)==Route.MyMemory);
        check(UiPreferences.RouteFor(ProviderPreference.Google,Mode.Auto)==Route.Google);
        check(UiPreferences.RouteFor(ProviderPreference.GoogleThenMyMemory,Mode.Online)==Route.Auto);
        var win=ShortcutProfile.Preset(true,false);var alt=ShortcutProfile.Preset(false,false);var shift=ShortcutProfile.Preset(false,true);
        check(win.Valid()&&alt.Valid()&&shift.Valid());
        check(win.Enable.Display=="Ctrl + Win + T"&&win.Disable.Display=="Ctrl + Win + Esc"&&win.Swap.Display=="Ctrl + Win + S");
        check(alt.ToggleEnable&&alt.Enable.Display=="Ctrl + Alt + T"&&alt.Swap.Display=="Ctrl + Alt + L");
        check(shift.Enable.Display=="Ctrl + Shift + T"&&shift.Undo.Display=="Ctrl + Shift + F9");
        check(!new KeyGesture(4,0x54).Valid&&!new KeyGesture(16,0x54).Valid&&!new KeyGesture(2,0).Valid);
        check(new KeyGesture(7,0x87).Valid&&new KeyGesture(7,0x87).KeyName=="F24");
        check(KeyGesture.None.Valid&&KeyGesture.None.IsNone);
        check(!(win with{Swap=win.Enable}).Valid());
        check((win with{Swap=KeyGesture.None,Disable=KeyGesture.None}).Valid());
        check(!(win with{Enable=null!}).Valid());
        // Source-level route check: the startup controls cannot reappear in Shortcuts.
        if(RepoSource.Exists("SettingsUI.cs")){
            var code=RepoSource.Read("SettingsUI.cs");var cut=code.IndexOf("void ConfigureShortcuts()",StringComparison.Ordinal);
            check(cut>0&&code[..cut].Contains("Startup.Set(")&&code[..cut].Contains("vm.SetStartEnabled("));
            check(!code[cut..].Contains("Startup.Set(")&&!code[cut..].Contains("vm.SetStartEnabled("));
            var home=RepoSource.Read("MainWindow.xaml.cs");
            check(home.Contains("GeneralSettings),")&&home.Contains("ConfigureShortcuts),")&&home.Contains("53,ConfigureShortcuts)"));
            var theme=RepoSource.Read("Theme.cs");
            var xaml=RepoSource.Read("MainWindow.xaml");
            var detection=RepoSource.Read("DetectionUI.cs");
            var guide=RepoSource.Read("GuideUI.cs");
            var monitor=RepoSource.Read("FieldMonitor.cs");
            check(home.Contains("selected=ActiveSection==n.icon")&&home.Contains("if(selected)Box(14,y"));
            check(theme.Contains("ActiveSection=id")&&theme.Contains("ActiveSection=\"home\""));
            check(xaml.Contains("SectionHost")&&xaml.Contains("Width=\"1116\" Height=\"836\" ClipToBounds=\"True\""));
            check(theme.Contains("GridUnitType.Star")&&theme.Contains("VerticalScrollBarVisibility=ScrollBarVisibility.Auto")&&!theme.Contains(".ShowDialog()"));
            check(home.Contains("Forms.MouseButtons.Left)ToggleTrayWindow()")&&!home.Contains("tray.DoubleClick"));
            check(home.Contains("if(IsVisible&&WindowState!=WindowState.Minimized)HideToTray();else Open();"));
            check(home.Contains("CloseSection();FitCompact();Show();")&&home.Contains("CloseSection();Hide();"));
            check(guide.Contains("Grid.SetColumn(icon,0)")&&guide.Contains("Grid.SetColumn(text,1)")&&guide.Contains("GuideLeading(heading)")&&guide.Contains("text.TextAlignment=TextAlignment.Left"));
            check(!detection.Contains("pauses")&&!detection.Contains("allowed")&&!monitor.Contains("Browser Allowed"));
            check(detection.Contains("monitor.Apply(vm.Enabled&&vm.CanEnable&&!sessionLocked,vm.Delay")&&monitor.Contains("AppCompatibility.Identify(proc.ProcessName)"));
            check(theme.Contains("old?.OnClosed()")&&theme.Contains("ReferenceEquals(current,section)"));
            check(RepoSource.Read("PacksUI.cs").Contains("dialog.Closed+=(_,_)=>job?.Cancel()"));
            check(RepoSource.Read("TranslateUI.cs").Contains("vm.Selected!=mode||vm.Provider!=preference"));
            check(home.Contains("OnlineDestinations()")); // activation tooltip is still informative
            check(!home.Contains("365,381,492,28")&&!home.Contains("Eligible field text goes to"));
            check(!home.Contains("Field detection")&&!home.Contains("live=Label")&&!detection.Contains("void Privacy("));
            check(home.IndexOf("(\"update\"",StringComparison.Ordinal)<home.IndexOf("(\"guide\"",StringComparison.Ordinal)&&home.IndexOf("(\"guide\"",StringComparison.Ordinal)<home.IndexOf("(\"about\"",StringComparison.Ordinal));
            check(!home.Contains("(\"privacy\"")&&guide.Contains("},\"guide\");"));
            check(home.Contains("Box(688,603,1,53,0)")&&home.Contains("engineLabel=Status(286")&&home.Contains("Status(688,\"box\""));
            check(guide.Contains("Google first, then MyMemory")&&guide.Contains("not two simultaneous engines"));
            check(guide.Contains("System tray icon colors")&&guide.Contains("Safe use")&&guide.Contains("Troubleshooting")&&guide.Contains("frame.BringIntoView()"));
            foreach(var color in new[]{"gray","blue","orange","green","red"})check(guide.Contains("Legend(\""+color+"\""));
            check(!theme.Contains("Public repository planned for release")&&theme.Contains("MIT license • Free to use"));
            check(theme.Contains("Platform(\"windows\",\"Windows 10 & 11 • x64\",true)")&&theme.Contains("Platform(\"linux\",\"Linux • x64\",true,true)")&&theme.Contains("Preview support")&&theme.Contains("Platform(\"macos\",\"macOS\",false)")&&theme.Contains("Coming soon"));
            foreach(var asset in new[]{"guide","windows","linux","macos"})check(RepoSource.Exists("Assets/"+asset+".png"));
            var tray=RepoSource.Read("Tray.cs");
            var primary=tray[tray.IndexOf("void Main(){",StringComparison.Ordinal)..tray.IndexOf("w.PreviewKeyDown",StringComparison.Ordinal)];
            check(primary.Split("Item(").Length-1==4&&primary.Contains("ToggleTranslation")&&primary.Contains("vm.Swap")&&primary.Contains("Modes,false,true")&&primary.Contains("quitting=true;Close()"));
        }
    }
}
