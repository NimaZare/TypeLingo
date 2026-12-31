using System;
namespace TypeLingo;
public static class CompactWindow
{
    public const double DefaultWidth=920,DefaultHeight=690;
    public static (double Width,double Height) Fit(double workWidth,double workHeight){
        // Keep the design's 4:3 proportions. WPF Viewbox scales all content,
        // including settings and guide, uniformly rather than clipping it.
        var w=Math.Min(DefaultWidth,Math.Min(Math.Max(1,workWidth-24),Math.Max(1,workHeight-24)*4/3));
        return (w,w*3/4);
    }
}
