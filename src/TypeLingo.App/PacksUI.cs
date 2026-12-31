using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace TypeLingo;
public partial class MainWindow
{
    void PackInfo(){
        Dialog(L("بسته‌های زبان","Language packs"),(panel,dialog)=>{
            panel.Children.Add(Paragraph(L("بستهٔ هر جهت را یک بار نصب کنید. برای ترجمه بدون اینترنت حالت آفلاین را انتخاب کنید.",
                "Install each direction once. Select Offline to translate without sending text online.")));
            foreach(var pack in new[]{LanguagePack.Persian,LanguagePack.English}){
                var group=new StackPanel{Margin=new Thickness(4)};
                var frame=Frame(group);frame.Margin=new Thickness(0,4,0,4);
                panel.Children.Add(frame);
                var heading=Paragraph(pack==LanguagePack.Persian?L("فارسی به انگلیسی","Persian to English"):L("انگلیسی به فارسی","English to Persian"));
                heading.FontWeight=FontWeights.Bold;
                var flags=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight};
                var first=new Image{Source=ImageAsset(pack==LanguagePack.Persian?"ir":"gb"),Width=30,Height=22,Margin=new Thickness(4)};
                var second=new Image{Source=ImageAsset(pack==LanguagePack.Persian?"gb":"ir"),Width=30,Height=22,Margin=new Thickness(4)};
                flags.Children.Add(first);flags.Children.Add(new TextBlock{Text="→",Foreground=TextInk,VerticalAlignment=VerticalAlignment.Center});flags.Children.Add(second);
                group.Children.Add(flags);group.Children.Add(heading);
                var status=Paragraph("");status.FontSize=14;group.Children.Add(status);
                var progress=new ProgressBar{Minimum=0,Maximum=100,Height=5,Margin=new Thickness(6,0,6,6),Foreground=Ink("63D9FF"),Background=Ink("314778")};
                group.Children.Add(progress);
                var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
                var fetch=Choice("",true);var import=Choice(L("نصب از فایل","Import"));var remove=Choice(L("حذف","Remove"));
                buttons.Children.Add(fetch);buttons.Children.Add(import);buttons.Children.Add(remove);group.Children.Add(buttons);
                CancellationTokenSource? job=null;
                bool confirm=false;
                string size="Argos 1.5   •   "+UiPreferences.Digits((pack.Bytes/1048576d).ToString("F1",System.Globalization.CultureInfo.InvariantCulture),english)+" MiB";
                void Update(string? msg=null){
                    bool ok=localEngine.Installed(pack);long downloaded=localEngine.Downloaded(pack);confirm=false;
                    remove.Content=L("حذف","Remove");
                    fetch.Content=downloaded>0?L("ادامه دانلود","Resume"):ok?L("نصب مجدد","Reinstall"):L("دانلود","Download");
                    import.IsEnabled=fetch.IsEnabled=true;
                    remove.IsEnabled=ok||downloaded>0;remove.Opacity=remove.IsEnabled?1:.4;
                    progress.Value=downloaded>0?100d*downloaded/pack.Bytes:ok?100:0;
                    status.Text=msg??(size+"   •   "+(ok?L("نصب شده","Installed"):L("نصب نشده","Not installed"))+(downloaded>0?$"   •   {UiPreferences.Digits((downloaded*100/pack.Bytes).ToString(),english)}% "+L("ذخیره شده","saved"):""));
                }
                async Task Change(string? file,bool deleting){
                    if(job!=null){job.Cancel();return;}
                    using var source=new CancellationTokenSource();
                    job=source;
                    import.IsEnabled=remove.IsEnabled=false;
                    fetch.IsEnabled=!deleting;fetch.Content=deleting?L("حذف","Remove"):file==null?L("توقف دانلود","Pause"):L("لغو","Cancel");
                    status.Text=L("در حال آماده‌سازی…","Preparing…");progress.Value=0;
                    string? message=null;
                    var reporter=new Progress<int>(value=>{
                        if(job!=source)return;
                        progress.Value=value;
                        status.Text=size+"   •   "+(value>=90?L("در حال نصب…","Installing…"):UiPreferences.Digits(Math.Clamp((int)Math.Round(value*100d/88),0,100).ToString(),english)+"%");
                    });
                    try{
                        if(deleting)await Task.Run(()=>localEngine.Remove(pack));
                        else await Task.Run(()=>localEngine.Install(pack,file,reporter,source.Token));
                    }
                    catch(OperationCanceledException){message=file==null&&!deleting&&localEngine.Downloaded(pack)>0?L("دانلود متوقف شد؛ ادامه از بخش ذخیره‌شده","Download paused; resume from saved data"):L("لغو یا پایان مهلت","Cancelled or timed out");}
                    catch(InvalidDataException){message=L("فایل ناقص یا جهت زبان اشتباه است","Invalid file or language direction");}
                    catch(Exception){message=L("خطا در عملیات، اتصال و فضای دیسک را بررسی کنید","Check connection and disk space");}
                    finally{
                        job=null;Update(message);
                        if(!quitting){SyncMonitor();RenderHome();}
                    }
                }
                fetch.Click+=async (_,_)=>await Change(null,false);
                import.Click+=async (_,_)=>{
                    var picker=new OpenFileDialog{Filter=L("بسته زبان Argos (*.argosmodel)|*.argosmodel","Argos language pack (*.argosmodel)|*.argosmodel"),CheckFileExists=true};
                    if(picker.ShowDialog(this)==true)await Change(picker.FileName,false);
                };
                remove.Click+=async (_,_)=>{
                    if(!confirm){confirm=true;remove.Content=L("تأیید حذف","Confirm");return;}
                    await Change(null,true);
                };
                remove.LostKeyboardFocus+=(_,_)=>{confirm=false;remove.Content=L("حذف","Remove");};
                dialog.Closed+=(_,_)=>job?.Cancel();
                Update();
            }
            foreach(var label in new[]{L("🇩🇪 آلمانی به انگلیسی • به‌زودی","🇩🇪 German to English • Coming soon"),L("🇫🇷 فرانسوی به انگلیسی • به‌زودی","🇫🇷 French to English • Coming soon")}){
                var unavailable=Choice(label);unavailable.IsEnabled=false;unavailable.Opacity=.7;panel.Children.Add(unavailable);
            }
            panel.Children.Add(Paragraph(L("بستن پنجره دانلود را متوقف می‌کند؛ بخش دریافت‌شده برای ادامه ذخیره می‌شود.","Closing pauses downloads; received bytes are retained for resuming.")));
        },"packs");
    }
}
