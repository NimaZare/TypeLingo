using System;
using System.Collections.Generic;
namespace TypeLingo;
// The accepted Aurora Glass dark palette remains byte-for-byte unchanged.
// Light mode maps surface, text and semantic accent roles without altering layout.
public static class Palette
{
    static readonly Dictionary<string,string> Light=new(StringComparer.OrdinalIgnoreCase){
        ["0C2044"]="EAF4FF",["0F1038"]="F6F3FF",["253F65"]="E1EEFC",["0D1B47"]="F5F4FF",
        ["243F72"]="B4C8E7",["152442"]="EDF5FF",["1D2C64"]="E3E7FB",["28365C"]="C5D4EC",
        ["1C2958"]="E6EDFD",["353B85"]="DDD9F9",["152952"]="EDF3FF",
        ["263B68"]="F9FCFF",["1D2855"]="E7EDFC",["647BA3"]="A6BBDD",
        ["202F5E"]="E8F1FF",["182553"]="E5E8FC",["465F99"]="C5DCFA",["353E79"]="D5D0F4",
        ["185489"]="BBE4FB",["202F72"]="D2D9FA",["53C6FC"]="418DBB",
        ["243F8D"]="CFDFF8",["502BB0"]="DFD2FA",["8384FF"]="A69BD8",
        ["1F386A"]="F7FBFF",["19274F"]="E1EAFB",["267CA7"]="C9EFFF",["162C58"]="E5EDFD",
        ["76B6DB"]="AACFE5",["286EA0"]="CCE9FA",["193B66"]="E3EFFE",["13254B"]="E5E1FA",
        ["3C537A"]="E5ECF9",["162341"]="CBD8F2",["B4D9FF"]="6B94AD",["E3F4FF"]="294B75",
        ["64F674"]="9DE4A7",["3DDD60"]="7AD89A",["AAB8D5"]="D4DDE9",["7182A6"]="B8C5DE",
        ["354D79"]="E0ECFC",["293867"]="E5E6F8",["B4D7FF"]="305879",
        ["334673"]="F5FAFF",["192542"]="E2E8F8",["339ADD"]="4588B6",["7A83A4"]="9DABC6",
        ["61EB77"]="218044",["FF5566"]="A82336",["F6FAFF"]="20314D",["F5FAFF"]="20314D",
        ["F4FAFF"]="20314D",["E3F0FF"]="334B69",["BDF6FF"]="1B5275",
        ["245B94"]="D4E8FC",["413D92"]="E0D8F9",["253961"]="F2F7FF",
        ["66CCFF"]="519EC9",["435D8B"]="ACBFDD",["203961"]="FAFCFF",["101936"]="E8EAF9",
        ["779CDC"]="ADBFE3",["101F45"]="EAF4FF",["242469"]="E4DDF8",
        ["77C9FF"]="226B9C",["DB92FF"]="7644AC",["94DDFF"]="438FB8",["9986FF"]="8272BF",
        ["253C6DA8"]="99EFF5FF",["355F88CF"]="80AAC0E4",
        ["9ECEFF"]="326A98",["FFDF54"]="95680A",["65F6AB"]="18764B",
        ["65C8FF"]="216C9B",["64DAFF"]="216C9B",["FF8995"]="A92F42",["78DCF9"]="266C9B",
        ["B6ACFF"]="674EAB",["F6B8FF"]="84469E",["85C5FF"]="27699E",["FF8599"]="A72D46",
        ["63D9FF"]="2678AD",["314778"]="D7E4F5",["101D3A"]="FBFDFF",["628FC3"]="9EB6D6",
        ["0D183D"]="F2F5FF",["ACCEFF"]="B0C6E7",["B2070D25"]="A05B6D8C",
        ["253E69"]="F4FAFF",["101933"]="E3E9FA",["DDEBFF"]="E1E8F7"
    };
    public static bool IsLight(AppearanceMode mode,bool systemLight)=>mode==AppearanceMode.Light||mode==AppearanceMode.System&&systemLight;
    public static string Color(string dark,bool light)=>light&&Light.TryGetValue(dark,out var color)?color:dark;
}
