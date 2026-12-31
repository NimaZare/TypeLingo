using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
namespace TypeLingo;
public enum Mode { Offline, Auto, Online }
public sealed class Preferences : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public const int CurrentOnlineConsent=1;
    int onlineConsent;
    string[] excludedApps=[];
    public bool OnlineApproved=>onlineConsent==CurrentOnlineConsent;
    public string[] ExcludedApps=> (string[])excludedApps.Clone();
    public bool IsExcluded(string process)=>AppExclusions.Contains(excludedApps,process);
    public bool AddExcludedApp(string value){
        if(!AppExclusions.TryNormalize(value,out var name)||excludedApps.Length>=AppExclusions.Limit||IsExcluded(name))return false;
        excludedApps=AppExclusions.Normalize(System.Linq.Enumerable.Append(excludedApps,name));Notify();return true;
    }
    public bool RemoveExcludedApp(string value){
        if(!AppExclusions.TryNormalize(value,out var name)||!IsExcluded(name))return false;
        excludedApps=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(excludedApps,x=>!x.Equals(name,StringComparison.OrdinalIgnoreCase)));
        Notify();return true;
    }
    public void SetOnlineApproval(bool allow){
        onlineConsent=allow?CurrentOnlineConsent:0;
        if(!allow&&Selected!=Mode.Offline)Enabled=false;
        Notify();
    }
    public bool CanEnable=>Selected==Mode.Offline||OnlineApproved;
    public bool BatterySaver {get;private set;}
    public void SetBatterySaver(bool enabled){if(BatterySaver==enabled)return;BatterySaver=enabled;Notify();}
    public bool Enabled {get; private set;}
    public bool Reverse {get; private set;}
    public Mode Selected {get; private set;} = Mode.Auto;
    public int Delay {get; private set;} = 1000;
    public bool English {get;private set;}
    public bool WindowsKeys {get;private set;} = true;
    public bool StartEnabled {get;private set;}
    public AppearanceMode Theme {get;private set;}=AppearanceMode.Dark;
    public ProviderPreference Provider {get;private set;}=ProviderPreference.Default;
    public ShortcutProfile? CustomShortcuts {get;private set;}
    public ShortcutProfile Shortcuts=>CustomShortcuts??ShortcutProfile.Preset(WindowsKeys,UseShift);
    public void SetTheme(AppearanceMode value){if(!Enum.IsDefined(value))return;Theme=value;Notify();}
    public void SetProvider(ProviderPreference value){if(!Enum.IsDefined(value))return;Provider=value;Notify();}
    public bool SetShortcuts(ShortcutProfile value){
        if(!value.Valid())return false;CustomShortcuts=value;Hotkeys=true;Notify();return true;
    }
    public void SetHotkeys(bool enabled){Hotkeys=enabled;Notify();}
    public void SetStartEnabled(bool value){StartEnabled=value;Notify();}
    public void BeginSession()=>Enabled=StartEnabled&&CanEnable;
    public void SetEnglish(bool value){English=value;Notify();}
    public bool UseShift {get; private set;}
    public bool Hotkeys {get; private set;} = true;
    public void Toggle() { if(!Enabled&&!CanEnable)return;Enabled=!Enabled; Notify(); }
    public void Swap() { Reverse=!Reverse; Notify(); }
    public void Choose(Mode mode) { if(!Enum.IsDefined(mode))return;Selected=mode;if(!CanEnable)Enabled=false;Notify(); }
    public void Pause(int ms) { Delay=Math.Clamp(ms,200,3000); Notify(); }
    public void Keys(bool active, bool shift,bool win=false) { WindowsKeys=win; Hotkeys=active; UseShift=shift; CustomShortcuts=null;Notify(); }
    void Notify() => PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(null));
    record State(bool Enabled,bool Reverse,Mode Selected,int Delay,bool UseShift,bool Hotkeys,bool English=false,bool WindowsKeys=false,bool StartEnabled=false,AppearanceMode Theme=AppearanceMode.Dark,ProviderPreference Provider=ProviderPreference.Default,ShortcutProfile? CustomShortcuts=null,int OnlineConsent=0,string[]? ExcludedApps=null,bool BatterySaver=false);
    public void Save(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(new State(Enabled,Reverse,Selected,Delay,UseShift,Hotkeys,English,WindowsKeys,StartEnabled,Theme,Provider,CustomShortcuts,onlineConsent,excludedApps,BatterySaver)));
        File.Move(file+".tmp",file,true);
    }
    public static Preferences Load(string file)
    {
        if(File.Exists(file)) try {
            var s=JsonSerializer.Deserialize<State>(File.ReadAllText(file));
            if(s!=null && Enum.IsDefined(s.Selected) && s.Delay is >=200 and <=3000)
                return new(){Enabled=s.Enabled&&(s.Selected==Mode.Offline||s.OnlineConsent==CurrentOnlineConsent),onlineConsent=s.OnlineConsent==CurrentOnlineConsent?s.OnlineConsent:0,excludedApps=AppExclusions.Normalize(s.ExcludedApps),BatterySaver=s.BatterySaver,Reverse=s.Reverse,Selected=s.Selected,Delay=s.Delay,UseShift=s.UseShift,Hotkeys=s.Hotkeys,English=s.English,WindowsKeys=s.WindowsKeys,StartEnabled=s.StartEnabled,Theme=Enum.IsDefined(s.Theme)?s.Theme:AppearanceMode.Dark,Provider=Enum.IsDefined(s.Provider)?s.Provider:ProviderPreference.Default,CustomShortcuts=s.CustomShortcuts?.Valid()==true?s.CustomShortcuts:null};
        } catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException) {}
        return new();
    }
}
