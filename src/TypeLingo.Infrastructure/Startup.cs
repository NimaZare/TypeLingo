using System;
using System.IO;
using Microsoft.Win32;

namespace TypeLingo;
internal static class Startup
{
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name="TypeLingo";
    static string Command {
        get{
            var exe=Environment.ProcessPath??throw new InvalidOperationException("Executable path unavailable");
            if(!Path.GetFileName(exe).Equals("TypeLingo.exe",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use the published executable");
            return "\""+exe+"\" --background";
        }
    }
    public static bool Enabled(){
        using var key=Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
    }
    public static void Set(bool enabled){
        using var key=Registry.CurrentUser.CreateSubKey(RunKey,true);
        if(enabled)key.SetValue(Name,Command,RegistryValueKind.String);
        else key.DeleteValue(Name,false);
    }
}
