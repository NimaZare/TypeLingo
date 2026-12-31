using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TypeLingo;
public sealed record LanguagePack(string Code,long Bytes,string Digest)
{
    public string Folder=>"translate-"+Code+"-1_5";
    public string Url=>"https://argos-net.com/v1/"+Folder+".argosmodel";
    public static readonly LanguagePack Persian=new("fa_en",118419119,"ee79b584708fefff1cf61181fcb89b9c207b3bfeb2287c5610c3399dd034074c");
    public static readonly LanguagePack English=new("en_fa",124013736,"9960466e7c3ea1732ef8a2260e8f25581498e9b4c3319b442ee1ea8ba0264466");
    public static LanguagePack For(bool reverse)=>reverse?English:Persian;
}
public interface ILocalTranslation{
    bool Ready(bool reverse);
    Task<Result> Translate(string text,bool reverse,CancellationToken token);
}
public sealed class Offline : ILocalTranslation,IDisposable
{
    static readonly HttpClient web=new(){Timeout=TimeSpan.FromMinutes(10)};
    readonly string root,python,script;
    readonly SemaphoreSlim mutex=new(1);
    readonly SemaphoreSlim faJob=new(1),enJob=new(1);
    readonly Timer idleTimer;
    readonly long idleMs;
    long lastUse;
    volatile bool batterySaver;
    bool workerBatterySaver;
    public void SetBatterySaver(bool value)=>batterySaver=value;
    SemaphoreSlim Job(LanguagePack p)=>p.Code=="fa_en"?faJob:enJob;
    string Partial(LanguagePack p)=>Path.Combine(root,p.Folder+".partial");
    public long Downloaded(LanguagePack p)=>PackDownload.PartialBytes(Partial(p),p.Bytes);
    Process? worker;
    volatile bool disposed;
    public Offline(string? directory=null,string? executable=null,string? program=null,TimeSpan? idleTimeout=null){
        root=directory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TypeLingo","Models");
        python=executable??Path.Combine(AppContext.BaseDirectory,"engine","runtime","python.exe");
        script=program??Path.Combine(AppContext.BaseDirectory,"engine","worker.py");
        idleMs=Math.Max(20,(long)(idleTimeout??TimeSpan.FromMinutes(2)).TotalMilliseconds);
        // Recover a previously installed pack if the app was interrupted
        // between moving the old directory aside and promoting the new one.
        foreach(var p in new[]{LanguagePack.Persian,LanguagePack.English}){
            var target=Location(p);var backup=target+".old";
            try{if(!Directory.Exists(target)&&Directory.Exists(backup))Directory.Move(backup,target);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        int interval=(int)Math.Clamp(idleMs/4,20,5000);
        idleTimer=new Timer(_=>ReleaseIdle(),null,interval,interval);
    }
    string Location(LanguagePack p)=>Path.Combine(root,p.Folder);
    public bool Installed(LanguagePack p){
        var path=Location(p);
        var model=new FileInfo(Path.Combine(path,"model","model.bin"));
        return model.Exists&&model.Length==132573461&&File.Exists(Path.Combine(path,"model","shared_vocabulary.txt"))&&
            File.Exists(Path.Combine(path,"sentencepiece.model"))&&Marker(path,p.Digest);
    }
    static bool Marker(string path,string digest){
        try{return File.ReadAllText(Path.Combine(path,"complete"))==digest;}
        catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    public bool Ready(bool reverse)=>Installed(LanguagePack.For(reverse))&&File.Exists(python)&&File.Exists(script);
    public async Task Install(LanguagePack p,string? file,IProgress<int> progress,CancellationToken token){
        var job=Job(p);await job.WaitAsync(token).ConfigureAwait(false);
        var temp=Path.Combine(root,Guid.NewGuid().ToString("N"));
        var target=Location(p);
        bool remote=file==null;
        try{
            ObjectDisposedException.ThrowIf(disposed,this);
            Directory.CreateDirectory(root);Directory.CreateDirectory(temp);
            var archive=remote?Partial(p):Path.Combine(temp,"pack.zip");
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromMinutes(15));
            var ct=timeout.Token;
            if(remote){
                try{
                    await PackDownload.Fetch(web,new Uri(p.Url),archive,p.Bytes,progress,ct).ConfigureAwait(false);
                    await PackDownload.Verify(archive,p.Bytes,p.Digest,ct).ConfigureAwait(false);
                }catch(InvalidDataException){File.Delete(archive);throw;}
            }else{
                // Pin an imported file in staging before verifying/extracting it.
                await using(var src=File.OpenRead(file!))
                await using(var dst=File.Create(archive)){
                    if(src.Length!=p.Bytes)throw new InvalidDataException();
                    await src.CopyToAsync(dst,ct).ConfigureAwait(false);
                }
                await PackDownload.Verify(archive,p.Bytes,p.Digest,ct).ConfigureAwait(false);
            }
            var stage=Path.Combine(temp,"ready");
            Directory.CreateDirectory(Path.Combine(stage,"model"));
            progress.Report(90);
            using(var zip=ZipFile.OpenRead(archive)){
                foreach(var name in new[]{"metadata.json","README.md","sentencepiece.model","model/shared_vocabulary.txt","model/model.bin"}){
                    var item=zip.GetEntry(p.Folder+"/"+name)??throw new InvalidDataException();
                    await using var input=item.Open();
                    await using var output=File.Create(Path.Combine(stage,name));
                    await input.CopyToAsync(output,ct);
                }
            }
            await File.WriteAllTextAsync(Path.Combine(stage,"complete"),p.Digest,ct);
            progress.Report(99);
            await mutex.WaitAsync(ct);
            try{
                ObjectDisposedException.ThrowIf(disposed,this);
                Stop();
                var backup=target+".old";
                if(Directory.Exists(backup))Directory.Delete(backup,true);
                if(Directory.Exists(target))Directory.Move(target,backup);
                try{Directory.Move(stage,target);}
                catch{if(Directory.Exists(backup)&&!Directory.Exists(target))Directory.Move(backup,target);throw;}
                Cleanup(backup);
            }finally{mutex.Release();}
            if(File.Exists(Partial(p)))File.Delete(Partial(p));
            progress.Report(100);
        }finally{Cleanup(temp);job.Release();}
    }
    static void Cleanup(string dir){
        try{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public async Task Remove(LanguagePack p){
        var job=Job(p);await job.WaitAsync().ConfigureAwait(false);
        try{
            await mutex.WaitAsync().ConfigureAwait(false);
            try{Stop();var dir=Location(p);if(Directory.Exists(dir))Directory.Delete(dir,true);
                if(File.Exists(Partial(p)))File.Delete(Partial(p));}
            finally{mutex.Release();}
        }finally{job.Release();}
    }
    internal int WorkerThreadLimit{get{mutex.Wait();try{return worker is {HasExited:false}?(workerBatterySaver?2:4):0;}finally{mutex.Release();}}}
    internal bool WorkerRunning{
        get{mutex.Wait();try{return worker is {HasExited:false};}finally{mutex.Release();}}
    }
    Process Start(){
        var info=new ProcessStartInfo(python){UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8,
            WorkingDirectory=Path.GetDirectoryName(script)!};
        if(OperatingSystem.IsWindows())info.ArgumentList.Add("-I");
        var saver=batterySaver;
        info.Environment["TYPELINGO_CPU_THREADS"]=saver?"2":"4";
        workerBatterySaver=saver;
        info.ArgumentList.Add("-B");info.ArgumentList.Add("-u");info.ArgumentList.Add(script);
        var proc=Process.Start(info)??throw new InvalidOperationException();
        proc.ErrorDataReceived+=(_,_)=>{};proc.BeginErrorReadLine();
        return proc;
    }
    public async Task<Result> Translate(string text,bool reverse,CancellationToken token){
        await mutex.WaitAsync(token).ConfigureAwait(false);
        try{
            if(disposed||!Ready(reverse))throw new InvalidOperationException("Language pack required");
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(45));
            if(worker==null||worker.HasExited||workerBatterySaver!=batterySaver){Stop();worker=Start();}
            var line=JsonSerializer.Serialize(new{path=Location(LanguagePack.For(reverse)),text});
            await worker.StandardInput.WriteLineAsync(line.AsMemory(),timeout.Token).ConfigureAwait(false);
            string? data;
            do{data=await worker.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false);}
            while(data!=null&&!data.StartsWith("TL1 ",StringComparison.Ordinal));
            var value=data==null?null:JsonSerializer.Deserialize<string>(data[4..]);
            if(string.IsNullOrWhiteSpace(value))throw new InvalidOperationException();
            return new(value,"Argos • Offline");
        }catch(Exception e){
            Stop();token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Offline engine unavailable",e);
        }finally{
            lastUse=Environment.TickCount64;
            if(disposed)Stop();
            mutex.Release();
        }
    }
    void ReleaseIdle(){
        if(!mutex.Wait(0))return;
        try{if(worker!=null&&(disposed||Environment.TickCount64-lastUse>=(batterySaver?Math.Min(idleMs,60000):idleMs)))Stop();}
        finally{mutex.Release();}
    }
    void Stop(){
        try{if(worker is {HasExited:false}){worker.Kill();worker.WaitForExit(1000);}}
        catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        finally{worker?.Dispose();worker=null;}
    }
    public void Dispose(){
        disposed=true;idleTimer.Dispose();
        if(mutex.Wait(3000)){try{Stop();}finally{mutex.Release();}}
    }
}
