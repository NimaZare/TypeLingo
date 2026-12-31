using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;
namespace TypeLingo;
internal sealed partial class FieldMonitor
{
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct KeyInput{
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(12)] public uint flags;
        public KeyInput(ushort k,uint f){type=1;key=k;flags=f;}
    }
    [DllImport("user32.dll")] static extern uint SendInput(uint n,KeyInput[] input,int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    void CaretEnd(Config config,AutomationElement element,string written,Func<string?> read,Func<bool> unchanged){
        bool Safe()=>unchanged()&&Same(config,element)&&read()==written&&GetForegroundWindow()==window&&unchanged();
        if(!Safe())return;
        try{
            if(element.TryGetCurrentPattern(TextPattern.Pattern,out var pattern)&&pattern is TextPattern text){
                var range=text.DocumentRange;
                range.MoveEndpointByRange(TextPatternRangeEndpoint.Start,range,TextPatternRangeEndpoint.End);
                if(!Safe())return;
                range.Select();
                var actual=text.GetSelection();
                if(actual.Length==1&&actual[0].CompareEndpoints(TextPatternRangeEndpoint.Start,range,TextPatternRangeEndpoint.End)==0&&
                    actual[0].CompareEndpoints(TextPatternRangeEndpoint.End,range,TextPatternRangeEndpoint.End)==0)return;
            }
        }catch(Exception){/* Some providers expose TextPattern but reject selection. */}
        // Only on x64, after a verified write in the original focused field.
        foreach(var key in new[]{1,2,16,17,18,91,92})if(GetAsyncKeyState(key)<0)return;
        if(!Safe())return;
        KeyInput[] end={new(0x11,0),new(0x23,1),new(0x23,3),new(0x11,2)};
        var sent=SendInput((uint)end.Length,end,Marshal.SizeOf<KeyInput>());
        // If injection is interrupted after a key-down, release only our keys.
        if(sent>0&&sent<end.Length){
            KeyInput[] release={new(0x23,3),new(0x11,2)};
            SendInput((uint)release.Length,release,Marshal.SizeOf<KeyInput>());
        }
    }
}
