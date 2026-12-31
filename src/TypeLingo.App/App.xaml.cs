using System;
using System.Threading;
using System.Windows;
namespace TypeLingo;
public partial class App : Application
{
    // Stable across versions and install/portable paths, within this Windows session.
    internal const string InstanceMutex=@"Local\TypeLingo.Desktop";
    internal const string ShutdownEvent=@"Local\TypeLingo.Shutdown";
    readonly Mutex instance=new(false,InstanceMutex);
    EventWaitHandle? shutdownSignal;
    RegisteredWaitHandle? shutdownWait;
    bool acquired;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(Array.Exists(e.Args,a=>a.Equals("--shutdown",StringComparison.OrdinalIgnoreCase))){
            // An installer/upgrader may ask this user's running copy to exit.
            // Never launch another tray process in shutdown mode.
            try{using var signal=EventWaitHandle.OpenExisting(ShutdownEvent);signal.Set();}
            catch(WaitHandleCannotBeOpenedException){}
            Shutdown();return;
        }
        bool background=Array.Exists(e.Args,a=>a.Equals("--background",StringComparison.OrdinalIgnoreCase));
        try { acquired=instance.WaitOne(0); }
        catch (AbandonedMutexException) { acquired=true; }
        if (!acquired) {
            if(!background){
                var prefs=Preferences.Load(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TypeLingo","preferences.json"));
                MessageBox.Show(prefs.English?"TypeLingo is already running in the system tray.":"برنامه در کنار ساعت ویندوز در حال اجراست.", "TypeLingo");
            }
            Shutdown();return;
        }
        shutdownSignal=new EventWaitHandle(false,EventResetMode.AutoReset,ShutdownEvent);
        shutdownWait=ThreadPool.RegisterWaitForSingleObject(shutdownSignal,(_,timedOut)=>{
            if(timedOut||Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(new Action(()=>{if(MainWindow is TypeLingo.MainWindow w)w.RequestExit();else Shutdown();}));
        },null,Timeout.Infinite,false);
        var window=new MainWindow();
        MainWindow=window;
        if(background){window.ShowActivated=false;window.WindowState=WindowState.Minimized;}
        window.Show();
        if(background)window.Hide();
    }
    protected override void OnExit(ExitEventArgs e){
        shutdownWait?.Unregister(null);shutdownSignal?.Dispose();
        if(acquired){instance.ReleaseMutex();acquired=false;}
        instance.Dispose();base.OnExit(e);
    }
}
