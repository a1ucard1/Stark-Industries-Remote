using System;
using System.IO;
using System.Reflection;
using System.Net;
using System.Security.Cryptography;
using System.Drawing;

static class CompatibilityTests {
    const BindingFlags Methods=BindingFlags.NonPublic|BindingFlags.Static;
    static object Call(Type t,string name,params object[] args) {
        return t.GetMethod(name,Methods).Invoke(null,args);
    }
    static void Check(bool ok,string reason) {
        if(!ok) throw new Exception(reason);
    }
    static string ValueOf(object asset,string key) {
        return (string)asset.GetType().GetProperty(key).GetValue(asset,null);
    }
    static string Metadata(string name,string sha){
        return "{\"name\":\""+name+"\",\"browser_download_url\":\"https://github.com/rustdesk/rustdesk/releases/download/1.5.5/"+name+"\",\"digest\":\"sha256:"+sha.ToLowerInvariant()+"\"}";
    }

    static void Validate(Type t,object asset,bool x86) {
        string filename=ValueOf(asset,"name");
        Check(filename.EndsWith(x86?"-x86-sciter.exe":"-x86_64.msi"),"Wrong package "+filename);
        var path = Path.GetFullPath(Guid.NewGuid().ToString("N")+Path.GetExtension(filename));
        try {
            Call(t,"Package",asset,path);
            using(var f=File.OpenRead(path)) {
                Call(t,"CheckPackage",asset,path,f);
                f.Position=0;
                if(x86) {
                    var r = new BinaryReader(f);
                    Check(r.ReadUInt16()==0x5a4d,"EXE signature");
                    f.Position=60;f.Position=r.ReadUInt32();
                    Check(r.ReadUInt32()==0x4550 && r.ReadUInt16()==0x14c,"Expected i386 PE");
                }
            }
            Console.WriteLine("Validated "+filename+" in "+(IntPtr.Size*8)+"-bit CLR");
        } finally {File.Delete(path);}
    }

