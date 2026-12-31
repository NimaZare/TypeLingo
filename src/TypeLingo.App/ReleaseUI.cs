using System;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
namespace TypeLingo;
public partial class MainWindow
{
    static readonly Uri? repository=ReadRepository();
    static string ProductVersion => typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    static Uri? ReadRepository(){
        var value=typeof(MainWindow).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a=>a.Key=="TypeLingoRepository")?.Value;
        if(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="github.com"||
            uri.Query.Length!=0||uri.Fragment.Length!=0||uri.UserInfo.Length!=0||uri.Port!=443)return null;
        var parts=uri.AbsolutePath.Trim('/').Split('/');
        return parts.Length==2&&parts.All(p=>p.Length>0&&p.All(c=>char.IsAsciiLetterOrDigit(c)||c is '-' or '_' or '.'))?uri:null;
    }
    void OpenRepository(){
        if(repository==null){Info(L("این نسخه آزمایشی محلی است؛ نشانی مخزن در ساخت GitHub Actions به‌صورت خودکار تنظیم می‌شود.",
            "This is a local preview; the repository URL is assigned automatically by the GitHub Actions build."));return;}
        OpenReleasePage(repository);
    }
    void OpenReleasePage(Uri uri){
        try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
        catch(System.ComponentModel.Win32Exception){Info(uri.AbsoluteUri);}
    }
    void ReleaseControls(StackPanel panel,SectionSession dialog){
        if(repository==null){
            panel.Children.Add(Paragraph(L("این نسخه آزمایشی محلی است. در نسخه ساخته‌شده با GitHub Actions، مخزن و صفحه انتشار رسمی به‌صورت خودکار فعال می‌شوند.",
                "Local preview. GitHub Actions builds automatically connect the repository and official releases page.")));return;
        }
        panel.Children.Add(Paragraph(L("نسخه‌های رسمی از GitHub Actions ساخته می‌شوند. پس از نصب نسخه جدید، تنظیمات و بسته‌های زبان حفظ می‌شوند. بررسی نسخه تنها با درخواست شما به GitHub متصل می‌شود.",
            "Official releases are built on GitHub Actions. Upgrades preserve settings and language packs. The version check contacts GitHub only when requested.")));
        var check=Choice(L("بررسی نسخه جدید","Check for updates"),true);
        var releases=Choice(L("باز کردن صفحه انتشار رسمی","Open official releases"));
        var status=Paragraph("");panel.Children.Add(check);panel.Children.Add(releases);panel.Children.Add(status);
        var official=new Uri(repository.AbsoluteUri.TrimEnd('/')+"/releases");
        releases.Click+=(_,_)=>OpenReleasePage(official);
        CancellationTokenSource? request=null;bool closed=false;
        check.Click+=async (_,_)=>{
            if(request!=null||closed)return;
            using var token=new CancellationTokenSource(TimeSpan.FromSeconds(12));request=token;check.IsEnabled=false;
            status.Text=L("در حال بررسی…","Checking…");
            try{
                using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){MaxResponseContentBufferSize=1024*1024};
                http.DefaultRequestHeaders.UserAgent.ParseAdd("TypeLingo/"+ProductVersion);
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                string endpoint="https://api.github.com/repos/"+repository.AbsolutePath.Trim('/')+"/releases?per_page=20";
                using var result=await http.GetAsync(endpoint,token.Token);result.EnsureSuccessStatusCode();
                if(result.Content.Headers.ContentLength>1024*1024)throw new InvalidOperationException();
                using var document=JsonDocument.Parse(await result.Content.ReadAsByteArrayAsync(token.Token));
                Version? latest=null;string? tag=null;
                foreach(var entry in document.RootElement.EnumerateArray()){
                    if(entry.GetProperty("draft").GetBoolean()||entry.GetProperty("prerelease").GetBoolean())continue;
                    string? name=entry.GetProperty("tag_name").GetString();
                    if(name==null||!name.StartsWith("v")||!Version.TryParse(name[1..],out var version)||version.Build<0)continue;
                    if(latest==null||version>latest){latest=version;tag=name;}
                }
                if(closed)return;
                var current=typeof(MainWindow).Assembly.GetName().Version??new Version(1,0,0);
                var installed=new Version(current.Major,current.Minor,Math.Max(0,current.Build));
                status.Text=latest==null?L("هنوز انتشار رسمی وجود ندارد.","No official release yet."):
                    latest>installed?L("نسخه جدید موجود است: "+tag,"New version available: "+tag):L("نسخه شما به‌روز است.","Your version is up to date.");
            }catch(Exception){if(!closed)status.Text=L("بررسی نسخه ممکن نشد؛ صفحه رسمی را باز کنید.","Could not check; open the official page.");}
            finally{request=null;if(!closed)check.IsEnabled=true;}
        };
        dialog.Closed+=(_,_)=>{closed=true;request?.Cancel();};
    }
}
