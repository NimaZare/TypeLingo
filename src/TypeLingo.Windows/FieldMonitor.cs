using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
namespace TypeLingo;

internal sealed partial class FieldMonitor : IDisposable
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    internal sealed record Config(bool Enabled,int Delay,bool Reverse,Mode Mode,Route Route,string[] Excluded,CancellationToken Token,bool Battery=false);
    readonly AutoResetEvent wake=new(false);
    readonly PauseGate gate=new();
    readonly Action<Config,Phase,string?> show;
    volatile bool stopping;
    volatile Config config=new(false,1000,false,Mode.Auto,Route.Auto,[],CancellationToken.None);
    readonly object configLock=new();
    CancellationTokenSource configLifetime=new();
    CancellationTokenSource? fieldLifetime;
    Config? previous;
    AutomationElement? field;
    AutomationEventHandler? handler;
    AutomationPropertyChangedEventHandler? focusChanged,valueChanged;
    AutomationFocusChangedEventHandler? globalFocus;
    long lost=-1;
    IntPtr window;
    Phase? last;
    string? provider,lastProvider;
    bool eligibleApp;
    readonly Translator translator;
    public FieldMonitor(Action<Config,Phase,string?> show,Translator translator){
        this.translator=translator;this.show=show;
        var thread=new Thread(Run){IsBackground=true,Name="TypeLingo.UIA"};
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }
    public Config Current=>config;
    public bool Apply(bool enabled,int delay,bool reverse,Mode mode,Route route,string[] exclusions,bool battery=false,bool force=false){
        CancellationTokenSource old;
        lock(configLock){
            if(stopping)return false;
            var current=config;
            if(!force&&current.Enabled==enabled&&current.Delay==delay&&current.Reverse==reverse&&
                current.Mode==mode&&current.Route==route&&current.Battery==battery&&
                current.Excluded.SequenceEqual(exclusions,StringComparer.OrdinalIgnoreCase)&&current.Token.CanBeCanceled)return false;
            old=configLifetime;configLifetime=new();
            config=new(enabled,delay,reverse,mode,route,(string[])exclusions.Clone(),configLifetime.Token,battery);
        }
        try{old.Cancel();}finally{old.Dispose();}
        Interlocked.Exchange(ref request,null);Interlocked.Exchange(ref selectionRequest,null);
        gate.Cancel();wake.Set();return true;
    }
    public void Suspend(){var c=config;Apply(false,c.Delay,c.Reverse,c.Mode,c.Route,c.Excluded,c.Battery,true);}
    public void Dispose(){
        lock(configLock){if(stopping)return;stopping=true;configLifetime.Cancel();}
        Interlocked.Exchange(ref selectionRequest,null);
        gate.Cancel();wake.Set();
    }
    // A system focus-change notification is only a wakeup. No global content or
    // key capture. The active field is still revalidated by the worker.
    void FocusNotifications(bool active){
        if(active&&globalFocus==null){
            var callback=new AutomationFocusChangedEventHandler((_,_)=>{if(!stopping)wake.Set();});
            try{Automation.AddAutomationFocusChangedEventHandler(callback);globalFocus=callback;}
            catch(Exception){/* Timed fallback still checks foreground focus. */}
        }else if(!active&&globalFocus!=null){
            var callback=globalFocus;globalFocus=null;
            try{Automation.RemoveAutomationFocusChangedEventHandler(callback);}catch(Exception){}
        }
    }
    void Detach(){
        Interlocked.Increment(ref session);
        var lifetime=Interlocked.Exchange(ref fieldLifetime,null);
        if(lifetime!=null){lifetime.Cancel();lifetime.Dispose();}
        flow?.Dispose();flow=null;gate.Cancel();
        var old=field;var cb=handler;field=null;handler=null;
        var listener=focusChanged;focusChanged=null;
        var valueListener=valueChanged;valueChanged=null;
        if(old!=null&&listener!=null)try{Automation.RemoveAutomationPropertyChangedEventHandler(old,listener);}catch(Exception){}
        if(old!=null&&valueListener!=null)try{Automation.RemoveAutomationPropertyChangedEventHandler(old,valueListener);}catch(Exception){}
        if(old!=null&&cb!=null)try{Automation.RemoveAutomationEventHandler(TextPattern.TextChangedEvent,old,cb);}catch(Exception){}
    }
    static bool? Flag(AutomationElement e,AutomationProperty p)=>e.GetCurrentPropertyValue(p,true) as bool?;
    static string FieldMetadata(AutomationElement element){
        var label=element.GetCurrentPropertyValue(AutomationElement.LabeledByProperty,true) as AutomationElement;
        string Get(AutomationElement e,AutomationProperty property)=>e.GetCurrentPropertyValue(property,true) as string??"";
        return string.Join(" | ",Get(element,AutomationElement.NameProperty),Get(element,AutomationElement.HelpTextProperty),
            label==null?"":Get(label,AutomationElement.NameProperty),Get(element,AutomationElement.ItemTypeProperty));
    }
    Phase Skip(Phase phase){if(field!=null)Detach();return phase;}
    Phase Probe(Config c,Command? command){
        eligibleApp=false;
        if(!c.Enabled)return Skip(Phase.Disabled);
        var win=GetForegroundWindow();
        if(win==IntPtr.Zero||GetWindowThreadProcessId(win,out var pid)==0||pid==Environment.ProcessId)return Skip(Phase.Waiting);
        // An attached session needs only a cheap focus identity check while
        // waiting. Reads/writes perform full security validation again.
        if(field!=null&&win==window&&Interlocked.Read(ref lost)!=Interlocked.Read(ref session)&&fieldLifetime?.IsCancellationRequested==false){
            var current=AutomationElement.FocusedElement;
            if(current!=null&&Automation.Compare(field,current)&&current.Current.HasKeyboardFocus){
                eligibleApp=true;
                var now=Environment.TickCount64;
                return Inline(c,current,gate.Poll(now),now,command);
            }
        }
        if(field!=null)Detach();
        using var proc=Process.GetProcessById((int)pid);
        var app=AppCompatibility.Identify(proc.ProcessName);
        eligibleApp=app!=AppFamily.Unknown||AppCompatibility.HostFrame(proc.ProcessName);
        if(!eligibleApp)return Phase.Waiting;
        if(AppExclusions.Contains(c.Excluded,proc.ProcessName))return Phase.Excluded;
        var focus=AutomationElement.FocusedElement;
        if(focus==null)return Phase.Waiting;
        if(!Inspect(c,win,focus,false,out _))return Phase.Excluded;
        if(stopping||c.Token.IsCancellationRequested||!ReferenceEquals(c,config)||GetForegroundWindow()!=win)return Phase.Waiting;
        var generation=gate.Arm();
        var currentSession=Interlocked.Increment(ref session);
        window=win;field=focus;
        var lifetime=CancellationTokenSource.CreateLinkedTokenSource(c.Token);
        fieldLifetime=lifetime;
        void Changed(){
            if(!stopping&&ReferenceEquals(c,config)&&GetForegroundWindow()==win&&currentSession==Interlocked.Read(ref session)){
                Interlocked.Increment(ref edits);
                gate.Change(generation,Environment.TickCount64,c.Delay);
                wake.Set();
            }
        }
        // TextPattern events for rich bridges; ValuePattern property
        // notification for native standard editors. Ignore its value payload.
        bool subscribed=false;
        handler=(_,_)=>Changed();
        try{Automation.AddAutomationEventHandler(TextPattern.TextChangedEvent,focus,TreeScope.Element,handler);subscribed=true;}
        catch(Exception){handler=null;}
        valueChanged=(_,_)=>Changed();
        try{Automation.AddAutomationPropertyChangedEventHandler(focus,TreeScope.Element,valueChanged,ValuePattern.ValueProperty);subscribed=true;}
        catch(Exception){valueChanged=null;}
        if(!subscribed)return Skip(Phase.Unavailable);
        focusChanged=(_,args)=>{
            if(args.NewValue is false&&Interlocked.Read(ref session)==currentSession){
                Interlocked.Exchange(ref lost,currentSession);
                try{lifetime.Cancel();}catch(ObjectDisposedException){}
                wake.Set();
            }
        };
        try{Automation.AddAutomationPropertyChangedEventHandler(focus,TreeScope.Element,focusChanged,AutomationElement.HasKeyboardFocusProperty);}
        catch(Exception){focusChanged=null;}
        // Focus alone never initiates translation.
        return Phase.Ready;
    }
    void Run(){
        try{
            while(!stopping){
                var c=config;
                if(!ReferenceEquals(previous,c)){
                    var changedEnabled=previous==null||previous.Enabled!=c.Enabled;
                    Detach();last=null;provider=lastProvider=null;previous=c;
                    if(changedEnabled)FocusNotifications(c.Enabled);
                }
                var selection=Interlocked.Exchange(ref selectionRequest,null);
                if(selection!=null){Detach();HandleSelection(selection);}
                Phase state;
                var cmd=Interlocked.Exchange(ref request,null);
                try{state=Probe(c,cmd);}
                catch(Exception){Detach();state=Phase.Unavailable;}
                if(stopping)break;
                if(ReferenceEquals(c,config)&&(state!=last||provider!=lastProvider)){last=state;lastProvider=provider;show(c,state,provider);}
                wake.WaitOne(MonitorCadence.Wait(c.Enabled,field!=null,eligibleApp,state,c.Battery,gate.Remaining(Environment.TickCount64)));
            }
        }finally{FocusNotifications(false);Detach();lock(configLock)configLifetime.Dispose();}
    }
}