    static void CheckStage(Type t) {
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"StarkTest-"+Guid.NewGuid().ToString("N"))).FullName;
        string payload=Path.Combine(dir,"rustdesk-x86-sciter.exe");
        string marker=Path.Combine(dir,"other.txt");
        try {
            var start=(System.Diagnostics.ProcessStartInfo)Call(t,"StartInfo",payload,"--silent-install");
            Check(start.WorkingDirectory==Environment.SystemDirectory,"Process must not retain the staging directory");
            File.WriteAllText(payload,"test");
            using(var locked=File.Open(payload,FileMode.Open,FileAccess.Read,FileShare.None)) {
                Check(!(bool)Call(t,"CleanStage",payload,dir),"Locked file must not report successful cleanup");
            }
            File.WriteAllText(marker,"keep");
            Check(!(bool)Call(t,"CleanStage",payload,dir) && File.Exists(marker),"Remove no unrelated files");
            File.Delete(marker);
            Check((bool)Call(t,"CleanStage",payload,dir) && !Directory.Exists(dir),"Cleanup after lock is released");
            Check((bool)Call(t,"CleanStage",payload,dir),"Cleanup is idempotent");
            Console.WriteLine("Passed working directory, locked payload and safe cleanup checks");
        } finally {
            if(Directory.Exists(dir)) {File.Delete(payload);File.Delete(marker);Directory.Delete(dir);}
        }
    }

    static void CheckLauncher(Type setup) {
        Type launcher;
        using(var s=setup.Assembly.GetManifestResourceStream("StarkRemote.exe"))
        using(var bytes=new MemoryStream()) {
            s.CopyTo(bytes);
            launcher=Assembly.Load(bytes.ToArray()).GetType("Launcher",true);
        }
        var primary=new Rectangle(0,0,1023,728);
        var left=new Rectangle(-1280,-120,1280,920);
        var saved=new Rectangle(880,1026,800,600);
        var visible=new Rectangle(110,64,800,600);
        var other=new Rectangle(-1100,10,800,600);
        var both=new[]{primary,left};
        Check((Rectangle)Call(launcher,"Placement",saved,both,primary)==new Rectangle(111,64,800,600),"Off-screen Sciter position");
        Check((Rectangle)Call(launcher,"Placement",visible,both,primary)==visible,"Preserve visible position");
        Check((Rectangle)Call(launcher,"Placement",other,both,primary)==other,"Keep second display");
        Check((Rectangle)Call(launcher,"Placement",other,new[]{primary},primary)==new Rectangle(111,64,800,600),"Unplugged display");
        Check((Rectangle)Call(launcher,"Placement",new Rectangle(0,-95,1200,900),both,primary)==primary,"Hidden title and oversized window");
        Check(((Rectangle)Call(launcher,"Placement",new Rectangle(1000,90,800,600),both,primary)).Left==111,"Thin sliver visible");
        Console.WriteLine("Passed six launcher placement tests using the embedded executable");
    }

    static void CheckDesktop(Type t) {
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"StarkLinks-"+Guid.NewGuid().ToString("N"))).FullName;
        string stock=Path.Combine(dir,"RustDesk.lnk"), branded=Path.Combine(dir,"Stark Remote.lnk");
        string target=Path.GetFullPath("StarkRemote.exe"), client=Path.GetFullPath("client-x86.exe");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        try {
            dynamic original=shell.CreateShortcut(stock);
            original.TargetPath=client;original.Save();
            try {Call(t,"FinishDesktop",branded,target,stock,client,false);throw new Exception("Missing branded link accepted");}
            catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;}
            Check(File.Exists(stock),"Keep original when branded link is missing");
            dynamic link=shell.CreateShortcut(branded);
            link.TargetPath=target;link.Save();
            Call(t,"FinishDesktop",branded,target,stock,client,true);
            Check(File.Exists(stock),"Preserve a pre-existing link");
            Call(t,"FinishDesktop",branded,target,stock,target,false);
            Check(File.Exists(stock),"Preserve a different target");
            original.Arguments="--custom";original.Save();
            Call(t,"FinishDesktop",branded,target,stock,client,false);
            Check(File.Exists(stock),"Preserve customized arguments");
            original.Arguments="";original.Save();
            Call(t,"FinishDesktop",branded,target,stock,client,false);
            Call(t,"FinishDesktop",branded,target,stock,client,false);
            Check(!File.Exists(stock)&&File.Exists(branded),"Keep just the branded desktop link");
            Console.WriteLine("Passed single desktop shortcut, missing link, and preservation tests");
        } finally {File.Delete(stock);File.Delete(branded);Directory.Delete(dir);}
    }

    public static void Run(Type t,bool online) {
        CheckDesktop(t);
        CheckLauncher(t);
        CheckStage(t);
        var win7=new Version(6,1,7601);
        var win10=new Version(10,0,19045);
        Check(!(bool)Call(t,"IsSupported",new Version(6,1,7600)),"Windows 7 RTM");
        Check((bool)Call(t,"IsSupported",win7),"Windows 7 SP1");
        foreach(bool is64 in new[]{true,false}){
            Check((bool)Call(t,"NeedsX86",win7,is64),"Win7 must use Sciter");
            Check((bool)Call(t,"NeedsX86",win10,is64)==!is64,"Win10 wrong architecture");
        }
        Check(!(bool)Call(t,"NeedsX86",new Version(10,0,26100),true),"Win11 x64");
        var x86Asset=Call(t,"Windows7Package");
        string legacy=t.GetField("LegacyHash",Methods).GetRawConstantValue().ToString();
        string msi=t.GetField("Hash",Methods).GetRawConstantValue().ToString();
        string x86=Metadata("rustdesk-1.5.5-x86-sciter.exe",legacy);
        string x64=Metadata("rustdesk-1.5.5-x86_64.msi",msi);
        string json="{\"tag_name\":\"1.5.5\",\"assets\":["+x64+","+x86+"]}";
        Validate(t,x86Asset,true);
        Validate(t,Call(t,"SelectAsset",json,false),false);
        Check(ValueOf(Call(t,"SelectAsset",json,true),"name")==ValueOf(x86Asset,"name"),"x86 selector");
        foreach(var bad in new[]{json.Replace("github.com","example.invalid"),json.Replace(","+x86,""),json.Replace("sha256:",""),json.Replace("\"tag_name\"","\"prerelease\":true,\"tag_name\"")}){
            try {Call(t,"SelectAsset",bad,true);throw new Exception("Invalid release accepted");}
            catch(TargetInvocationException) {}
        }
        int tries=0;
        Call(t,"WaitForClient",(Func<bool>)(()=>++tries==2),2500);
        Check(tries==2,"Must wait for the service");
        try {Call(t,"WaitForClient",(Func<bool>)(()=>false),0);throw new Exception("Missing service accepted");}
        catch(TargetInvocationException ex){if(!(ex.InnerException is TimeoutException))throw;}
        var trust=t.Assembly.GetType("PackageTrust").GetMethod("Verify",Methods);
        try {trust.Invoke(null,new object[]{Assembly.GetExecutingAssembly().Location});throw new Exception("Unsigned package accepted");}
        catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
        Console.WriteLine("OS and architecture routing, service wait and package rejection passed");
        if(online) {
            using(var c=(WebClient)Call(t,"Client")) {
                var response=c.DownloadString(t.GetField("Api",Methods).GetRawConstantValue().ToString());
                foreach(bool x in new[]{true,false})Validate(t,Call(t,"SelectAsset",response,x),x);
            }
        }
    }
}
