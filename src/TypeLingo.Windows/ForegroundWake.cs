using System;
using System.Runtime.InteropServices;
using System.Threading;
namespace TypeLingo;

public partial class MainWindow
{
    // Foreground HWND notification only: no key, text, clipboard or mouse hook.
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void ForegroundEvent(IntPtr hook,uint eventType,IntPtr window,int objectId,int childId,uint sourceThread,uint eventTime);
    [DllImport("user32.dll",SetLastError=true)]
    static extern IntPtr SetWinEventHook(uint eventMin,uint eventMax,IntPtr module,ForegroundEvent callback,uint process,uint thread,uint flags);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool UnhookWinEvent(IntPtr hook);
    ForegroundEvent? foregroundEvent;
    IntPtr foregroundHook;
    void SyncForegroundHook(bool enable){
        if(enable&&foregroundHook==IntPtr.Zero){
            foregroundEvent??=(_,_,_,_,_,_,_)=>{if(!quitting)monitor.ForegroundSignal();};
            // EVENT_SYSTEM_FOREGROUND, WINEVENT_OUTOFCONTEXT.
            foregroundHook=SetWinEventHook(3,3,IntPtr.Zero,foregroundEvent,0,0,0);
        }else if(!enable&&foregroundHook!=IntPtr.Zero){
            UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;
        }
    }
}
internal sealed partial class FieldMonitor
{
    public void ForegroundSignal(){
        if(stopping)return;
        var observedSession=Interlocked.Read(ref session);
        var oldWindow=window;
        var lifetime=Volatile.Read(ref fieldLifetime);
        if(oldWindow!=IntPtr.Zero&&GetForegroundWindow()!=oldWindow&&observedSession==Interlocked.Read(ref session)&&lifetime!=null){
            Interlocked.Exchange(ref lost,observedSession);
            try{lifetime.Cancel();}catch(ObjectDisposedException){}
        }
        wake.Set();
    }
}
