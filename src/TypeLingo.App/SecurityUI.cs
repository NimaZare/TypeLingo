using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
namespace TypeLingo;
public partial class MainWindow
{
    // One-time informed activation, saved with the policy revision. No per-
    // browser grants; subsequent activation uses the main switch immediately.
    void RequestOnlineAccess(Action accepted,Action offline){
        if(sessionLocked)return;
        if(vm.OnlineApproved){accepted();return;}
        if(ActiveSection=="online-consent"&&IsVisible)return;
        Open();
        Dialog(L("اولین استفاده از ترجمه آنلاین","First use of online translation"),(panel,dialog)=>{
            panel.Children.Add(Section(L("انتخاب با شماست","Choose how to translate")));
            panel.Children.Add(Paragraph(L(
                "در حالت خودکار یا آنلاین، پس از مکث تایپ، متن کادر سازگار برای ترجمه به Google Translate و در مسیر ترکیبی، در صورت خطا به MyMemory ارسال می‌شود. موتور منتخب در تنظیمات است. این سرویس‌ها ممکن است متن را نگه دارند.",
                "In Automatic or Online, eligible edited field text is sent after a pause to Google Translate or MyMemory according to your selected engine; the combined route tries Google then MyMemory on failure. These services may retain text.")));
            panel.Children.Add(Paragraph(L("اطلاعات خصوصی وارد نکنید؛ تشخیص موارد حساس کامل نیست. حالت آفلاین متن را روی دستگاه نگه می‌دارد. با تأیید، انتخاب شما برای استفاده‌های بعدی ذخیره می‌شود و هر زمان از تنظیمات قابل لغو است.",
                "Do not enter confidential information; sensitive-field recognition is not foolproof. Offline keeps text on your device. Your choice is remembered and can be revoked in Settings at any time.")));
            var yes=Choice(L("می‌پذیرم • ادامه ترجمه آنلاین","Accept • continue with online translation"),true);
            yes.Click+=(_,_)=>{vm.SetOnlineApproval(true);dialog.Close();accepted();};
            panel.Children.Add(yes);
            var local=Choice(L("فقط ترجمه آفلاین","Use offline only"));
            local.Click+=(_,_)=>{dialog.Close();offline();};panel.Children.Add(local);
            var cancel=Choice(L("فعلاً نه","Not now"));cancel.Click+=(_,_)=>dialog.Close();panel.Children.Add(cancel);
        },"online-consent");
    }
    void ToggleTranslation(){
        if(sessionLocked)return;
        if(vm.Enabled||vm.CanEnable){vm.Toggle();return;}
        RequestOnlineAccess(()=>{if(!vm.Enabled)vm.Toggle();},()=>{vm.Choose(Mode.Offline);if(!vm.Enabled)vm.Toggle();});
    }
    void ChooseMode(Mode mode){
        if(vm.Enabled&&mode!=Mode.Offline&&!vm.OnlineApproved){
            RequestOnlineAccess(()=>vm.Choose(mode),()=>vm.Choose(Mode.Offline));return;
        }
        vm.Choose(mode);
    }
    void SecuritySettings(StackPanel panel,SectionSession dialog){
        var head=Section(L("ارسال متن و استثنای برنامه‌ها","Online access and app exclusions"));panel.Children.Add(head);
        var approvalNote=Paragraph(vm.OnlineApproved
            ?L("ارسال متن به موتورهای آنلاین تأیید شده است. می‌توانید هر زمان آن را لغو کنید.","Online text transmission is authorized. You can revoke access at any time.")
            :L("ارسال متن آنلاین هنوز تأیید نشده است. ترجمه آفلاین به تأیید نیاز ندارد.","Online text transmission is not authorized yet. Offline translation needs no approval."));
        approvalNote.FontSize=14;panel.Children.Add(approvalNote);
        var approval=Choice(vm.OnlineApproved?L("لغو اجازه ارسال آنلاین","Revoke online access"):L("فعال‌سازی دسترسی آنلاین","Authorize online access"),vm.OnlineApproved);
        approval.Click+=(_,_)=>{
            if(vm.OnlineApproved){vm.SetOnlineApproval(false);Reopen(dialog,GeneralSettings);}
            else RequestOnlineAccess(GeneralSettings,()=>{vm.Choose(Mode.Offline);GeneralSettings();});
        };
        panel.Children.Add(approval);
        panel.Children.Add(Section(L("برنامه‌های مستثنا","Excluded applications")));
        var explanation=Paragraph(L("ترجمه با کلید اصلی در کادرهای سازگار فعال است. فقط برنامه‌هایی که نمی‌خواهید ترجمه شوند اضافه کنید؛ این فهرست اختیاری است و برنامه‌های دیگر همچنان فعال خواهند بود. نام فایل اجرایی، بدون مسیر، ذخیره می‌شود.",
            "The main switch enables compatible fields. Optionally exclude only apps you do not want translated; other supported apps remain enabled. Only executable names, not file paths, are saved."));
        explanation.FontSize=14;panel.Children.Add(explanation);
        var quick=new UniformGrid{Columns=4};
        var edit=Input("");edit.MaxLength=84;
        System.Windows.Automation.AutomationProperties.SetName(edit,L("نام فایل اجرایی برنامه","Executable name"));
        var add=Choice(L("افزودن به استثناها","Add exclusion"),true);
        var browse=Choice(L("انتخاب فایل اجرایی…","Choose executable…"));
        var status=Paragraph("");status.FontSize=14;
        void Add(string name){
            if(vm.AddExcludedApp(name))Reopen(dialog,GeneralSettings);
            else status.Text=L("نام معتبر و غیرتکراری وارد کنید (حداکثر ۱۲۸ برنامه).","Enter a valid, unique executable name (maximum 128 apps).");
        }
        foreach(var name in new[]{"chrome","firefox","msedge","telegram"}){
            var b=Choice(name+".exe  +");b.IsEnabled=!vm.IsExcluded(name);
            b.Click+=(_,_)=>Add(name);quick.Children.Add(b);
        }
        panel.Children.Add(quick);
        var row=new UniformGrid{Columns=3,FlowDirection=FlowDirection.LeftToRight};
        row.Children.Add(edit);row.Children.Add(add);row.Children.Add(browse);panel.Children.Add(row);
        edit.ToolTip="example.exe";
        add.Click+=(_,_)=>Add(edit.Text);
        edit.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){Add(edit.Text);e.Handled=true;}};
        browse.Click+=(_,_)=>{
            var picker=new Microsoft.Win32.OpenFileDialog{Filter=L("برنامه ویندوز (*.exe)|*.exe","Windows applications (*.exe)|*.exe"),CheckFileExists=true,Multiselect=false};
            if(picker.ShowDialog(this)==true)Add(Path.GetFileName(picker.FileName));
        };
        panel.Children.Add(status);
        if(vm.ExcludedApps.Length==0)panel.Children.Add(Paragraph(L("هیچ برنامه‌ای مستثنا نشده است.","No applications excluded.")));
        foreach(string name in vm.ExcludedApps){
            var item=new Grid{FlowDirection=FlowDirection.LeftToRight,Margin=new Thickness(3,1,3,1)};
            item.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            item.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(150)});
            var label=Paragraph(name+".exe");label.FlowDirection=FlowDirection.LeftToRight;label.TextAlignment=TextAlignment.Left;
            var remove=Choice(L("حذف استثنا","Remove exclusion"));
            remove.Click+=(_,_)=>{if(vm.RemoveExcludedApp(name))Reopen(dialog,GeneralSettings);};
            item.Children.Add(label);Grid.SetColumn(remove,1);item.Children.Add(remove);panel.Children.Add(item);
        }
        var safeguards=Paragraph(L("محافظت از رمز، فیلدهای ناشناس، متن حساس و کد همیشه فعال است؛ برای جلوگیری از ارسال متن خصوصی، ترجمه را خاموش کنید یا حالت آفلاین را انتخاب کنید. راهنمای کامل در منوی راهنماست.",
            "Password, unknown-field, sensitive text and code protection is always enabled. Turn translation off or use Offline before handling private text. Full details are in Guide."));
        safeguards.FontSize=13;panel.Children.Add(safeguards);
    }
}
