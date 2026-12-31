using System;
using System.Threading;
using System.Threading.Tasks;
namespace TypeLingo;

// The worker owns this state for exactly one focused field. No global keyboard hook.
internal sealed class InlineSession(bool reverse,Mode mode,Translator translator,Route? preference=null,CancellationToken lifetime=default,Func<bool>? active=null) : IDisposable
{
    InlineDraft draft=new(reverse);
    CancellationTokenSource? cancellation;
    Task<Result>? pending;
    const long VisiblePauseMs=250;
    long started,confirmBy,showUntil,pausedUntil;
    string? snapshot,expected,ignore;
    DraftPlan? plan;
    string? completedProvider;
    public string? LastProvider {get;private set;}
    bool restoring;
    Phase feedback;
    public string? JustWritten {get;private set;}
    void Cancel(){
        cancellation?.Cancel();cancellation?.Dispose();cancellation=null;
        pending=null;plan=null;snapshot=expected=null;completedProvider=null;
    }
    public void Dispose(){Cancel();draft.Clear();ignore=null;JustWritten=null;LastProvider=null;}
    Phase Show(Phase state,long now){
        feedback=state;showUntil=now+1400;return state;
    }
    Phase Verify(string? value,long now){
        if(value==expected){
            if(restoring)draft.Restored();
            else {draft.Commit(plan!,expected!);LastProvider=completedProvider;}
            JustWritten=expected;ignore=expected;Cancel();
            return Show(restoring?Phase.Restored:Phase.Replaced,now);
        }
        if(value!=snapshot){Cancel();return Phase.Editing;}
        if(now<confirmBy)return Phase.Translating;
        ignore=snapshot;Cancel();return Phase.WriteFailed;
    }
    Phase Write(string before,string after,bool undo,long now,Func<string?> read,Action<string,string> write){
        snapshot=before;expected=after;restoring=undo;confirmBy=now+1200;
        try{if(read()!=before){Cancel();return Phase.Editing;}write(before,after);return Verify(read(),now);}
        catch(Exception){ignore=before;Cancel();return Phase.WriteFailed;}
    }
    public Phase Poll(Phase gate,long now,bool undo,Func<long> revision,Func<string?> read,Action<string,string> write){
        JustWritten=null;
        if(lifetime.IsCancellationRequested||active?.Invoke()==false){Dispose();return Phase.Waiting;}
        if(expected!=null)return Verify(read(),now);
        if(undo){
            Cancel();
            var before=read();
            var original=before==null?null:draft.Undo(before);
            if(original==null||read()!=before)return Phase.Ready;
            return Write(before!,original,true,now,read,write);
        }
        if(pending!=null){
            if(revision()!=started){
                Cancel();
                if(gate!=Phase.Paused)return Phase.Editing;
            }else{
                if(now<pausedUntil)return Phase.Paused;
                if(!pending.IsCompleted)return Phase.Translating;
                if(!pending.IsCompletedSuccessfully){
                    var err=pending.Exception?.GetBaseException();
                    Cancel();
                    return err is System.Text.Json.JsonException?Phase.InvalidReply:Phase.Failed;
                }
                var output=pending.Result.Text;completedProvider=pending.Result.Provider;
                pending=null;
                if(output.Length>4000){Cancel();return Phase.InvalidReply;}
                if(output==snapshot){LastProvider=completedProvider;ignore=snapshot;Cancel();return Phase.Ready;}
                if(read()!=snapshot||revision()!=started){Cancel();return Phase.Ready;}
                return Write(snapshot!,output,false,now,read,write);
            }
        }
        if(gate==Phase.Editing){showUntil=0;return gate;}
        if(gate!=Phase.Paused)return now<showUntil?feedback:gate;
        started=revision();
        var value=read();
        if(value==null)return Phase.Ready;
        if(value==ignore)return Phase.Ready;
        ignore=null;
        if(string.IsNullOrWhiteSpace(value)){draft=new(reverse);return Phase.Ready;}
        var input=draft.Plan(value);
        if(input==null)return value.Length>Translator.MaxLength?Phase.TooLong:Phase.Excluded;
        if(read()!=value||revision()!=started)return Phase.Ready;
        plan=input;snapshot=value;
        cancellation=CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        var route=preference??(mode==Mode.Auto?Route.Auto:Route.Google);
        if(mode==Mode.Offline&&!translator.HasPack(reverse)){Cancel();return Phase.PackMissing;}
        pausedUntil=now+VisiblePauseMs;
        var captured=started;
        pending=input.Run(translator,reverse,mode,route,cancellation.Token,
            ()=>!lifetime.IsCancellationRequested&&revision()==captured&&active?.Invoke()!=false);
        _=pending.ContinueWith(t=>{_=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
        return Phase.Paused;
    }
}

internal sealed class ErrorLatch
{
    Phase? error;
    public Phase Update(Phase state){
        if(state is Phase.Disabled or Phase.Editing)error=null;
        if(IsError(state))error=state;
        return error??state;
    }
    public static bool IsError(Phase state)=>state is Phase.PackMissing or Phase.WriteFailed or Phase.Unavailable or Phase.Failed or Phase.InvalidReply or Phase.TooLong;
}
