using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Diagnostics;

using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using Microsoft.Win32;
[assembly:AssemblyCompany("Stark Industries")]
[assembly:AssemblyTitle("Stark Remote Setup")]
[assembly:AssemblyProduct("Stark Remote")]
[assembly:AssemblyVersion("2.2.2.3")]
partial class Setup:Form {
 const string Host="stark-indu.dynv6.net", Key="GBC2koNarZiO5SJkNxVkoGfaOokicqEWF+9CSHFcYWw=";
 const string Hash="CE62A2B8A9071C295EB7A8661854005CAECA502A27D99FEE377EBC5E775EFA8B";
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 static string App { get { return RustDeskAt(UseX86); } }
 static string Folder=Path.Combine(PF,"Stark Remote");
 static string Link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),"Stark Remote.lnk");
 static string StockLink=Path.Combine(Path.GetDirectoryName(Link),"RustDesk.lnk");
 static string[,] Settings={{"custom-rendezvous-server",Host+":21116"},{"relay-server",Host+":21117"},{"key",Key},{"api-server","https://"+Host},{"allow-insecure-tls-fallback","N"},{"websocket-port","443"},{"allow-websocket","Y"}};
 static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static void Verify(Stream s){using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(s)).Replace("-","")!=Hash)throw new Exception("Damaged RustDesk package.");}
 static void Extract(string name,string path){using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))using(var s=Resource(name))s.CopyTo(f);}
 static void Fresh(){
 CheckWindows();
 // Sciter always copies RustDesk.lnk with overwrite enabled. Protect a pre-existing link.
 if(UseX86 && (File.Exists(StockLink)||Directory.Exists(StockLink)))throw new ExistingClientException();
   if(File.Exists(RustDeskAt(true))||File.Exists(RustDeskAt(false))||Directory.Exists(Folder)||Directory.Exists(Path.Combine(ProgramDirectory(true),"Stark Remote"))||File.Exists(Link)||Process.GetProcessesByName("rustdesk").Length!=0||Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\RustDesk")!=null)
 throw new ExistingClientException();
 foreach(var view in Environment.Is64BitOperatingSystem ? new[]{RegistryView.Registry32,RegistryView.Registry64} : new[]{RegistryView.Registry32})
 using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
 using(var keys=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
 if(keys!=null)foreach(string n in keys.GetSubKeyNames())using(var k=keys.OpenSubKey(n))
 if(k!=null&&Convert.ToString(k.GetValue("DisplayName")).StartsWith("RustDesk",StringComparison.OrdinalIgnoreCase))throw new ExistingClientException();
 }
 }
 static ProcessStartInfo StartInfo(string exe,string args){
 // The Sciter installer starts child processes which can inherit the working
 // directory and keep it open after the installer itself has exited.
 return new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory};
 }
 static string Run(string exe,string args,int timeout){
 var start=StartInfo(exe,args);
 using(var proc=Process.Start(start)){
 var output=proc.StandardOutput.ReadToEndAsync();
 if(!proc.WaitForExit(timeout))throw new Exception(T("Timeout","Zeitüberschreitung","Время ожидания истекло")+" / "+Path.GetFileName(exe));
 if(proc.ExitCode!=0&&proc.ExitCode!=3010)throw new Exception(Path.GetFileName(exe)+T(" returned "," meldet Fehler "," — ошибка ")+proc.ExitCode+".");
 return output.Wait(1500)?output.Result.Trim():"";
 }}
 static bool Saved(string name,string value){
 if(Run(App,"--option "+name,15000)==value)return true;
 string cfg=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"ServiceProfiles\LocalService\AppData\Roaming\RustDesk\config\RustDesk2.toml");
 if(File.Exists(cfg))foreach(string line in File.ReadLines(cfg))
 if(Regex.IsMatch(line,"^\\s*"+Regex.Escape(name)+"\\s*=\\s*['\"]"+Regex.Escape(value)+"['\"]\\s*$"))return true;
 return false;
 }
 static void Configure(Action<string,string> write,Func<string,string,bool> saved){
 for(int i=0;i<Settings.GetLength(0);i++){
 write(Settings[i,0],Settings[i,1]);
 Thread.Sleep(350);
 }
 for(int i=0;i<Settings.GetLength(0);i++){
 string k=Settings[i,0],v=Settings[i,1];
 if(!saved(k,v)){Thread.Sleep(1200);if(!saved(k,v))throw new Exception(T("RustDesk installed. Could not confirm ","RustDesk installiert. Einstellung prüfen — ","RustDesk установлен. Проверьте настройку — ")+k);}
 }
 }
 static bool CleanStage(string payload,string stage){
 // Never let a transient lock mask a package error or skip configuration.
 // Remove only this run's payload and its empty directory.
 for(int i=0;i<6;i++){
 if(i>0)Thread.Sleep(i*100);
 try{
 File.Delete(payload);
 Directory.Delete(stage,false);
 return true;
 }catch(DirectoryNotFoundException){return true;}
 catch(IOException){}
 catch(UnauthorizedAccessException){}
 }
 System.Diagnostics.Trace.TraceWarning("Setup could not clean {0}",stage);
 return false;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern void SHChangeNotify(int change,uint flags,string path,IntPtr other);
 static void FinishDesktop(string branded,string target,string stock,string client,bool existed){
 // Only remove a new, argument-free link to this install after our link is usable.
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 if(!File.Exists(branded)||!File.Exists(target)||
    !String.Equals((string)shell.CreateShortcut(branded).TargetPath,target,StringComparison.OrdinalIgnoreCase))
 throw new IOException(T("Could not verify the Stark Remote shortcut.","Die Stark Remote-Verknüpfung konnte nicht geprüft werden.","Не удалось проверить ярлык Stark Remote."));
 if(existed)return;
 for(int i=0;;i++){
 try{
 if(!File.Exists(stock)||(File.GetAttributes(stock)&FileAttributes.ReparsePoint)!=0)return;
 dynamic link=shell.CreateShortcut(stock);
 if(!String.Equals((string)link.TargetPath,client,StringComparison.OrdinalIgnoreCase)||
    !String.IsNullOrEmpty((string)link.Arguments))return;
 File.Delete(stock);
 break;
 }
 catch(IOException){if(i>=4)throw;Thread.Sleep(200);}
 }
 // The merged Windows desktop can retain a stale icon after the file is gone.
 const int DeleteItem=4,UpdateFolder=0x1000;
 const uint UnicodePath=5,Flush=0x1000;
 SHChangeNotify(DeleteItem,UnicodePath|Flush,stock,IntPtr.Zero);
 SHChangeNotify(UpdateFolder,UnicodePath|Flush,Path.GetDirectoryName(stock),IntPtr.Zero);
 }
 static void Install(Asset release,Action<int> progress){
 Fresh();
 bool hadStockLink=File.Exists(StockLink);
 string stage=Path.Combine(PF,"StarkSetup-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(stage);
 string payload=Path.Combine(stage,UseX86 ? "rustdesk-x86-sciter.exe" : "RustDesk.msi");
 try{
 Package(release,payload);
 using(var f=File.OpenRead(payload)){
 progress(3); CheckPackage(release,payload,f);
 Fresh();
 progress(4); PrepareLanguage(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"RustDesk\config"));
 InstallVerified(payload);
 }
 }finally{CleanStage(payload,stage);}
 Thread.Sleep(2200);
 progress(5); Configure((k,v)=>Run(App,"--option "+k+" "+v,15000),Saved);
 Directory.CreateDirectory(Folder);
 string icon=Path.Combine(Folder,"Stark.ico");
 Extract("Stark.ico",icon);
 Extract("RustDesk-LICENCE.txt",Path.Combine(Folder,"RustDesk-LICENCE.txt"));
 string target=App;
 if(UseX86){
 target=Path.Combine(Folder,"StarkRemote.exe");
 Extract("StarkRemote.exe",target);
 }
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic shortcut=shell.CreateShortcut(Link);
 shortcut.TargetPath=target;shortcut.WorkingDirectory=Path.GetDirectoryName(target);shortcut.IconLocation=icon+",0";shortcut.Description="Stark Remote via RustDesk";shortcut.Save();
 FinishDesktop(Link,target,StockLink,App,hadStockLink);
 }
 sealed class ExistingClientException : Exception { public ExistingClientException():base(Existing()) {} }
 static string Existing(){return T("RustDesk or Stark Remote already present. No changes made.","RustDesk oder Stark Remote bereits vorhanden. Keine Änderungen.","RustDesk или Stark Remote уже установлен. Изменений нет.");}
}
