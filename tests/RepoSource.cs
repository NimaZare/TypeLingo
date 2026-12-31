using System;
using System.IO;
using System.Linq;
static class RepoSource
{
    public static string Root{
        get{
            for(var dir=new DirectoryInfo(Environment.CurrentDirectory);dir!=null;dir=dir.Parent)
                if(File.Exists(Path.Combine(dir.FullName,"src","TypeLingo.App","TypeLingo.csproj")))return dir.FullName;
            for(var dir=new DirectoryInfo(AppContext.BaseDirectory);dir!=null;dir=dir.Parent)
                if(File.Exists(Path.Combine(dir.FullName,"src","TypeLingo.App","TypeLingo.csproj")))return dir.FullName;
            throw new InvalidOperationException("Run tests from the TypeLingo repository.");
        }
    }
    static string Resolve(string path){
        if(path.StartsWith("Assets/",StringComparison.Ordinal))return Path.Combine(Root,"src","TypeLingo.App",path);
        var exact=Path.Combine(Root,path);if(File.Exists(exact))return exact;
        return Directory.EnumerateDirectories(Path.Combine(Root,"src"),"TypeLingo.*")
            .Select(d=>Path.Combine(d,path)).Single(File.Exists);
    }
    public static string Read(string path)=>File.ReadAllText(Resolve(path));
    public static bool Exists(string path)=>File.Exists(Resolve(path));
}
