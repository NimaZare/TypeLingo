using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;

namespace TypeLingo;
public partial class MainWindow
{
    static readonly Offline localEngine=new();
    readonly OnlineAccess onlineAccess;
    readonly Translator online;

    void QuickTranslate(){
        monitor.RequestSelection(result=>{
            if(Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(new Action(()=>{
                if(quitting||sessionLocked||!monitor.SelectionStillCurrent(result))return;
                Open();
                if(result.Status==FieldMonitor.SelectionStatus.Ready&&result.Text!=null)TranslateDialog(result.Text,true);
                else Info(result.Status switch{
                    FieldMonitor.SelectionStatus.Protected=>L("کادر یا متن محافظت‌شده است؛ هیچ متنی ارسال نشد.","The field or text is protected; no text was sent."),
                    FieldMonitor.SelectionStatus.TooLong=>L("متن انتخاب‌شده را کوتاه‌تر کنید.","Shorten the selected text."),
                    FieldMonitor.SelectionStatus.Empty=>L("ابتدا متن موردنظر را انتخاب کنید.","Select the text first."),
                    _=>L("خواندن انتخاب از این کادر ممکن نیست. مترجم دستی در کارت موتور ترجمه در دسترس است.","This field does not expose a readable selection. Open the manual translator from the engine card.")
                });
            }));
        });
    }
    void TranslateDialog()=>TranslateDialog(null,false);
    void TranslateDialog(string? selectedText,bool immediate){
        var mode=vm.Selected;var preference=vm.Provider;
        bool offline=mode==Mode.Offline;
        if(!offline&&!vm.OnlineApproved){RequestOnlineAccess(()=>TranslateDialog(selectedText,immediate),()=>{vm.Choose(Mode.Offline);TranslateDialog(selectedText,immediate);});return;}
        if(offline&&!online.HasPack(vm.Reverse)){PackInfo();return;}
        Dialog(offline?L("ترجمهٔ آفلاین","Offline translation"):L("ترجمهٔ آنلاین","Online translation"),(panel,dialog)=>{
            bool reverse=vm.Reverse;
            Route route=UiPreferences.RouteFor(vm.Provider,vm.Selected);
            CancellationTokenSource? pending=null;
            bool closed=false;
            var direction=Choice("");
            panel.Children.Add(direction);
            var provider=Choice("");
            panel.Children.Add(provider);
            var disclosure=Paragraph("");disclosure.FontSize=14;
            panel.Children.Add(disclosure);
            TextBox Editor(bool readOnly)=>new(){
                IsReadOnly=readOnly,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Height=88,
                Padding=new Thickness(10),Margin=new Thickness(3),FontSize=17,
                Background=Ink("101D3A"),Foreground=TextInk,CaretBrush=TextInk,
                BorderBrush=Ink("628FC3"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                MaxLength=readOnly?0:Translator.MaxLength,IsUndoEnabled=!readOnly
            };
            var input=Editor(false);var output=Editor(true);
            System.Windows.Automation.AutomationProperties.SetName(input,L("متن مبدأ","Source"));
            System.Windows.Automation.AutomationProperties.SetName(output,L("ترجمه","Translation"));
            panel.Children.Add(input);
            var auto=new CheckBox{Content=L("ترجمهٔ خودکار پس از مکث، فقط در همین پنجره","Translate after a pause in this window only"),
                Foreground=TextInk,Margin=new Thickness(8,6,8,6),FontSize=15,
                FlowDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft};
            panel.Children.Add(auto);
            var translate=Choice(L("ترجمه","Translate"),true);panel.Children.Add(translate);
            panel.Children.Add(output);
            var status=Paragraph("");status.FontSize=14;panel.Children.Add(status);
            var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            var copy=Choice(L("کپی ترجمه","Copy translation"));
            var proton=Choice(L("Proton (وب رایگان) ↗","Proton (free web) ↗"));
            proton.ToolTip=L("API رسمی پروتون نیازمند اشتراک و کلید است؛ متن خودکار ارسال نمی‌شود.","Proton API requires a paid plan and key; no text is sent automatically.");
            actions.Children.Add(copy);
            if(!offline)actions.Children.Add(proton);else actions.Columns=1;
            panel.Children.Add(actions);
            provider.IsEnabled=!offline;
            void Reset(){
                pending?.Cancel();pending=null;
                output.Clear();copy.IsEnabled=false;copy.Opacity=.6;
                translate.IsEnabled=!string.IsNullOrWhiteSpace(input.Text)&&(!offline||online.HasPack(reverse));
                status.Text=UiPreferences.Digits($"{input.Text.Length} / {Translator.MaxLength}",english);
            }
            void Refresh(){
                auto.IsChecked=false;Reset();
                direction.Content=reverse?L("انگلیسی   →   فارسی    ⇄","English   →   Persian    ⇄"):L("فارسی   →   انگلیسی    ⇄","Persian   →   English    ⇄");
                direction.FlowDirection=FlowDirection.LeftToRight;
                input.FlowDirection=reverse?FlowDirection.LeftToRight:FlowDirection.RightToLeft;
                output.FlowDirection=reverse?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
                if(offline){
                    provider.Content="Argos Translate  •  CPU";
                    disclosure.Text=online.HasPack(reverse)?L("ترجمه روی دستگاه شما انجام می‌شود.","Translation runs on this computer."):
                        L("بستهٔ این جهت را در بخش بسته‌های زبان نصب کنید.","Install this direction from Language packs.");
                    return;
                }
                string name=route switch{Route.Auto=>"Google Translate → MyMemory",Route.Google=>"Google Translate",_=>"MyMemory"};
                provider.Content=name;
                disclosure.Text=L("متن این کادر برای ترجمه به "+name+" ارسال می‌شود. اطلاعات حساس وارد نکنید.",
                    "Text goes to "+name+". Avoid sensitive information.");
                if(route==Route.Auto)disclosure.Text=L("متن به گوگل و در صورت خطا به MyMemory ارسال می‌شود. اطلاعات حساس وارد نکنید.",
                    "Text goes to Google, then MyMemory if Google fails. Avoid sensitive information.");
            }
            async Task Run(bool delay){
                if(closed||sessionLocked)return;
                Reset();
                if(!translate.IsEnabled)return;
                var source=input.Text;
                if(ContentGuard.IsProtected(source)){
                    status.Text=L("متن محافظت‌شده است؛ هیچ درخواستی ارسال نشد.","Protected text; no translation request was made.");return;
                }
                using var current=new CancellationTokenSource();
                pending=current;
                try{
                    if(delay)await Task.Delay(vm.Delay,current.Token);
                    current.Token.ThrowIfCancellationRequested();
                    status.Text=L("در حال ترجمه…","Translating…");
                    if(closed||input.Text!=source)return;
                    var result=await online.Translate(source,reverse,mode,route,current.Token);
                    if(current.IsCancellationRequested||closed||input.Text!=source)return;
                    output.Text=result.Text;status.Text=result.Provider;
                    copy.IsEnabled=true;copy.Opacity=1;
                }
                catch(Exception ex) when(ex is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException or ArgumentException or InvalidOperationException){
                    if(!current.IsCancellationRequested)status.Text=offline?L("اجرای موتور آفلاین ممکن نشد. بسته را بررسی کنید.","Check the installed offline pack."):ex is ArgumentException?
                        L("متن را کوتاه کنید. حد MyMemory برابر ۵۰۰ بایت است.","Shorten the text. MyMemory allows 500 bytes."):
                        L("ترجمه انجام نشد. اتصال یا موتور دیگری را بررسی کنید.","Translation failed. Check connectivity or try another provider.");
                }
                finally{if(pending==current)pending=null;}
            }
            direction.Click+=(_,_)=>{reverse=!reverse;Refresh();};
            provider.Click+=(_,_)=>Options(provider,new[]{
                ("Google Translate",route==Route.Google,(Action)(()=>{route=Route.Google;Refresh();})),
                ("MyMemory",route==Route.MyMemory,(Action)(()=>{route=Route.MyMemory;Refresh();})),
                ("Google → MyMemory",route==Route.Auto,(Action)(()=>{route=Route.Auto;Refresh();}))});
            translate.Click+=async (_,_)=>await Run(false);
            input.TextChanged+=async (_,_)=>{if(auto.IsChecked==true)await Run(true);else Reset();};
            auto.Checked+=async (_,_)=>await Run(true);
            auto.Unchecked+=(_,_)=>Reset();
            copy.Click+=(_,_)=>{
                try{Clipboard.SetText(output.Text);status.Text=L("کپی شد","Copied");}
                catch(System.Runtime.InteropServices.ExternalException){status.Text=L("کپی ممکن نیست","Clipboard unavailable");}
            };
            proton.Click+=(_,_)=>{
                try{Process.Start(new ProcessStartInfo("https://translate.proton.me/"){UseShellExecute=true});}
                catch(System.ComponentModel.Win32Exception){status.Text="https://translate.proton.me/";}
            };
            System.ComponentModel.PropertyChangedEventHandler changed=(_,_)=>{
                if(vm.Selected!=mode||vm.Provider!=preference||(!offline&&!vm.OnlineApproved))dialog.Close();
            };
            vm.PropertyChanged+=changed;
            dialog.Closed+=(_,_)=>{
                closed=true;selectedText=null;pending?.Cancel();pending=null;vm.PropertyChanged-=changed;
                auto.IsChecked=false;input.IsUndoEnabled=false;input.Clear();output.Clear();
            };
            dialog.Loaded+=async (_,_)=>{
                input.Focus();
                if(selectedText!=null){input.Text=selectedText;selectedText=null;if(immediate)await Run(false);}
            };
            Refresh();
        },"translate");
    }
}
