using System;
namespace TypeLingo;
public enum TrayColor { Gray,Green,Blue,Orange,Red }
public static class TrayStatus
{
    public static TrayColor Color(Phase phase,bool enabled,Mode mode,string? provider)
    {
        if(ErrorLatch.IsError(phase))return TrayColor.Red;
        if(!enabled||phase is Phase.Disabled)return TrayColor.Gray;
        if(phase is Phase.Editing or Phase.Translating)return TrayColor.Orange;
        if(phase==Phase.Paused)return TrayColor.Green;
        // In automatic mode the real last successful engine wins. A mixed
        // result used the network, so never advertise it as wholly offline.
        bool local=mode==Mode.Offline||provider=="Argos • Offline";
        return local?TrayColor.Blue:TrayColor.Green;
    }
}
