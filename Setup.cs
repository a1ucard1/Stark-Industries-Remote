using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.ServiceProcess;
using System.Text.RegularExpressions;
using Microsoft.Win32;
[assembly:AssemblyCompany("Stark Industries")]
[assembly:AssemblyTitle("Stark Remote Setup")]
[assembly:AssemblyProduct("Stark Remote")]
[assembly:AssemblyVersion("2.1.0.0")]
partial class Setup:Form {
 const string Host="stark-indu.dynv6.net", Key="GBC2koNarZiO5SJkNxVkoGfaOokicqEWF+9CSHFcYWw=";
 const string Hash="CE62A2B8A9071C295EB7A8661854005CAECA502A27D99FEE377EBC5E775EFA8B";
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 static string App=Path.Combine(PF,@"RustDesk\RustDesk.exe");
 static string Folder=Path.Combine(PF,"Stark Remote");
 static string Link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),"Stark Remote.lnk");
 static string[,] Settings={{"custom-rendezvous-server",Host+":21116"},{"relay-server",Host+":21117"},{"key",Key},{"api-server","https://"+Host},{"allow-insecure-tls-fallback","N"},{"websocket-port","443"},{"allow-websocket","Y"}};
 static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static void Verify(Stream s){using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(s)).Replace("-","")!=Hash)throw new Exception("Damaged RustDesk package.");}
 static void Extract(string name,string path){using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))using(var s=Resource(name))s.CopyTo(f);}
 public static async Task Probe(){
 // The Framework compiler defaults to legacy TLS before the updater runs.
 System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
 foreach(string part in new[]{"id","relay"}){
 using(var ws=new ClientWebSocket())using(var timer=new CancellationTokenSource(10000)){
 try{await ws.ConnectAsync(new Uri("wss://"+Host+":443/ws/"+part),timer.Token).ConfigureAwait(false);}
 catch(Exception ex){
 string message=T("WSS failed. Check IPv6, DNS and the certificate.","WSS fehlgeschlagen. IPv6, DNS und Zertifikat prüfen.","Ошибка WSS. Проверьте IPv6, DNS и сертификат.");
 throw new Exception(message+Environment.NewLine+"wss://"+Host+"/ws/"+part+Environment.NewLine+ex.GetBaseException().Message,ex);
 }
 }}
 }
 static void Fresh(){
 if(File.Exists(App)||Directory.Exists(Folder)||File.Exists(Link)||Process.GetProcessesByName("rustdesk").Length!=0||Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\RustDesk")!=null)
 throw new ExistingClientException();
 foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64})
 using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
 using(var keys=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
 if(keys!=null)foreach(string n in keys.GetSubKeyNames())using(var k=keys.OpenSubKey(n))
 if(k!=null&&Convert.ToString(k.GetValue("DisplayName")).StartsWith("RustDesk",StringComparison.OrdinalIgnoreCase))throw new ExistingClientException();
 }
 }
 static string Run(string exe,string args,int timeout){
 var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(exe)};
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
 static void Install(Asset release,Action<int> progress){
 Fresh();
 string stage=Path.Combine(PF,"StarkSetup-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(stage);
 string msi=Path.Combine(stage,"RustDesk.msi");
 try{
 Package(release,msi);
 using(var f=File.OpenRead(msi)){
 progress(3); CheckPackage(release,msi,f);
 Fresh();
 progress(4); PrepareLanguage(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"RustDesk\config"));
 Run(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+msi+"\" /qn /norestart DESKTOPSHORTCUTS=\"\"",240000);
 }
 }finally{File.Delete(msi);Directory.Delete(stage);}
 if(!File.Exists(App))throw new Exception(T("RustDesk missing.","RustDesk fehlt.","RustDesk не найден."));
 using(var service=new ServiceController("RustDesk")){
 if(service.Status==ServiceControllerStatus.Stopped)service.Start();
 service.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(40));}
 Thread.Sleep(2200);
 progress(5); Configure((k,v)=>Run(App,"--option "+k+" "+v,15000),Saved);
 Directory.CreateDirectory(Folder);
 string icon=Path.Combine(Folder,"Stark.ico");
 Extract("Stark.ico",icon);
 Extract("RustDesk-LICENCE.txt",Path.Combine(Folder,"RustDesk-LICENCE.txt"));
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic shortcut=shell.CreateShortcut(Link);
 shortcut.TargetPath=App;shortcut.WorkingDirectory=Path.GetDirectoryName(App);shortcut.IconLocation=icon+",0";shortcut.Description="Stark Remote via RustDesk";shortcut.Save();
 }
 sealed class ExistingClientException : Exception { public ExistingClientException():base(Existing()) {} }
 static string Existing(){return T("RustDesk or Stark Remote already present. No changes made.","RustDesk oder Stark Remote bereits vorhanden. Keine Änderungen.","RustDesk или Stark Remote уже установлен. Изменений нет.");}
}
