using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
namespace TypeLingo;

internal sealed partial class FieldMonitor
{
    readonly record struct Scope(bool Safe,bool Document,bool Root);
    readonly record struct Candidate(AppFamily App,string Host,string Provider);
    // For non-browser and embedded providers, verify the active UIA ancestry
    // belongs to the foreground HWND. Existing browsers retain the document-
    // ancestry rule, because some UIA bridges do not expose the top root.
    static Scope CheckScope(AutomationElement focus,IntPtr win,bool rootRequired){
        AutomationElement? root=rootRequired?AutomationElement.FromHandle(win):null;
        AutomationElement? node=focus;
        var walker=TreeWalker.RawViewWalker;
        bool document=false;
        for(int depth=0;depth<40&&node!=null;depth++){
            var kind=node.Current.ControlType;
            if(Flag(node,AutomationElement.IsPasswordProperty)==true)return default;
            if(depth>0&&(kind==ControlType.Group||kind==ControlType.Pane)){
                if(FieldPolicy.HasSensitiveMetadata(node.Current.AutomationId??"",node.Current.Name??""))return default;
            }
            if(kind==ControlType.ToolBar&&!document)return default;
            if(kind==ControlType.Document)document=true;
            if(rootRequired&&(new IntPtr(node.Current.NativeWindowHandle)==win||root!=null&&Automation.Compare(node,root)))
                return new(true,document,true);
            if(!rootRequired&&document)return new(true,true,false);
            if(kind==ControlType.Window)return default;
            node=walker.GetParent(node);
        }
        return default;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct ProcessEntry{
        public uint Size,Usage,ProcessId;
        public UIntPtr DefaultHeap;
        public uint ModuleId,Threads,ParentId;
        public int BasePriority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string ExeFile;
    }
    [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
    [DllImport("kernel32.dll",EntryPoint="Process32FirstW",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool Process32First(IntPtr snapshot,ref ProcessEntry entry);
    [DllImport("kernel32.dll",EntryPoint="Process32NextW",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool Process32Next(IntPtr snapshot,ref ProcessEntry entry);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool CloseHandle(IntPtr h);
    static bool Descendant(uint host,uint child){
        // Used only for cross-family WebView2. No broad permission is granted
        // to WebView2 processes merely because a supported app is foreground.
        var snapshot=CreateToolhelp32Snapshot(2,0);
        if(snapshot==new IntPtr(-1)||snapshot==IntPtr.Zero)return false;
        try{
            var entry=new ProcessEntry{Size=(uint)Marshal.SizeOf<ProcessEntry>(),ExeFile=""};
            if(!Process32First(snapshot,ref entry))return false;
            var parents=new Dictionary<uint,uint>();
            do{parents[entry.ProcessId]=entry.ParentId;entry.Size=(uint)Marshal.SizeOf<ProcessEntry>();}while(Process32Next(snapshot,ref entry));
            for(int i=0;i<24&&child!=0;i++){
                if(child==host)return true;
                if(!parents.TryGetValue(child,out var next)||next==child)return false;
                child=next;
            }
            return false;
        }finally{CloseHandle(snapshot);}
    }
    static bool Inspect(Config c,IntPtr win,AutomationElement focus,bool manual,out Candidate candidate){
        candidate=default;
        if(win==IntPtr.Zero||GetWindowThreadProcessId(win,out var pid)==0||pid==Environment.ProcessId)return false;
        using var hostProcess=Process.GetProcessById((int)pid);
        string host=hostProcess.ProcessName;
        if(AppExclusions.Contains(c.Excluded,host))return false;
        var app=AppCompatibility.Identify(host);
        var focusPid=(uint)focus.Current.ProcessId;
        if(focusPid==0||focusPid==Environment.ProcessId)return false;
        string provider=host;
        if(focusPid!=pid){using var p=Process.GetProcessById((int)focusPid);provider=p.ProcessName;}
        if(AppExclusions.Contains(c.Excluded,provider))return false;
        bool framed=AppCompatibility.HostFrame(host)&&focusPid!=pid;
        if(framed)app=AppCompatibility.Identify(provider);
        if(!manual&&app==AppFamily.Unknown)return false;
        bool webView=AppCompatibility.WebViewProvider(provider);
        bool rootRequired=manual||!AppCompatibility.Browser(app)||framed||webView;
        var scope=CheckScope(focus,win,rootRequired);
        if(!scope.Safe||rootRequired&&!scope.Root)return false;
        if(framed){if(app==AppFamily.Unknown||!scope.Root)return false;}
        else if(manual&&app==AppFamily.Unknown){if(focusPid!=pid||!scope.Root)return false;}
        else if(!AppCompatibility.ProviderAllowed(app,provider,focusPid==pid,scope.Root,
            webView&&focusPid!=pid&&Descendant(pid,focusPid)))return false;
        var kind=focus.Current.ControlType;
        bool edit=kind==ControlType.Edit,document=kind==ControlType.Document;
        bool focused=focus.Current.HasKeyboardFocus&&focus.Current.IsEnabled&&!focus.Current.IsOffscreen;
        var id=focus.Current.AutomationId??"";
        var metadata=FieldMetadata(focus);
        var password=Flag(focus,AutomationElement.IsPasswordProperty);
        if(manual){
            if(!edit&&!document&&kind!=ControlType.Text)return false;
            if(!FieldPolicy.AcceptSelection(password,focused,scope.Root,id,metadata))return false;
        }else{
            if(!FieldPolicy.Accept(password,Flag(focus,ValuePattern.IsReadOnlyProperty),focused,scope.Safe,id,metadata))return false;
            bool hasValue=focus.TryGetCurrentPattern(ValuePattern.Pattern,out var p)&&p is ValuePattern value&&!value.Current.IsReadOnly;
            if(!AppCompatibility.AutoControl(app,edit,document,hasValue,scope.Document,scope.Root,id,metadata))return false;
        }
        candidate=new(app,host,provider);return true;
    }
}
