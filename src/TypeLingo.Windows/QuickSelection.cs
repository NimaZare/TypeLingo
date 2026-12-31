using System;
using System.Threading;
using System.Windows.Automation;
namespace TypeLingo;
internal sealed partial class FieldMonitor
{
    internal enum SelectionStatus { Ready,Empty,Protected,Unavailable,TooLong }
    internal sealed record SelectionResult(Config Config,IntPtr Window,SelectionStatus Status,string? Text);
    sealed record SelectionRequest(Config Config,IntPtr Window,long When,Action<SelectionResult> Deliver);
    SelectionRequest? selectionRequest;
    public void RequestSelection(Action<SelectionResult> deliver){
        var c=config;
        if(stopping||c.Token.IsCancellationRequested)return;
        Interlocked.Exchange(ref selectionRequest,new(c,GetForegroundWindow(),Environment.TickCount64,deliver));
        wake.Set();
    }
    public bool SelectionStillCurrent(SelectionResult result)=>!stopping&&ReferenceEquals(config,result.Config)&&
        !result.Config.Token.IsCancellationRequested&&GetForegroundWindow()==result.Window;
    void HandleSelection(SelectionRequest selection){
        var c=selection.Config;var win=selection.Window;
        bool Current()=>!stopping&&ReferenceEquals(c,config)&&!c.Token.IsCancellationRequested&&
            GetForegroundWindow()==win&&Environment.TickCount64-selection.When<=3000;
        if(!Current()||win==IntPtr.Zero)return;
        void Send(SelectionStatus status,string? text=null){
            if(Current())selection.Deliver(new(c,win,status,text));
        }
        try{
            var focus=AutomationElement.FocusedElement;
            if(focus==null||!Inspect(c,win,focus,true,out _)){Send(SelectionStatus.Protected);return;}
            if(!Current()||!focus.TryGetCurrentPattern(TextPattern.Pattern,out var obj)||obj is not TextPattern p||
                p.SupportedTextSelection==SupportedTextSelection.None){Send(SelectionStatus.Unavailable);return;}
            var ranges=p.GetSelection();
            if(ranges.Length!=1){Send(SelectionStatus.Empty);return;}
            if(!Current()||AutomationElement.FocusedElement is not AutomationElement focused||!Automation.Compare(focus,focused))return;
            // Explicit user action only; bound the read and never call GetText
            // on a whole document or silently paste/copy using the clipboard.
            var text=ranges[0].GetText(Translator.MaxLength+1);
            if(!Current()||AutomationElement.FocusedElement is not AutomationElement latest||!Automation.Compare(focus,latest)||!Inspect(c,win,focus,true,out _))return;
            if(string.IsNullOrWhiteSpace(text)){Send(SelectionStatus.Empty);return;}
            if(text.Length>Translator.MaxLength){Send(SelectionStatus.TooLong);return;}
            if(ContentGuard.IsProtected(text)){Send(SelectionStatus.Protected);return;}
            Send(SelectionStatus.Ready,text);
        }catch(Exception){Send(SelectionStatus.Unavailable);}
    }
}
