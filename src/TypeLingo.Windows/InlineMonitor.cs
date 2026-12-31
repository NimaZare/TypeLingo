using System;
using System.Threading;
using System.Windows.Automation;
namespace TypeLingo;
internal sealed partial class FieldMonitor
{
    sealed record Command(IntPtr Window,long Session,long Time);
    Command? request;
    long session,edits;
    InlineSession? flow;
    public void UndoField(){
        Interlocked.Exchange(ref request,new Command(GetForegroundWindow(),Interlocked.Read(ref session),Environment.TickCount64));
        wake.Set();
    }
    bool Same(Config c,AutomationElement e){
        if(stopping||c.Token.IsCancellationRequested||fieldLifetime==null||fieldLifetime.IsCancellationRequested||
            !ReferenceEquals(config,c)||GetForegroundWindow()!=window)return false;
        var current=AutomationElement.FocusedElement;
        return Interlocked.Read(ref lost)!=Interlocked.Read(ref session)&&current!=null&&Automation.Compare(e,current)&&
            Inspect(c,window,current,false,out _)&&!stopping&&ReferenceEquals(config,c)&&GetForegroundWindow()==window;
    }
    Phase Inline(Config c,AutomationElement e,Phase state,long now,Command? cmd){
        bool undo=cmd!=null&&cmd.Window==window&&cmd.Session==Interlocked.Read(ref session)&&now-cmd.Time<=1000;
        var capturedWindow=window;
        var capturedSession=Interlocked.Read(ref session);
        flow??=new InlineSession(c.Reverse,c.Mode,translator,c.Route,fieldLifetime!.Token,
            ()=>!stopping&&ReferenceEquals(config,c)&&GetForegroundWindow()==capturedWindow&&
                Interlocked.Read(ref session)==capturedSession&&Interlocked.Read(ref lost)!=capturedSession);
        ValuePattern? pattern=null;
        string? Read(){
            if(!Same(c,e))return null;
            if(pattern==null){
                if(!e.TryGetCurrentPattern(ValuePattern.Pattern,out var obj)||obj is not ValuePattern p||p.Current.IsReadOnly)
                    throw new InvalidOperationException();
                pattern=p;
            }
            return pattern.Current.Value;
        }
        void Write(string before,string value){
            if(!Same(c,e)||pattern==null||pattern.Current.Value!=before)throw new InvalidOperationException();
            pattern.SetValue(value);
        }
        var result=flow.Poll(state,now,undo,()=>Interlocked.Read(ref edits),Read,Write);
        if(flow.JustWritten is string value){
            try{var version=Interlocked.Read(ref edits);CaretEnd(c,e,value,Read,()=>Interlocked.Read(ref edits)==version);}catch(Exception){/* The tab may already have closed. */}
        }
        if(flow.LastProvider!=null)provider=flow.LastProvider;
        return result;
    }
}
