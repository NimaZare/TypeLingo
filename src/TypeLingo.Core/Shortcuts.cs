using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
namespace TypeLingo;

// Values follow Win32 RegisterHotKey virtual-key and modifier codes.
public sealed record KeyGesture(uint Modifiers,uint Key)
{
    public static KeyGesture None=>new(0,0);
    [JsonIgnore]
    public bool IsNone=>Modifiers==0&&Key==0;
    [JsonIgnore]
    public bool Valid=>IsNone||Modifiers>0&&(Modifiers&~15u)==0&&(Modifiers&11u)!=0&&
        (Key is >=0x41 and <=0x5A or >=0x30 and <=0x39 or >=0x70 and <=0x87 or 0x1B);
    [JsonIgnore]
    public string KeyName=>Key switch{
        >=0x41 and <=0x5A or >=0x30 and <=0x39=>((char)Key).ToString(),
        >=0x70 and <=0x87=>"F"+(Key-0x6F),0x1B=>"Esc",_=>""
    };
    [JsonIgnore]
    public string[] Parts{
        get{
            var parts=new List<string>();
            if((Modifiers&2)!=0)parts.Add("Ctrl");
            if((Modifiers&8)!=0)parts.Add("Win");
            if((Modifiers&1)!=0)parts.Add("Alt");
            if((Modifiers&4)!=0)parts.Add("Shift");
            if(KeyName.Length>0)parts.Add(KeyName);
            return parts.ToArray();
        }
    }
    [JsonIgnore]
    public string Display=>string.Join(" + ",Parts);
}
public sealed record ShortcutProfile(KeyGesture Enable,KeyGesture Disable,KeyGesture Swap,KeyGesture Undo,bool ToggleEnable,KeyGesture? QuickTranslate=null)
{
    [JsonIgnore]
    public KeyGesture Selection{
        get{
            if(QuickTranslate!=null)return QuickTranslate;
            var fallback=new KeyGesture(6,0x79);
            // Keep a legacy custom profile intact if the newly introduced
            // default conflicts with a previously chosen gesture.
            return new[]{Enable,Disable,Swap,Undo}.Contains(fallback)?KeyGesture.None:fallback;
        }
    }
    public static ShortcutProfile Preset(bool windows,bool shift){
        uint m=windows?10u:shift?6u:3u;
        return new(new(m,0x54),windows?new(m,0x1B):KeyGesture.None,
            new(m,windows?0x53u:0x4Cu),new(6,0x78),!windows);
    }
    public bool Valid(){
        var g=new[]{Enable,Disable,Swap,Undo,Selection};
        return g.All(x=>x!=null&&x.Valid)&&g.Where(x=>!x.IsNone).Distinct().Count()==g.Count(x=>!x.IsNone);
    }
}
