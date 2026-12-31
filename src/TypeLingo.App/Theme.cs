using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
namespace TypeLingo;

public partial class MainWindow
{
    Button DelayAnchor=null!,ModeAnchor=null!;
    void PowerIcon(int x,int y,int size,string color)
    {
        var icon=new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M 12,1 L 12,11 M 6,4 A 10,10 0 1 0 18,4"),
            Stroke=Ink(color),StrokeThickness=size*.105,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Stretch=Stretch.Uniform,IsHitTestVisible=false};
        Put(icon,x,y,size,size);
    }
    Button Choice(string caption,bool selected=false)
    {
        return new Button{
            Style=(Style)FindResource(typeof(Button)),Content=caption,
            Height=39,Margin=new Thickness(3),FontSize=16,
            Background=selected?Fade("245B94","413D92"):Ink("253961"),
            BorderBrush=Ink(selected?"66CCFF":"435D8B"),
            Foreground=Ink(selected?"BDF6FF":"F5FAFF")};
    }
    Border Frame(UIElement child)=>new(){
        CornerRadius=new CornerRadius(16),Padding=new Thickness(7),
        Background=Fade("203961","101936"),BorderThickness=new Thickness(1),
        BorderBrush=Ink("779CDC"),Child=child};
    void Options(Button anchor,IEnumerable<(string name,bool selected,Action action)> items)
    {
        var stack=new StackPanel();
        var scroll=new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=270};
        var zoom=Math.Clamp(ActualWidth/1120d,.1,1d);
        var popupFrame=Frame(scroll);
        popupFrame.Width=anchor.ActualWidth;
        popupFrame.LayoutTransform=new ScaleTransform(zoom,zoom);
        var popup=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,VerticalOffset=4,
            Width=anchor.ActualWidth*zoom,AllowsTransparency=true,StaysOpen=false,PopupAnimation=PopupAnimation.Fade,
            Child=popupFrame};
        System.Windows.Documents.TextElement.SetFontFamily(stack,FontFamily);
        var choices=new List<Button>();
        int index=0;
        foreach(var entry in items){
            var b=Choice(entry.name,entry.selected);
            // Narrow custom-hotkey pickers need room for multi-modifier labels.
            if(anchor.ActualWidth<190&&entry.name.Length>18){
                b.Content=new TextBlock{Text=entry.name,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,
                    MaxWidth=Math.Max(50,anchor.ActualWidth-18),FontSize=13,FlowDirection=FlowDirection.LeftToRight};
                b.Height=double.NaN;b.MinHeight=39;b.ToolTip=entry.name;
            }
            if(entry.selected)index=choices.Count;
            b.Click+=(_,_)=>{popup.IsOpen=false;entry.action();};
            choices.Add(b);
            stack.Children.Add(b);
        }
        void Move(int n){
            index=Math.Clamp(n,0,choices.Count-1);
            choices[index].Focus();choices[index].BringIntoView();
        }
        stack.PreviewKeyDown+=(_,e)=>{
            switch(e.Key){
                case Key.Escape:popup.IsOpen=false;anchor.Focus();break;
                case Key.Up:Move(index-1);break;
                case Key.Down:Move(index+1);break;
                case Key.Home:Move(0);break;
                case Key.End:Move(choices.Count-1);break;
                default:return;
            }
            e.Handled=true;
        };
        popup.Opened+=(_,_)=>Move(index);
        popup.IsOpen=true;
    }
    // Every content page occupies the same bounded pane within the main window.
    // A lifetime is separate from the visual tree so navigation cancels pending work.
    sealed class SectionSession(Action close){
        public event EventHandler? Closed;
        public event RoutedEventHandler? Loaded;
        public ScrollViewer Scroll {get;set;}=null!;
        public void Close()=>close();
        public void OnClosed()=>Closed?.Invoke(this,EventArgs.Empty);
        public void OnLoaded(RoutedEventArgs e)=>Loaded?.Invoke(this,e);
    }
    SectionSession? section;
    string ActiveSection {get;set;}="home";
    void CloseSection(bool render=true){
        var old=section;section=null;ActiveSection="home";
        SectionHost.Visibility=Visibility.Collapsed;SectionHost.Child=null;
        old?.OnClosed();
        if(render&&!quitting)RenderHome();
    }
    void Dialog(string title,Action<StackPanel,SectionSession> body,string id="info")
    {
        CloseSection(false);
        var panel=new StackPanel{Margin=new Thickness(8,4,8,12),FlowDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft};
        var outer=new Grid();
        outer.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        outer.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        var header=new Grid{Margin=new Thickness(8,0,8,8)};
        if(id=="guide")header.FlowDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft;
        var caption=new TextBlock{Text=title,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=22,FontWeight=FontWeights.Bold,Margin=new Thickness(50,0,50,0)};
        if(id=="guide"){caption.FlowDirection=header.FlowDirection;caption.TextAlignment=TextAlignment.Left;}
        header.Children.Add(caption);
        var cross=Choice("×");cross.Width=40;cross.Height=36;cross.HorizontalAlignment=HorizontalAlignment.Right;
        System.Windows.Automation.AutomationProperties.SetName(cross,L("بازگشت به خانه","Back to home"));
        header.Children.Add(cross);outer.Children.Add(header);
        var scroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            PanningMode=PanningMode.VerticalOnly,CanContentScroll=false};
        if(id=="guide")scroll.FlowDirection=header.FlowDirection;
        Grid.SetRow(scroll,1);outer.Children.Add(scroll);
        SectionSession? current=null;
        current=new SectionSession(()=>{if(ReferenceEquals(current,section))CloseSection();}){Scroll=scroll};
        cross.Click+=(_,_)=>current.Close();
        section=current;ActiveSection=id;
        body(panel,current);
        panel.Loaded+=(_,e)=>{if(ReferenceEquals(current,section)){cross.Focus();current.OnLoaded(e);}};
        RenderHome();
        SectionHost.Child=outer;SectionHost.Visibility=Visibility.Visible;
        cross.Focus();
    }
    TextBlock Paragraph(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,
        TextAlignment=TextAlignment.Center,FontSize=17,Margin=new Thickness(6,9,6,9),
        Foreground=Ink("E3F0FF"),FlowDirection=english?FlowDirection.LeftToRight:FlowDirection.RightToLeft};
    void About()=>Dialog(L("دربارهٔ برنامه","About TypeLingo"),(panel,dialog)=>{
        /* shared section header provides close and navigation */
        var banner=ImageAsset("banner");
        var brand=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,FlowDirection=FlowDirection.LeftToRight};
        brand.Children.Add(new Image{Source=new CroppedBitmap(banner,new Int32Rect(180,26,122,100)),
            Width=98,Height=80,Margin=new Thickness(0,0,12,0)});
        var wordmark=new TextBlock{FontFamily=new FontFamily("Segoe UI"),FontSize=49,
            FontWeight=FontWeights.Bold,FontStyle=FontStyles.Italic,VerticalAlignment=VerticalAlignment.Center,
            Padding=new Thickness(0,0,7,0),Foreground=TextInk};
        wordmark.Inlines.Add(new System.Windows.Documents.Run("Type"));
        wordmark.Inlines.Add(new System.Windows.Documents.Run("Lingo"){Foreground=Fade("77C9FF","DB92FF",0)});
        brand.Children.Add(wordmark);
        var header=new StackPanel();
        header.Children.Add(brand);
        header.Children.Add(new TextBlock{Text="Think in your language. Type in any language.",
            TextAlignment=TextAlignment.Center,FontFamily=new FontFamily("Segoe UI"),FontStyle=FontStyles.Italic,
            FontSize=20,Foreground=TextInk,Margin=new Thickness(0,8,0,0),FlowDirection=FlowDirection.LeftToRight});
        panel.Children.Add(new Border{Child=header,CornerRadius=new CornerRadius(14),Padding=new Thickness(4,14,4,15),
            Background=Fade("101F45","242469"),Margin=new Thickness(0,0,0,5)});
        foreach(var line in new[]{"TypeLingo  •  v"+ProductVersion,L("توسعه‌دهنده","Developer")+"  •  Nima Zare"}){
            var text=Paragraph(line);text.FontSize=18;text.Foreground=TextInk;
            panel.Children.Add(text);
        }
        const string website="https://nimazare.ir";
        var link=Choice("nimazare.ir  ↗",true);
        link.FontSize=18;link.Foreground=TextInk;link.Cursor=Cursors.Hand;link.ToolTip=website;
        link.Click+=(_,_)=>{
            try { Process.Start(new ProcessStartInfo(website){UseShellExecute=true}); }
            catch(System.ComponentModel.Win32Exception){link.Content=website;}
        };
        panel.Children.Add(link);
        var license=Paragraph(L("مجوز MIT • استفاده، تغییر و بازنشر آزاد با حفظ اعلان حق نشر و متن مجوز.","MIT license • Free to use, modify and redistribute with the copyright and license notice."));
        license.FontSize=15;license.TextWrapping=TextWrapping.NoWrap;
        panel.Children.Add(license);
        panel.Children.Add(Section(L("سیستم‌عامل‌ها","Platforms")));
        var platforms=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(0,4,0,0),FlowDirection=FlowDirection.LeftToRight};
        void Platform(string asset,string title,bool available,bool preview=false){
            var card=new StackPanel{Margin=new Thickness(10,12,10,12)};
            card.Children.Add(new Image{Source=ImageAsset(asset),Width=76,Height=76,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,10)});
            var name=Paragraph(title);name.FontWeight=FontWeights.Bold;name.FontSize=18;name.FlowDirection=FlowDirection.LeftToRight;card.Children.Add(name);
            var status=Paragraph(preview?L("پشتیبانی آزمایشی","Preview support"):available?L("پشتیبانی می‌شود","Supported"):L("به‌زودی","Coming soon"));
            status.FontSize=15;status.Foreground=Ink(preview?"FFD680":available?"65F6AB":"B4D7FF");card.Children.Add(status);
            var frame=Frame(card);frame.Margin=new Thickness(5);platforms.Children.Add(frame);
        }
        Platform("windows","Windows 10 & 11 • x64",true);
        Platform("linux","Linux • x64",true,true);
        Platform("macos","macOS",false);
        panel.Children.Add(platforms);
    },"about");
    protected override void OnPreviewKeyDown(KeyEventArgs e){
        if(e.Key==Key.Escape&&section!=null&&!e.Handled){CloseSection();e.Handled=true;}
        base.OnPreviewKeyDown(e);
    }
    void Info(string text)=>Dialog("TypeLingo",(panel,dialog)=>panel.Children.Add(Paragraph(text)));
    void Updates()=>Dialog(L("به‌روزرسانی","Updates"),(panel,dialog)=>{
        panel.Children.Add(Section(L("نسخه نصب‌شده","Installed version")));
        panel.Children.Add(Paragraph("TypeLingo v"+ProductVersion+" • x64"));
        ReleaseControls(panel,dialog);
    },"update");
}
