using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace TypeLingo;
public partial class MainWindow
{
    TextBlock Section(string title){
        var t=Paragraph(title);t.FontWeight=FontWeights.Bold;t.FontSize=17;
        t.Margin=new Thickness(4,14,4,4);return t;
    }
    TextBox Input(string value,bool ltr=true)=>new(){
        Text=value,FontSize=16,Padding=new Thickness(9),Margin=new Thickness(3),
        Background=Ink("101D3A"),BorderBrush=Ink("628FC3"),Foreground=TextInk,CaretBrush=TextInk,
        TextAlignment=TextAlignment.Center,FlowDirection=ltr?FlowDirection.LeftToRight:english?FlowDirection.LeftToRight:FlowDirection.RightToLeft
    };
    void SelectStyle(Button b,bool selected){
        b.Background=selected?Fade("245B94","413D92"):Ink("253961");
        b.BorderBrush=Ink(selected?"66CCFF":"435D8B");b.Foreground=selected?Ink("BDF6FF"):TextInk;
    }
    void Choices(StackPanel parent,int columns,IEnumerable<(string title,Func<bool> selected,Action run)> options){
        var row=new UniformGrid{Columns=columns};
        var list=new List<(Button button,Func<bool> selected)>();
        foreach(var item in options){
            var b=Choice(item.title,item.selected());b.FontSize=14;
            list.Add((b,item.selected));row.Children.Add(b);
            b.Click+=(_,_)=>{item.run();foreach(var (button,selected) in list)SelectStyle(button,selected());};
        }
        parent.Children.Add(row);
    }
    void Reopen(SectionSession dialog,Action next){
        if(!ReferenceEquals(dialog,section))return;
        var offset=dialog.Scroll.VerticalOffset;
        next();
        var replacement=section;
        Dispatcher.BeginInvoke(new Action(()=>{if(replacement!=null&&ReferenceEquals(replacement,section))replacement.Scroll.ScrollToVerticalOffset(offset);}),DispatcherPriority.Loaded);
    }
    string ModeLabel(Mode mode)=>mode switch{
        Mode.Auto=>L("⚡ خودکار","⚡ Automatic"),
        Mode.Online=>L("🌐 آنلاین","🌐 Online"),
        _=>L("💻 آفلاین","💻 Offline")
    };
    string ProviderLabel(ProviderPreference p)=>p switch{
        ProviderPreference.Default=>L("پیش‌فرض پیشنهادی","Recommended default"),
        ProviderPreference.Google=>"Google Translate",
        ProviderPreference.MyMemory=>"MyMemory",
        _=>"Google → MyMemory"
    };
    void GeneralSettings()=>Dialog(L("تنظیمات","Settings"),(panel,dialog)=>{
        panel.Children.Add(Section(L("زبان رابط کاربری","Interface language")));
        Choices(panel,2,new (string,Func<bool>,Action)[]{
            ("فارسی",()=>!vm.English,()=>{if(vm.English){vm.SetEnglish(false);Reopen(dialog,GeneralSettings);}}),
            ("English",()=>vm.English,()=>{if(!vm.English){vm.SetEnglish(true);Reopen(dialog,GeneralSettings);}})});
        panel.Children.Add(Section(L("ظاهر برنامه","Appearance")));
        Choices(panel,3,new[]{
            (L("🌙 تیره","🌙 Dark"),(Func<bool>)(()=>vm.Theme==AppearanceMode.Dark),(Action)(()=>SetTheme(AppearanceMode.Dark))),
            (L("☀ روشن","☀ Light"),(Func<bool>)(()=>vm.Theme==AppearanceMode.Light),(Action)(()=>SetTheme(AppearanceMode.Light))),
            (L("▣ مطابق ویندوز","▣ System"),(Func<bool>)(()=>vm.Theme==AppearanceMode.System),(Action)(()=>SetTheme(AppearanceMode.System)))});
        void SetTheme(AppearanceMode theme){if(vm.Theme!=theme){vm.SetTheme(theme);Reopen(dialog,GeneralSettings);}}

        panel.Children.Add(Section(L("زمان مکث تایپ","Typing delay")));
        var delay=Input(UiPreferences.Digits(vm.Delay.ToString(System.Globalization.CultureInfo.InvariantCulture),english));
        delay.MaxLength=4;System.Windows.Automation.AutomationProperties.SetName(delay,L("زمان مکث دلخواه به میلی‌ثانیه","Custom typing delay in milliseconds"));
        var delayStatus=Paragraph(UiPreferences.DelayText(vm.Delay,english));delayStatus.FontSize=14;
        panel.Children.Add(delayStatus);
        Choices(panel,2,new[]{(300,L("فوری","Instant")),(600,L("سریع","Fast")),(1000,L("عادی","Normal")),(1500,L("آرام","Relaxed"))}.Select(x=>(
            x.Item2+" • "+UiPreferences.DelayText(x.Item1,english),(Func<bool>)(()=>vm.Delay==x.Item1),
            (Action)(()=>{vm.Pause(x.Item1);delay.Text=UiPreferences.Digits(vm.Delay.ToString(System.Globalization.CultureInfo.InvariantCulture),english);delayStatus.Text=UiPreferences.DelayText(vm.Delay,english);}))));
        var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        var set=Choice(L("اعمال زمان دلخواه","Apply custom delay"));
        Grid.SetColumn(delay,0);Grid.SetColumn(set,1);row.Children.Add(delay);row.Children.Add(set);panel.Children.Add(row);
        var units=Paragraph(L("زمان دلخواه: ۲۰۰ تا ۳۰۰۰ میلی‌ثانیه","Custom: 200–3000 milliseconds"));units.FontSize=13;panel.Children.Add(units);
        void ApplyDelay(){if(UiPreferences.TryDelay(delay.Text,out var ms)){vm.Pause(ms);delayStatus.Text=UiPreferences.DelayText(ms,english);Reopen(dialog,GeneralSettings);}
            else delayStatus.Text=L("عدد صحیح بین ۲۰۰ تا ۳۰۰۰ وارد کنید.","Enter a whole number from 200 to 3000.");}
        set.Click+=(_,_)=>ApplyDelay();delay.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){ApplyDelay();e.Handled=true;}};

