using System;
using System.IO;
using TypeLingo;
static class PackagingTests
{
    public static void Run(Action<bool> check){
        var standard=CompactWindow.Fit(1920,1040);
        check(standard.Width==920&&standard.Height==690);
        var small=CompactWindow.Fit(800,600);
        check(small.Width<=776&&small.Height<=576&&Math.Abs(small.Width/small.Height-4d/3)<.001);
        var tiny=CompactWindow.Fit(640,360);check(tiny.Height<=336&&tiny.Width<=616);
        var home=RepoSource.Read("MainWindow.xaml.cs");var xaml=RepoSource.Read("MainWindow.xaml");
        var guide=RepoSource.Read("GuideUI.cs");var setup=RepoSource.Read("installer/TypeLingo.iss");
        var release=RepoSource.Read(".github/workflows/release.yml");var ci=RepoSource.Read(".github/workflows/ci.yml");
        var script=RepoSource.Read("build/release.ps1");var engine=RepoSource.Read("engine/prepare.py");
        check(xaml.Contains("Width=\"920\" Height=\"690\" ResizeMode=\"CanMinimize\"")&&xaml.Contains("ResizeBorderThickness=\"0\""));
        check(!home.Contains("void Maximize(")&&!home.Contains("\"□\",Maximize")&&home.Contains("e.ClickCount==1"));
        check(home.Contains("0xF030")&&home.Contains("WindowState==WindowState.Maximized"));
        check(guide.Contains("Grid.SetColumn(icon,0)")&&guide.Contains("Grid.SetColumn(text,1)")&&guide.Contains("FlowDirection=guideDirection"));
        check(setup.Contains("PrivilegesRequired=lowest")&&setup.Contains("ArchitecturesAllowed=x64os")&&setup.Contains("DefaultDirName={localappdata}\\Programs\\TypeLingo"));
        check(setup.Contains("TypeLingo.Shutdown")&&setup.Contains("CheckForMutexes(InstanceName)")&&setup.Contains("RestartApplications=no"));
        check(setup.Contains("PriorStartup")&&setup.Contains("FreshInstall()")&&setup.Contains("not UninstallSilent")&&setup.Contains("MB_DEFBUTTON2"));
        check(RepoSource.Read("App.xaml.cs").Contains("Local\\TypeLingo.Shutdown")&&home.Contains("internal void RequestExit()"));
        check(ci.Contains("pull_request:")&&!ci.Contains("contents: write")&&!ci.Contains("gh release create"));
        check(release.Contains("tags: ['v*']")&&release.Contains("contents: write")&&release.Contains("attestations: write")&&release.Contains("--verify-tag"));
        check(release.Contains("actions/attest@")&&release.Contains("github.event.repository.private == false"));
        check(release.Contains("build/verify-release.ps1")&&release.Contains("needs: [build, build-linux]"));
        check(script.Contains("git archive")&&script.Contains("TypeLingo-$version-Portable-x64.zip")&&script.Contains("SHA256SUMS.txt")&&script.Contains("installer-smoke.ps1"));
        check(script.Contains("git rev-list")&&script.Contains("TYPELINGO_MODELS")&&script.Contains("dotnet run --project tests/Tests.csproj"));
        check(engine.Contains("Hash mismatch")&&engine.Contains("files.keys() != lock.keys()")&&engine.Contains("stage.rename(target)"));
        check(RepoSource.Read("build/install-inno.ps1").Contains("Get-AuthenticodeSignature")&&RepoSource.Read("build/install-inno.ps1").Contains("a549929319f9120716677c685535ca4671e4b937b5fdc87e2585f32d8eb30e8c"));
        check(RepoSource.Read("README.md").Contains("GitHub Actions")&&RepoSource.Read("README.fa.md").Contains("TypeLingo"));
        check(RepoSource.Read("src/TypeLingo.App/TypeLingo.csproj").Contains("<Version>1.0.0</Version>")&&RepoSource.Read("src/TypeLingo.App/TypeLingo.csproj").Contains("TypeLingoRepository"));
        check(RepoSource.Read("ReleaseUI.cs").Contains("api.github.com/repos/")&&RepoSource.Read("ReleaseUI.cs").Contains("MaxResponseContentBufferSize"));
        check(File.Exists(Path.Combine(RepoSource.Root,"assets/screenshots/typelingo-windows-en.png")));
        check(File.Exists(Path.Combine(RepoSource.Root,"assets/screenshots/typelingo-windows-fa.png")));
        check(File.Exists(Path.Combine(RepoSource.Root,"assets/screenshots/typelingo-hero-en.png")));
        check(File.Exists(Path.Combine(RepoSource.Root,"assets/screenshots/typelingo-hero-fa.png")));
        check(ci.Contains("verify-linux:")&&ci.Contains("build/linux-ci.sh --preview"));
        check(release.Contains("build-linux:")&&release.Contains("typelingo-release-linux")&&release.Contains("assemble-release.ps1"));
        var verify=RepoSource.Read("build/verify-release.ps1");
        foreach(var extension in new[]{"-Linux-amd64.deb","-Linux-x86_64.rpm","-Linux-x64.tar.gz"})check(verify.Contains(extension));
        var linux=RepoSource.Read("build/linux-ci.sh");
        check(linux.Contains("--smoke-test")&&linux.Contains("--mode offline")&&linux.Contains("sha256sum --strict -c"));
        check(RepoSource.Read("ReleaseUI.cs").Contains("ProductVersion")&&RepoSource.Read("ReleaseUI.cs").Contains("GetProperty(\"prerelease\")"));
        check(RepoSource.Read("Theme.cs").Contains("ProductVersion"));
    }
}
