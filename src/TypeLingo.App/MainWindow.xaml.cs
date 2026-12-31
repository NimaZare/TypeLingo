using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
namespace TypeLingo;
public partial class MainWindow : Window
{
    static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TypeLingo","preferences.json");
    readonly Preferences vm=Preferences.Load(FileName);
    readonly Forms.NotifyIcon tray=new();
    readonly Drawing.Icon active=MakeIcon("blue"), idle=MakeIcon("gray"), typingIcon=MakeIcon("orange"),pauseIcon=MakeIcon("green"),errorIcon=MakeIcon("red");
    bool quitting, warned, keyT, keyL, keyOff, english;
    volatile bool sessionLocked;
    IntPtr hwnd;
    FontFamily? persianFont;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    readonly System.Collections.Generic.Dictionary<string,BitmapImage> imageCache=new(StringComparer.Ordinal);
    BitmapImage ImageAsset(string name){
        if(imageCache.TryGetValue(name,out var cached))return cached;
        var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
        image.UriSource=Asset(name);image.EndInit();image.Freeze();imageCache.Add(name,image);return image;
    }
    static Uri Asset(string name)=>new("pack://application:,,,/TypeLingo;component/Assets/"+name+".png");
    static Drawing.Icon MakeIcon(string name)
    {
        using var stream=Application.GetResourceStream(Asset(name)).Stream;
        using var bitmap=new Drawing.Bitmap(stream);
        var handle=bitmap.GetHicon();
        try { return (Drawing.Icon)Drawing.Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }
    public MainWindow()
    {
        InitializeComponent();
        persianFont=FontFamily;
        vm.BeginSession();
        onlineAccess=new(()=>!sessionLocked);
        online=new Translator(new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{
            AllowAutoRedirect=false,UseCookies=false
        }){MaxResponseContentBufferSize=512*1024},localEngine,onlineAccess);
        monitor=new FieldMonitor(ReceivePhase,online);
        DataContext=vm; english=vm.English;RefreshAppearance();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged+=SystemThemeChanged;
        Microsoft.Win32.SystemEvents.SessionSwitch+=SessionChanged;
        FitCompact();
        tray.MouseUp+=(_,e)=>{if(e.Button==Forms.MouseButtons.Right)ShowTray();else if(e.Button==Forms.MouseButtons.Left)ToggleTrayWindow();};
        SourceInitialized+=(_,_)=>{
            hwnd=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(Receive);
            SyncMonitor();BindKeys();
            tray.Visible=true;
        };
        vm.PropertyChanged+=(_,_)=>{
            english=vm.English;RefreshAppearance();SyncMonitor();RenderHome();
            try {vm.Save(FileName);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {
                if(!warned){warned=true;MessageBox.Show(this,L("ذخیرهٔ تنظیمات ممکن نیست.","Could not save settings."),"TypeLingo");}
            }
        };
        StateChanged+=(_,_)=>{if(WindowState==WindowState.Maximized){WindowState=WindowState.Normal;FitCompact();}else if(WindowState==WindowState.Minimized)HideToTray();};
        Closing+=(_,e)=>{if(!quitting){e.Cancel=true;HideToTray();}};
        Closed+=(_,_)=>{Microsoft.Win32.SystemEvents.UserPreferenceChanged-=SystemThemeChanged;Microsoft.Win32.SystemEvents.SessionSwitch-=SessionChanged;CloseSection(false);SyncForegroundHook(false);onlineAccess.Update(false);monitor.Dispose();localEngine.Dispose();ReleaseKeys(); tray.Dispose();typingIcon.Dispose();pauseIcon.Dispose();errorIcon.Dispose();flyout?.Close();active.Dispose();idle.Dispose();Application.Current.Shutdown();};
        RenderHome();
    }
    void SessionChanged(object sender,Microsoft.Win32.SessionSwitchEventArgs e){
        bool locked=e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock;
        if(!locked&&e.Reason!=Microsoft.Win32.SessionSwitchReason.SessionUnlock)return;
        if(locked){sessionLocked=true;onlineAccess.Update(false);monitor.Suspend();}
        if(Dispatcher.HasShutdownStarted)return;
        Dispatcher.BeginInvoke(new Action(()=>{
            if(quitting)return;
            sessionLocked=locked;
            if(locked&&ActiveSection is "translate" or "online-consent")CloseSection();
            SyncMonitor();
        }));
    }
    void FitCompact(){
        var size=CompactWindow.Fit(SystemParameters.WorkArea.Width,SystemParameters.WorkArea.Height);
        MaxWidth=size.Width;MaxHeight=size.Height;Width=size.Width;Height=size.Height;
    }
    internal void RequestExit(){quitting=true;Close();}
    void Open(){CloseSection();FitCompact();Show();WindowState=WindowState.Normal;Activate();}
    void HideToTray(){flyout?.Close();CloseSection();Hide();}
    void ToggleTrayWindow(){flyout?.Close();if(IsVisible&&WindowState!=WindowState.Minimized)HideToTray();else Open();}
    bool light;
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<System.Windows.Freezable,string> themeColors=new();
    Color Mapped(string hex)=>(Color)ColorConverter.ConvertFromString("#"+Palette.Color(hex,light));
    GradientStop Stop(string hex,double at){
        var stop=new GradientStop(Mapped(hex),at);themeColors.Add(stop,hex);return stop;
    }
    void RefreshThemeColors(){
        foreach(var pair in themeColors){
            if(pair.Key.IsFrozen)continue;
            if(pair.Key is SolidColorBrush brush)brush.Color=Mapped(pair.Value);
            else if(pair.Key is GradientStop stop)stop.Color=Mapped(pair.Value);
        }
    }
    bool SystemLight(){
        try{using var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value&&value!=0;}
        catch(Exception){return false;}
    }
    Brush Ink(string hex){var brush=new SolidColorBrush(Mapped(hex));themeColors.Add(brush,hex);return brush;}
    Brush TextInk=>Ink("F6FAFF");
    void RefreshAppearance(){
        bool next=Palette.IsLight(vm.Theme,SystemLight());
        if(light!=next){light=next;RefreshThemeColors();flyout?.Close();}
        Background=Ink("0D183D");Foreground=TextInk;
        FontFamily=english?new FontFamily("Segoe UI"):persianFont??new FontFamily("Segoe UI");
        SectionHost.Background=Fade("253E69","101933",90);
        SectionHost.BorderBrush=Ink("94DDFF");
    }
    void SystemThemeChanged(object? sender,Microsoft.Win32.UserPreferenceChangedEventArgs e){
        if(vm.Theme!=AppearanceMode.System||Dispatcher.HasShutdownStarted)return;
        Dispatcher.BeginInvoke(new Action(()=>{if(!quitting&&vm.Theme==AppearanceMode.System){RefreshAppearance();RenderHome();}}));
    }
    LinearGradientBrush Fade(string a,string b,double angle=45)=>new(new GradientStopCollection{Stop(a,0),Stop(b,1)},angle);
    T Put<T>(T v,double x,double y,double w,double h) where T:FrameworkElement {
        v.Width=w;v.Height=h;Canvas.SetLeft(v,x);Canvas.SetTop(v,y);Page.Children.Add(v);return v;
    }
    Border Box(int x,int y,int w,int h,int r=19,string a="263B68",string b="1D2855",string stroke="647BA3")=>
        Put(new Border{Background=Fade(a,b),CornerRadius=new CornerRadius(r),BorderBrush=Ink(stroke),BorderThickness=new Thickness(1)},x,y,w,h);
    void Pic(string name,int x,int y,int w,int h,int r=0){
        var image=Put(new Image{Source=ImageAsset(name),Stretch=Stretch.Fill,IsHitTestVisible=false},x,y,w,h);
        if(r>0) image.Clip=new RectangleGeometry(new Rect(0,0,w,h),r,r);
    }
    TextBlock Label(string text,int x,int y,int w,int h,double font=18,bool bold=false,string color="F6FAFF",bool center=false,bool latin=false){
        var t=new TextBlock{Text=text,FontSize=font,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,Foreground=Ink(color),FlowDirection=latin||english?FlowDirection.LeftToRight:FlowDirection.RightToLeft,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        Put(new Border{Child=t,IsHitTestVisible=false},x,y,w,h);return t;
    }
    Button Hit(string name,int x,int y,int w,int h,Action action){
        var button=Put(new Button{ToolTip=name},x,y,w,h);
        System.Windows.Automation.AutomationProperties.SetName(button,name);
        button.Click+=(_,_)=>action();
        return button;
    }
    string L(string fa,string en)=>english?en:fa;
    void RenderHome(){
        Page.Children.Clear();
        Page.Background=Fade("0C2044","0F1038");
        var title=Box(0,0,1116,57,18,"253F65","0D1B47","243F72");
        title.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==1&&e.LeftButton==MouseButtonState.Pressed) DragMove();};
        Pic("brand",26,7,48,42,10);
        Label("TypeLingo",80,5,105,48,20,true,center:true,latin:true);
        foreach(var item in new (int x,string icon,Action click)[]{(976,"─",()=>WindowState=WindowState.Minimized),(1042,"×",Close)}){
            Label(item.icon,item.x,2,60,50,25,false,center:true,latin:true);
            Hit(item.icon switch{"─"=>L("کوچک‌کردن","Minimize"),_=>L("بستن پنجره","Close window")},item.x,2,60,50,item.click);
        }
        Box(0,56,256,780,1,"152442","1D2C64","28365C").Background=new LinearGradientBrush(new GradientStopCollection{new(((SolidColorBrush)Ink("152442")).Color,0),new(((SolidColorBrush)Ink("1C2958")).Color,.51),new(((SolidColorBrush)Ink("353B85")).Color,.73),new(((SolidColorBrush)Ink("152952")).Color,1)},78);
        Pic("banner",256,57,860,220);
        Box(954,85,141,42,21,"202F5E","182553");
        Label("◎",960,86,37,39,24,center:true,latin:true);
        Box(english?1045:999,88,46,36,14,"465F99","353E79");
        Label("FA",999,87,46,39,16,center:true,latin:true);
        Label("EN",1045,87,46,39,16,center:true,latin:true);
        Hit("فارسی",999,85,46,41,()=>vm.SetEnglish(false));
        Hit("English",1045,85,46,41,()=>vm.SetEnglish(true));
        var nav=new (string icon,string title,Action click)[]{
            ("home",L("خانه","Home"),()=>CloseSection()),("packs",L("بسته‌های زبان","Language packs"),PackInfo),
            ("settings",L("تنظیمات","Settings"),GeneralSettings),("keys",L("میانبرها","Shortcuts"),ConfigureShortcuts),
            ("update",L("به‌روزرسانی","Updates"),Updates),
            ("guide",L("راهنما","Guide"),Guide),
            ("about",L("درباره","About"),About)};
        for(int i=0;i<nav.Length;i++){
            var n=nav[i]; int y=i==0?91:94+i*55;
            bool selected=ActiveSection==n.icon;
            if(selected)Box(14,y,233,52,14,"185489","202F72","53C6FC");
            Pic(n.icon,196,y+10,34,32,8);
            Label(n.title,18,y,160,52,18,selected);
            Hit(n.title,14,y,233,52,n.click);
        }
        Box(40,491,184,1,0);
        Box(27,690,209,47,14,"243F8D","502BB0","8384FF");
        Pic("heart",62,698,36,31,9);
        Label(L("حمایت مالی","Donate"),101,690,103,47,17,true);
        Hit("Donate",27,690,209,47,()=>Info(L("هنوز لینکی برای حمایت ثبت نشده است.","No donation link configured.")));
        Box(27,750,209,52,14,"1F386A","19274F");Pic("git",59,759,34,34,16);
        Label("GitHub     ↗",101,750,119,52,18,true,center:true,latin:true);
        Hit("GitHub",27,750,209,52,OpenRepository);
        bool on=vm.Enabled;
        string source=vm.Reverse?L("انگلیسی","English"):L("فارسی","Persian");
        string target=vm.Reverse?L("فارسی","Persian"):L("انگلیسی","English");
        var hero=Box(333,278,691,141,71,"267CA7","162C58","76B6DB");
        hero.Background=new LinearGradientBrush(new GradientStopCollection{new(((SolidColorBrush)Ink("286EA0")).Color,0),new(((SolidColorBrush)Ink("193B66")).Color,.35),new(((SolidColorBrush)Ink("13254B")).Color,1)},80);
        if(on) Pic("power",863,281,155,135,68);
            else {Box(885,293,112,112,56,"3C537A","162341","B4D9FF");PowerIcon(916,324,50,"E3F4FF");}
        string mode=vm.Selected switch{Mode.Auto=>L("خودکار","Automatic"),Mode.Online=>L("آنلاین","Online"),_=>L("آفلاین","Offline")};
        Box(821,316,37,37,19,on?"64F674":"AAB8D5",on?"3DDD60":"7182A6");
        Label(on?"✓":"–",821,315,37,39,23,true,"102444",true,true);
        Label(on?L($"حالت {mode} فعال است",$"{mode} mode enabled"):L("ترجمه غیرفعال است","Translation disabled"),380,311,427,48,27,true);
        Label(L($"{source} به {target}  •  ترجمه پس از مکث تایپ",$"{source} to {target} • Translate after typing pauses"),375,359,473,36,17);
        Hit(vm.Selected==Mode.Offline?L("روشن یا خاموش • ترجمه روی دستگاه","Toggle • local translation"):
            L("روشن یا خاموش • ارسال متن کادر سازگار به "+OnlineDestinations(),"Toggle • eligible field text goes to "+OnlineDestinations()),877,283,128,130,ToggleTranslation);
        void Card(int x,int w,string icon,string heading){
            Box(x,448,w,113);Pic(icon,x+w-52,458,33,33,10);
            Label(heading,x+6,455,w-72,42,18,true);
            Box(x+14,503,w-28,45,18,"354D79","293867");
        }
        Card(286,248,"time",L("زمان مکث تایپ","Typing delay"));
        Card(546,263,"mode",L("حالت ترجمه","Translation mode"));
        Card(822,269,"swap",L("جهت ترجمه","Direction"));
        Label(UiPreferences.DelayText(vm.Delay,english),300,503,220,45,19,true);
        DelayAnchor=Hit(L("زمان مکث","Typing delay"),298,500,224,50,()=>Options(DelayAnchor,Enumerable.Range(2,29).Select(i=>(UiPreferences.DelayText(i*100,english),vm.Delay==i*100,(Action)(()=>vm.Pause(i*100)))).Append((L("زمان دلخواه…","Custom delay…"),vm.Delay%100!=0,(Action)GeneralSettings))));
        Label(mode,560,503,235,45,18,true,center:true);
        ModeAnchor=Hit(mode,559,501,237,48,()=>Options(ModeAnchor,new[]{(L("⚡ خودکار","⚡ Automatic"),vm.Selected==Mode.Auto,(Action)(()=>ChooseMode(Mode.Auto))),(L("🌐 آنلاین","🌐 Online"),vm.Selected==Mode.Online,(Action)(()=>ChooseMode(Mode.Online))),(L("💻 آفلاین","💻 Offline"),vm.Selected==Mode.Offline,(Action)(()=>ChooseMode(Mode.Offline)))}));
        Pic(vm.Reverse?"gb":"ir",1040,513,30,24,7);
        Pic(vm.Reverse?"ir":"gb",843,513,30,24,7);
        Label(source,975,502,65,46,16,true,center:true);
        Label("←",941,502,34,46,21,center:true,latin:true);
        Label(target,873,502,68,46,16,true,center:true);
        Hit(L($"زبان مبدأ: {source} • زبان مقصد: {target}",$"Source: {source} • Target: {target}"),832,500,249,50,vm.Swap);
        Hit(L("جابه‌جایی","Swap"),1030,452,55,46,vm.Swap);
        Box(286,584,805,88);
        Box(688,603,1,53,0);
        TextBlock Status(int x,string icon,string title,string detail){
            Pic(icon,x+290,603,50,50,25);
            Label(title,x+36,593,240,36,17);return Label(detail,x+36,626,240,34,14,true,"B4D7FF");
        }
        engineLabel=Status(286,"cpu",L("موتور ترجمه","Translation engine"),EngineName());
        Status(688,"box",L("بسته زبان آفلاین","Offline pack"),online.HasPack(vm.Reverse)?L("نصب شده است","Installed"):L("نصب نشده است","Not installed"));
        Hit(L("باز کردن مترجم","Open translator"),286,589,402,77,TranslateDialog);
        Hit(L("بسته‌های زبان","Language packs"),689,589,402,77,PackInfo);
        Box(286,694,805,118);Pic("shortcuts",1032,705,38,29,8);
        Label(L("میانبرهای سریع","Quick shortcuts"),527,697,323,44,20,true);
        Box(672,746,1,51,0);
        void Shortcut(int x,string name,bool ok,KeyGesture gesture,bool enable){
            var keys=gesture.Parts;
            if(ok&&keys.Length==3)for(int i=0;i<3;i++){
                int left=x+i*63;
                Box(left,757,44,31,7,"334673","192542",enable?"339ADD":"7A83A4");
                Label(keys[i],left,757,44,31,15,true,center:true,latin:true);
                if(i<2) Label("+",left+44,757,19,31,15,center:true,latin:true);
            }
            else if(ok)Label(gesture.Display,x,753,166,40,14,center:true,latin:true);
            else Label(vm.Hotkeys&&!gesture.IsNone?L("در دسترس نیست","Unavailable"):L("غیرفعال","Disabled"),x,753,166,40,15,center:true);
            PowerIcon(x+179,761,22,enable?"61EB77":"FF5566");
            Label(name,x+206,748,148,48,15,true,center:true);
            Hit(name,x,745,354,53,ConfigureShortcuts);
        }
        var profile=vm.Shortcuts;
        Shortcut(710,profile.ToggleEnable?L("روشن و خاموش","Toggle"):L("فعال‌سازی ترجمه","Enable"),keyT,profile.Enable,true);
        if(profile.Disable.IsNone)Shortcut(317,L("تغییر زبان","Swap languages"),keyL,profile.Swap,false);
        else Shortcut(317,L("غیرفعال‌سازی ترجمه","Disable"),keyOff,profile.Disable,false);
        // The content panel covers the home cards; keep underlying controls out of keyboard focus.
        if(section!=null)foreach(UIElement element in Page.Children)
            if(element is Button b&&Canvas.GetLeft(b)>=256&&Canvas.GetTop(b)>=57)b.IsEnabled=false;
        UpdatePhase();
    }
    bool keyRestore,keySelection;
    void InlineKeys(){
        bool enable=vm.Hotkeys&&vm.Enabled;
        if(!enable){
            if(keyRestore)UnregisterHotKey(hwnd,5);
            keyRestore=false;
            return;
        }
        if(!keyRestore)keyRestore=RegisterGesture(5,vm.Shortcuts.Undo);
    }
    void ReleaseKeys(){
        if(keyRestore)UnregisterHotKey(hwnd,5);
        keyRestore=false;
        if(keySelection)UnregisterHotKey(hwnd,6);keySelection=false;
        if(keyT) UnregisterHotKey(hwnd,1);
        if(keyL) UnregisterHotKey(hwnd,2);
        if(keyOff) UnregisterHotKey(hwnd,3);
        keyT=keyL=keyOff=false;
    }
    bool RegisterGesture(int id,KeyGesture gesture)=>!gesture.IsNone&&gesture.Valid&&RegisterHotKey(hwnd,id,gesture.Modifiers|0x4000u,gesture.Key);
    void BindKeys(){
        ReleaseKeys();InlineKeys();
        if(vm.Hotkeys){
            var p=vm.Shortcuts;
            keyT=RegisterGesture(1,p.Enable);
            keyL=RegisterGesture(2,p.Swap);
            keyOff=RegisterGesture(3,p.Disable);
            keySelection=RegisterGesture(6,p.Selection);
        }
        RenderHome();
    }
    IntPtr Receive(IntPtr window,int msg,IntPtr id,IntPtr data,ref bool handled){
        if(msg==0x112&&((id.ToInt64()&0xFFF0)==0xF030||(id.ToInt64()&0xFFF0)==0xF000)){handled=true;return IntPtr.Zero;}
        if(msg==0x312){
            if(id==1 && keyT && (vm.Shortcuts.ToggleEnable||!vm.Enabled)) ToggleTranslation();
            if(id==2 && keyL) vm.Swap();
            if(id==3 && keyOff && vm.Enabled) ToggleTranslation();
            if(id==5&&keyRestore)monitor.UndoField();
            if(id==6&&keySelection&&!sessionLocked)QuickTranslate();
            handled=true;
        }
        return IntPtr.Zero;
    }
}