        panel.Children.Add(Section(L("حالت و موتور ترجمه","Translation mode and engine")));
        Choices(panel,3,new[]{Mode.Auto,Mode.Online,Mode.Offline}.Select(mode=>(ModeLabel(mode),(Func<bool>)(()=>vm.Selected==mode),(Action)(()=>ChooseMode(mode)))));
        Choices(panel,2,Enum.GetValues<ProviderPreference>().Select(p=>(ProviderLabel(p),(Func<bool>)(()=>vm.Provider==p),(Action)(()=>vm.SetProvider(p)))));
        var disclaimer=Paragraph(L("موتور آنلاین فقط در حالت آنلاین یا خودکار استفاده می‌شود. گوگل و MyMemory بدون کلید و با محدودیت سرویس هستند؛ Proton فعلاً از وب در دسترس است.","Online engines are used only in Online or Automatic. Google and MyMemory are keyless but service-limited; Proton is web-only for now."));
        disclaimer.FontSize=13;panel.Children.Add(disclaimer);

        // Startup is deliberately here only, never in the Shortcuts dialog.
        panel.Children.Add(Section(L("شروع ویندوز و وضعیت ترجمه","Windows startup and translation status")));
        var startup=Choice("");
        void RefreshStartup(){
            try{startup.Content=Startup.Enabled()?L("اجرا با ویندوز: روشن","Start with Windows: On"):L("اجرا با ویندوز: خاموش","Start with Windows: Off");}
            catch(Exception){startup.Content=L("اجرای خودکار در دسترس نیست","Startup unavailable");startup.IsEnabled=false;}
        }
        startup.Click+=(_,_)=>{try{Startup.Set(!Startup.Enabled());RefreshStartup();}
            catch(Exception){startup.Content=L("تغییر تنظیمات ممکن نشد","Could not change startup");}};
        RefreshStartup();panel.Children.Add(startup);
        var state=Choice("");
        void RefreshState()=>state.Content=vm.StartEnabled?L("ترجمه هنگام اجرا: روشن","Translation at launch: On"):L("ترجمه هنگام اجرا: خاموش","Translation at launch: Off");
        state.Click+=(_,_)=>{vm.SetStartEnabled(!vm.StartEnabled);RefreshState();};
        RefreshState();panel.Children.Add(state);
        var note=Paragraph(L("پس از تأیید یک‌باره استفاده آنلاین، روشن‌سازی ترجمه کادرهای سازگار برنامه‌های پشتیبانی‌شده را خودکار فعال می‌کند.","After one-time online authorization, turning translation on automatically enables compatible fields in supported applications."));note.FontSize=13;panel.Children.Add(note);
        panel.Children.Add(Section(L("عملکرد و مصرف باتری","Performance and battery")));
        var battery=Choice(vm.BatterySaver?L("صرفه‌جویی باتری: روشن","Battery saver: On"):L("صرفه‌جویی باتری: خاموش","Battery saver: Off"),vm.BatterySaver);
        battery.Click+=(_,_)=>{vm.SetBatterySaver(!vm.BatterySaver);battery.Content=vm.BatterySaver?L("صرفه‌جویی باتری: روشن","Battery saver: On"):L("صرفه‌جویی باتری: خاموش","Battery saver: Off");SelectStyle(battery,vm.BatterySaver);};
        panel.Children.Add(battery);
        var batteryNote=Paragraph(L("با روشن شدن این گزینه، بررسی‌های بیکاری کمتر انجام می‌شوند و موتور آفلاین با حداکثر دو رشته CPU اجرا می‌شود و زودتر از حافظه خارج می‌شود.",
            "Battery saver reduces idle checks, limits the offline engine to two CPU threads and releases its model sooner."));batteryNote.FontSize=13;panel.Children.Add(batteryNote);
        SecuritySettings(panel,dialog);
    },"settings");

    void ConfigureShortcuts()=>Dialog(L("میانبرها","Shortcuts"),(panel,dialog)=>{
        panel.Children.Add(Section(L("میانبرهای سراسری","Global shortcuts")));
        var enabled=Choice(vm.Hotkeys?L("میانبرها: روشن","Shortcuts: On"):L("میانبرها: خاموش","Shortcuts: Off"),vm.Hotkeys);
        enabled.Click+=(_,_)=>{vm.SetHotkeys(!vm.Hotkeys);BindKeys();Reopen(dialog,ConfigureShortcuts);};
        panel.Children.Add(enabled);
        panel.Children.Add(Section(L("چیدمان‌های آماده","Presets")));
        Choices(panel,1,new (string,Func<bool>,Action)[]{
            ("Ctrl + Win + T / Esc / S",()=>vm.CustomShortcuts==null&&vm.WindowsKeys&&vm.Hotkeys,()=>Preset(true,false)),
            ("Ctrl + Alt + T / L",()=>vm.CustomShortcuts==null&&!vm.WindowsKeys&&!vm.UseShift&&vm.Hotkeys,()=>Preset(false,false)),
            ("Ctrl + Shift + T / L",()=>vm.CustomShortcuts==null&&!vm.WindowsKeys&&vm.UseShift&&vm.Hotkeys,()=>Preset(false,true))});
        void Preset(bool win,bool shift){vm.Keys(true,shift,win);BindKeys();Reopen(dialog,ConfigureShortcuts);}
        panel.Children.Add(Section(L("شخصی‌سازی هر میانبر","Customize individual shortcuts")));
        var p=vm.Shortcuts;
        var working=new[]{p.Enable,p.Disable,p.Swap,p.Undo,p.Selection};
        var names=new[]{L("فعال‌سازی / روشن و خاموش","Enable / toggle"),L("غیرفعال‌سازی","Disable"),L("جابه‌جایی زبان","Swap languages"),L("بازگرداندن متن","Undo translation"),L("ترجمه متن انتخاب‌شده","Translate selected text")};
        var registered=new[]{keyT,keyOff,keyL,keyRestore,keySelection};
        uint[] modifiers=[3,6,10,7,11,14,2,8,1,5,9,12,13,15];
        uint[] keys=Enumerable.Range(0x41,26).Concat(Enumerable.Range(0x30,10)).Concat(Enumerable.Range(0x70,24)).Append(0x1B).Select(x=>(uint)x).ToArray();
        var status=Paragraph("");status.FontSize=14;
        for(int i=0;i<working.Length;i++){
            int index=i;
            var line=Paragraph(names[i]);line.FontWeight=FontWeights.Bold;line.FontSize=15;
            var current=working[i];
            string result=!vm.Hotkeys||current.IsNone?L("غیرفعال","Disabled"):i==3&&!vm.Enabled?L("فعال هنگام ترجمه","On during translation"):registered[i]?L("ثبت شده","Registered"):L("در دسترس نیست","Unavailable");
            line.Text+=" • "+result;panel.Children.Add(line);
            var buttons=new UniformGrid{Columns=3,FlowDirection=FlowDirection.LeftToRight};
            var mod=Choice("");mod.FontSize=12;var key=Choice("");var clear=Choice(L("بدون میانبر","None"));
            System.Windows.Automation.AutomationProperties.SetName(mod,names[i]+" • "+L("کلیدهای ترکیبی","Modifiers"));
            System.Windows.Automation.AutomationProperties.SetName(key,names[i]+" • "+L("کلید","Key"));
            buttons.Children.Add(mod);buttons.Children.Add(key);buttons.Children.Add(clear);panel.Children.Add(buttons);
            void Refresh(){
                var value=working[index];mod.Content=value.IsNone?"—":string.Join(" + ",value.Parts.Take(value.Parts.Length-1));
                key.Content=value.IsNone?"—":value.KeyName;status.Text="";
            }
            Refresh();
            mod.Click+=(_,_)=>Options(mod,modifiers.Select(m=>(string.Join(" + ",new KeyGesture(m,0x54).Parts.Take(new KeyGesture(m,0x54).Parts.Length-1)),working[index].Modifiers==m,(Action)(()=>{
                working[index]=new(m,working[index].IsNone?0x54u:working[index].Key);Refresh();}))));
            key.Click+=(_,_)=>Options(key,keys.Select(k=>(new KeyGesture(2,k).KeyName,working[index].Key==k,(Action)(()=>{
                working[index]=new(working[index].IsNone?3u:working[index].Modifiers,k);Refresh();}))));
            clear.Click+=(_,_)=>{working[index]=KeyGesture.None;Refresh();};
        }
        var toggle=Choice(p.ToggleEnable?L("رفتار فعال‌سازی: روشن / خاموش","Enable action: Toggle"):L("رفتار فعال‌سازی: فقط روشن","Enable action: Enable only"),p.ToggleEnable);
        bool toggleEnable=p.ToggleEnable;
        toggle.Click+=(_,_)=>{toggleEnable=!toggleEnable;toggle.Content=toggleEnable?L("رفتار فعال‌سازی: روشن / خاموش","Enable action: Toggle"):L("رفتار فعال‌سازی: فقط روشن","Enable action: Enable only");SelectStyle(toggle,toggleEnable);};
        panel.Children.Add(toggle);
        var save=Choice(L("ذخیره میانبرهای دلخواه","Save custom shortcuts"),true);panel.Children.Add(save);
        panel.Children.Add(status);
        save.Click+=(_,_)=>{
            var candidate=new ShortcutProfile(working[0],working[1],working[2],working[3],toggleEnable,working[4]);
            if(!vm.SetShortcuts(candidate)){status.Text=L("میانبرها معتبر و غیرتکراری باشند.","Shortcuts must be valid and unique.");return;}
            BindKeys();Reopen(dialog,ConfigureShortcuts);
        };
        var help=Paragraph(L("اگر یک میانبر در ویندوز رزرو شده باشد، وضعیت «در دسترس نیست» نشان داده می‌شود؛ ترکیب دیگری انتخاب کنید.","Windows may reserve a key combination. Unavailable shortcuts are shown explicitly; choose another combination."));help.FontSize=13;panel.Children.Add(help);
    },"keys");
}
