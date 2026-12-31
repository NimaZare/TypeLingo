using System;
using System.Linq;
using TypeLingo;
static class InlineTests{
    public static void Run(Action<bool> check){
        static string? Source(InlineDraft d,string value)=>d.Plan(value)?.Pieces.Single().Text;
        var d=new InlineDraft(false);
        check(Source(d,"سلام")=="سلام");
        check(Source(d,"Hello")==null);
        check(d.Undo("Hello")==null);
        d.Commit(d.Plan("سلام")!,"Hello");
        check(Source(d,"Hello")==null);
        check(Source(d,"Hello دوست من")=="سلام دوست من");
        check(d.Undo("Hello")=="سلام");
        check(d.Undo("Hello!") == null);
        d.Commit(d.Plan("Hello دوست من")!,"Hello my friend");
        check(Source(d,"Hello my friend خوبی؟")=="سلام دوست من خوبی؟");
        check(d.Undo("Hello my friend")=="سلام دوست من");
        check(Source(d,"متن جدید")=="متن جدید");
        foreach(var text in new[]{"","   ","سلام ۱۲۳۴","تلفن 123456","test@example.com سلام","سلام https://example.org","رمز: سلام",new string('س',1001)})
            check(d.Plan(text)==null);
        var en=new InlineDraft(true);
        check(Source(en,"سلام")==null);
        check(Source(en,"Where are you?")=="Where are you?");
        en.Commit(en.Plan("Where are you?")!,"کجایی؟");
        check(Source(en,"کجایی؟ Are you OK?")=="Where are you? Are you OK?");
        check(en.Undo("کجایی؟")=="Where are you?");
        // Changing destination text must disable whole-draft reconstruction.
        var edited=new InlineDraft(false);
        edited.Commit(edited.Plan("سلام دوست من")!,"Hello my friend");
        check(edited.Plan("Hi, my dear friend!")==null);
        var plan=edited.Plan("Hi, my dear friend! خوبی؟")!;
        check(!plan.Rebuildable&&plan.UndoText=="Hi, my dear friend! خوبی؟");
        check(plan.Pieces.SequenceEqual(new DraftPiece[]{new("Hi, my dear friend! ",false),new("خوبی؟",true)}));
        edited.Commit(plan,"Hi, my dear friend! Are you okay?");
        check(edited.Undo("Hi, my dear friend! Are you okay?")=="Hi, my dear friend! خوبی؟");
        var next=edited.Plan("Hi, my dear friend! Are you okay? سلام")!;
        check(next.Pieces[0].Text=="Hi, my dear friend! Are you okay? "&&!next.Pieces[0].Translate);
        check(next.Pieces[1].Text=="سلام"&&next.Pieces[1].Translate);
        var mixed=new InlineDraft(false);
        mixed.Commit(mixed.Plan("سلام")!,"Hello (نام)");
        check(mixed.Plan("Hi (نام)")==null);
        var suffix=mixed.Plan("Hi (نام) دوست من")!;
        check(suffix.Pieces[0].Text=="Hi (نام) "&&suffix.Pieces[1].Text=="دوست من");
        var append=new InlineDraft(false);
        append.Commit(append.Plan("سلام")!,"Hello");
        check(append.Plan("Hello! custom English")==null);
        var appendPlan=append.Plan("Hello! custom English سلام")!;
        check(!appendPlan.Rebuildable&&appendPlan.Pieces[0].Text=="Hello! custom English ");
        var reverse=new InlineDraft(true);
        reverse.Commit(reverse.Plan("Hello")!,"سلام دوست");
        var reversePlan=reverse.Plan("سلام رفیق، Good morning!")!;
        check(reversePlan.Pieces.SequenceEqual(new DraftPiece[]{new("سلام رفیق، ",false),new("Good morning!",true)}));
        check(TrayStatus.Color(Phase.Paused,true,Mode.Auto,null)==TrayColor.Green);
        check(TrayStatus.Color(Phase.Editing,true,Mode.Auto,null)==TrayColor.Orange);
        check(TrayStatus.Color(Phase.Translating,true,Mode.Offline,null)==TrayColor.Orange);
        check(TrayStatus.Color(Phase.Replaced,true,Mode.Auto,"Argos • Offline")==TrayColor.Blue);
        check(TrayStatus.Color(Phase.Ready,true,Mode.Auto,"Google Translate")==TrayColor.Green);
        check(TrayStatus.Color(Phase.Ready,true,Mode.Auto,"Google Translate + Argos • Offline")==TrayColor.Green);
        check(TrayStatus.Color(Phase.Ready,true,Mode.Offline,null)==TrayColor.Blue);
        check(TrayStatus.Color(Phase.Waiting,false,Mode.Online,null)==TrayColor.Gray);
        check(TrayStatus.Color(Phase.Failed,true,Mode.Auto,null)==TrayColor.Red);
    }
}
