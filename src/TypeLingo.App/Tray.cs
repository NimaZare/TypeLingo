using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

namespace TypeLingo;
public partial class MainWindow
{
    Window? flyout;
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    void ShowTray(){
        flyout?.Close();
        if(!IsEnabled)return;
        var point=Forms.Cursor.Position;
        var work=Forms.Screen.FromPoint(point).WorkingArea;
        var stack=new StackPanel();
        var scroll=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var shell=Frame(scroll);
        shell.Background=light?Fade("203961","101936",70):new LinearGradientBrush(new GradientStopCollection{
            new(Color.FromArgb(246,46,78,132),0),new(Color.FromArgb(244,19,37,76),.45),
            new(Color.FromArgb(247,32,32,79),1)},70);
        shell.BorderBrush=Fade("94DDFF","9986FF");
        shell.BorderThickness=new Thickness(1.5);
        var w=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,
            AllowsTransparency=true,Background=Brushes.Transparent,Content=shell,Width=238,SizeToContent=SizeToContent.Height,
            FontFamily=FontFamily,WindowStartupLocation=WindowStartupLocation.Manual};
        flyout=w;
        void Place(){
            var dpi=VisualTreeHelper.GetDpi(w);
            w.MaxHeight=Math.Max(80,(work.Height-12)/dpi.DpiScaleY);
            int width=(int)Math.Ceiling(w.ActualWidth*dpi.DpiScaleX);
            int height=(int)Math.Ceiling(w.ActualHeight*dpi.DpiScaleY);
            int x=Math.Max(work.Left,Math.Min(point.X-width/2,work.Right-width));
            int y=point.Y-height>=work.Top?point.Y-height:Math.Min(point.Y,work.Bottom-height);
            SetWindowPos(new WindowInteropHelper(w).Handle,IntPtr.Zero,x,Math.Max(y,work.Top),0,0,0x15);
        }
        void Item(string text,string path,string color,Action run,bool selected=false,bool keep=false){
            var row=new Grid{Width=198};
            var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Width=18,Height=18,Stroke=Ink(color),
                StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                Stretch=Stretch.Uniform,HorizontalAlignment=english?HorizontalAlignment.Left:HorizontalAlignment.Right};
            row.Children.Add(icon);
            row.Children.Add(new TextBlock{Text=text,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                FlowDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft,Foreground=TextInk});
            var b=Choice("",selected);b.Content=row;b.Height=31;b.FontSize=15;b.Margin=new Thickness(2);
            if(!selected){b.Background=Ink("253C6DA8");b.BorderBrush=Ink("355F88CF");}
            System.Windows.Automation.AutomationProperties.SetName(b,text);
            b.Click+=(_,_)=>{if(!keep)w.Close();run();};
            stack.Children.Add(b);
        }
        const string lightning="M14,1 L4,14 H10 L8,23 L20,9 H13 Z";
        const string power="M12,1 V11 M6,4 A10,10 0 1 0 18,4";
        bool sub=false;
        void Modes(){
            sub=true;stack.Children.Clear();
            Item(L("بازگشت","Back"),"M10,4 L2,12 10,20 M2,12 H22","9ECEFF",Main,false,true);
            Item(L("خودکار","Automatic"),lightning,"FFDF54",()=>ChooseMode(Mode.Auto),vm.Selected==Mode.Auto);
            Item(L("آنلاین","Online"),"M2,9 Q12,-1 22,9 M6,14 Q12,8 18,14 M10,19 Q12,17 14,19","65F6AB",()=>ChooseMode(Mode.Online),vm.Selected==Mode.Online);
            Item(L("آفلاین","Offline"),"M4,4 H20 V16 H4 Z M1,20 H23","65C8FF",()=>ChooseMode(Mode.Offline),vm.Selected==Mode.Offline);
            stack.Children[0].Focus();
        }
        void Main(){
            sub=false;stack.Children.Clear();
            Item(vm.Enabled?L("غیرفعال کردن","Disable"):L("فعال کردن","Enable"),power,vm.Enabled?"FF8995":"65F6AB",ToggleTranslation);
            Item(L("جابه‌جایی زبان‌ها","Swap languages"),"M2,7 H22 L17,2 M22,17 H2 L7,22","78DCF9",vm.Swap);
            Item(L("حالت ترجمه","Translation mode"),lightning,"FFDF54",Modes,false,true);
            Item(L("خروج","Exit"),"M10,2 H2 V22 H10 M9,12 H22 M17,7 L22,12 17,17","FF8599",()=>{quitting=true;Close();});
        }
        w.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){if(sub){Main();stack.Children[0].Focus();}else w.Close();e.Handled=true;}
            if(e.Key==Key.Down||e.Key==Key.Up){w.MoveFocus(new TraversalRequest(e.Key==Key.Down?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));e.Handled=true;}
        };
        Main();
        w.SizeChanged+=(_,_)=>{if(w.IsVisible)Place();};
        w.Loaded+=(_,_)=>{Place();SetForegroundWindow(new WindowInteropHelper(w).Handle);w.Activate();};
        bool closing=false;
        w.Closing+=(_,_)=>closing=true;
        w.Deactivated+=(_,_)=>{if(!closing&&w.IsVisible)w.Close();};
        w.Closed+=(_,_)=>{if(flyout==w)flyout=null;};
        w.Show();
    }
}
