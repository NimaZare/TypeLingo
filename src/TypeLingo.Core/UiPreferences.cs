using System;
using System.Globalization;
using System.Linq;
using System.Text;
namespace TypeLingo;
public enum AppearanceMode { Dark,Light,System }
public enum ProviderPreference { Default,Google,MyMemory,GoogleThenMyMemory }
public static class UiPreferences
{
    public static Route RouteFor(ProviderPreference p,Mode mode)=>p switch{
        ProviderPreference.Google=>Route.Google,
        ProviderPreference.MyMemory=>Route.MyMemory,
        ProviderPreference.GoogleThenMyMemory=>Route.Auto,
        _=>mode==Mode.Auto?Route.Auto:Route.Google
    };
    public static string Digits(string value,bool english){
        var sb=new StringBuilder(value.Length);
        foreach(var c in value)sb.Append(!english&&c is >= '0' and <= '9'?(char)('۰'+c-'0'):!english&&c=='.'?'٫':c);
        return sb.ToString();
    }
    public static string DelayText(int ms,bool english)=>Digits((ms/1000d).ToString("0.###",CultureInfo.InvariantCulture),english)+(english?" s":" ثانیه");
    public static bool TryDelay(string value,out int ms){
        var text=new StringBuilder();
        foreach(var c in value.Trim()){
            if(c is >= '۰' and <= '۹')text.Append((char)('0'+c-'۰'));
            else if(c is >= '٠' and <= '٩')text.Append((char)('0'+c-'٠'));
            else text.Append(c);
        }
        return int.TryParse(text.ToString(),NumberStyles.None,CultureInfo.InvariantCulture,out ms)&&ms is >=200 and <=3000;
    }
}
