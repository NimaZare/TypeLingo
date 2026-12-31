using System;
using System.Windows;
using System.Windows.Controls;
namespace TypeLingo;
public partial class MainWindow
{
    readonly FieldMonitor monitor;
    Phase phase;
    TextBlock? engineLabel;
    string? actualProvider;
    void SyncMonitor(){
        var route=UiPreferences.RouteFor(vm.Provider,vm.Selected);
        onlineAccess.Update(!sessionLocked&&vm.OnlineApproved&&vm.Selected!=Mode.Offline);
        localEngine.SetBatterySaver(vm.BatterySaver);
        if(monitor.Apply(vm.Enabled&&vm.CanEnable&&!sessionLocked,vm.Delay,vm.Reverse,vm.Selected,route,vm.ExcludedApps,vm.BatterySaver)){
            actualProvider=null;
            phase=latch.Update(!vm.Enabled||sessionLocked?Phase.Disabled:Phase.Waiting);
        }
        SyncForegroundHook(vm.Enabled&&vm.CanEnable&&!sessionLocked);
        InlineKeys();
        UpdatePhase();
    }
    void ReceivePhase(FieldMonitor.Config c,Phase next,string? provider){
        if(Dispatcher.HasShutdownStarted)return;
        Dispatcher.BeginInvoke(new Action(()=>{
            if(quitting||!ReferenceEquals(c,monitor.Current))return;
            actualProvider=provider;
            phase=latch.Update(next);
            UpdatePhase();
        }));
    }
    readonly ErrorLatch latch=new();
    string PhaseText()=>phase switch{
        Phase.Translating=>L("در حال ترجمه","Translating"),
        Phase.Replaced=>L("ترجمه جایگزین شد","Translated"),
        Phase.Failed=>L("خطای اتصال ترجمه","Provider failed"),
        Phase.InvalidReply=>L("پاسخ نامعتبر","Invalid response"),
        Phase.WriteFailed=>L("خطای درج متن","Field write failed"),
        Phase.PackMissing=>L("بسته نصب نشده","Pack missing"),
        Phase.TooLong=>L("متن بیش از حد بلند","Text too long"),
        Phase.Restored=>L("متن اصلی بازگشت","Original restored"),
        Phase.Disabled=>L("خاموش","Off"),
        Phase.Waiting=>L("در انتظار کادر","Waiting for field"),
        Phase.Excluded=>L("کادر محافظت‌شده","Excluded field"),
        Phase.Ready=>L("آمادهٔ تایپ","Field ready"),
        Phase.Editing=>L("در حال تایپ","Typing"),
        Phase.Paused=>L("مکث تشخیص داده شد","Pause detected"),
        _=>L("دسترسی ممکن نیست","Unavailable")};
    string EngineName()=>actualProvider?.Contains(" + ")==true?L("چند موتور","Multiple engines"):actualProvider??(vm.Selected==Mode.Offline?"Argos Translate":UiPreferences.RouteFor(vm.Provider,vm.Selected) switch{
        Route.Google=>"Google Translate",Route.MyMemory=>"MyMemory",_=>"Google / MyMemory"});
    void UpdatePhase(){
        tray.Text="TypeLingo • "+PhaseText()+" • "+(vm.Reverse?"EN → FA":"FA → EN");
        if(engineLabel!=null)engineLabel.Text=EngineName();
        tray.Icon=TrayStatus.Color(phase,vm.Enabled,vm.Selected,actualProvider) switch{
            TrayColor.Gray=>idle,TrayColor.Green=>pauseIcon,TrayColor.Blue=>active,TrayColor.Orange=>typingIcon,_=>errorIcon
        };
    }
    string OnlineDestinations()=>UiPreferences.RouteFor(vm.Provider,vm.Selected) switch{
        Route.Google=>"Google Translate",Route.MyMemory=>"MyMemory",_=>"Google / MyMemory"};
}
