using System;
using TypeLingo;
static class DetectionTests {
    public static void Run(Action<bool> check){
        check(FieldPolicy.Identify("Chrome")==Browser.Chrome);
        check(FieldPolicy.Identify("firefox")==Browser.Firefox);
        check(FieldPolicy.Identify("chromeHelper")==Browser.None);
        check(FieldPolicy.CanMonitor(true,Browser.Chrome)&&FieldPolicy.CanMonitor(true,Browser.Firefox));
        check(!FieldPolicy.CanMonitor(false,Browser.Chrome)&&!FieldPolicy.CanMonitor(false,Browser.Firefox));
        check(!FieldPolicy.CanMonitor(true,Browser.None));
        check(FieldPolicy.Accept(false,false,true,true,"","Typing your message"));
        foreach(var label in new[]{"Email address","Phone number","Mobile number","شماره تلفن","شماره همراه","ایمیل","گذرواژه","کد تأیید","Security code","OTP","Enter PIN","Password","Credit card","National ID","Telephone"})
            check(!FieldPolicy.Accept(false,false,true,true,"generic",label));
        foreach(var id in new[]{"pininput","pwdInput","emailaddress","telephone","mobile_number","national_id","شماره‌تلفن"})
            check(!FieldPolicy.Accept(false,false,true,true,id));
        check(FieldPolicy.Accept(false,false,true,true,"message"));
        check(!FieldPolicy.Accept(true,false,true,true,""));
        check(!FieldPolicy.Accept(null,false,true,true,""));
        check(!FieldPolicy.Accept(false,null,true,true,""));
        check(!FieldPolicy.Accept(false,true,true,true,""));
        check(!FieldPolicy.Accept(false,false,false,true,""));
        check(!FieldPolicy.Accept(false,false,true,false,""));
        foreach(var key in new[]{"otp","pin","one-time-code","creditCard","cvv","PASSWORD","security_code","رمز","login","verificationCode"})
            check(!FieldPolicy.Accept(false,false,true,true,key));
        var gate=new PauseGate();
        check(gate.Poll(0)==Phase.Waiting);
        var first=gate.Arm();
        check(gate.Poll(5000)==Phase.Ready);
        gate.Change(first,5001,1000);
        check(gate.Poll(6000)==Phase.Editing);
        gate.Change(first,6000,1000);
        check(gate.Poll(6001)==Phase.Editing);
        check(gate.Poll(7000)==Phase.Paused);
        check(gate.Poll(7001)==Phase.Ready);
        gate.Change(first,8000,300);
        gate.Cancel();
        check(gate.Poll(8400)==Phase.Waiting);
        var second=gate.Arm();
        gate.Change(first,8500,200);
        check(gate.Poll(9000)==Phase.Ready);
        gate.Change(second,9000,10);
        check(gate.Poll(9199)==Phase.Editing);
        check(gate.Poll(9200)==Phase.Paused);
        gate.Change(second,10000,4000);
        check(gate.Poll(12999)==Phase.Editing);
        check(gate.Poll(13000)==Phase.Paused);
    }
}
