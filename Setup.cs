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
[assembly:AssemblyTitle("Stark Remote Setup")]
[assembly:AssemblyProduct("Stark Remote")]
[assembly:AssemblyVersion("2.0.0.0")]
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
 foreach(string part in new[]{"id","relay"}){
 using(var ws=new ClientWebSocket())using(var timer=new CancellationTokenSource(10000)){
 try{await ws.ConnectAsync(new Uri("wss://"+Host+":443/ws/"+part),timer.Token).ConfigureAwait(false);}
 catch{throw new Exception(T("WSS failed. Check IPv6, DNS and certificate.","WSS fehlgeschlagen. IPv6, DNS und Zertifikat prüfen.","Ошибка WSS. Проверьте IPv6, DNS и сертификат.")+" / "+part);}
 }}
 }
 static void Fresh(){
 if(File.Exists(App)||Directory.Exists(Folder)||File.Exists(Link)||Process.GetProcessesByName("rustdesk").Length!=0||Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\RustDesk")!=null)
 throw new Exception(Existing());
 foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64})
 using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
 using(var keys=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")){
 if(keys!=null)foreach(string n in keys.GetSubKeyNames())using(var k=keys.OpenSubKey(n))
 if(k!=null&&Convert.ToString(k.GetValue("DisplayName")).StartsWith("RustDesk",StringComparison.OrdinalIgnoreCase))throw new Exception(Existing());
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
 static void Install(Asset release){
 Fresh();
 string stage=Path.Combine(PF,"StarkSetup-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(stage);
 string msi=Path.Combine(stage,"RustDesk.msi");
 try{
 Package(release,msi);
 using(var f=File.OpenRead(msi)){
 CheckPackage(release,msi,f);
 Fresh();
 PrepareLanguage(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"RustDesk\config"));
 Run(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+msi+"\" /qn /norestart DESKTOPSHORTCUTS=\"\"",240000);
 }
 }finally{File.Delete(msi);Directory.Delete(stage);}
 if(!File.Exists(App))throw new Exception(T("RustDesk missing.","RustDesk fehlt.","RustDesk не найден."));
 using(var service=new ServiceController("RustDesk")){
 if(service.Status==ServiceControllerStatus.Stopped)service.Start();
 service.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(40));}
 Thread.Sleep(2200);
 Configure((k,v)=>Run(App,"--option "+k+" "+v,15000),Saved);
 Directory.CreateDirectory(Folder);
 string icon=Path.Combine(Folder,"Stark.ico");
 Extract("Stark.ico",icon);
 Extract("RustDesk-LICENCE.txt",Path.Combine(Folder,"RustDesk-LICENCE.txt"));
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic shortcut=shell.CreateShortcut(Link);
 shortcut.TargetPath=App;shortcut.WorkingDirectory=Path.GetDirectoryName(App);shortcut.IconLocation=icon+",0";shortcut.Description="Stark Remote via RustDesk";shortcut.Save();
 }
 Label status; Button install; bool busy;
 Label AddText(string s,int x,int y,int w,int h,float size,Color c,bool bold=false){
 var l=new Label{Text=s,Bounds=new Rectangle(x,y,w,h),ForeColor=c,BackColor=Color.Transparent,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)};
 Controls.Add(l);return l;}
 static string Existing(){return T("RustDesk or Stark Remote already present. No changes made.","RustDesk oder Stark Remote bereits vorhanden. Keine Änderungen.","RustDesk или Stark Remote уже установлен. Изменений нет.");}
 public Setup(){
 Text="Stark Remote Setup";StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
 ClientSize=new Size(604,478);BackColor=Color.FromArgb(13,25,43);Icon=new Icon(Resource("Stark.ico"),64,64);
 var mint=Color.FromArgb(108,245,219);var gray=Color.FromArgb(181,200,220);
 Controls.Add(new PictureBox{Bounds=new Rectangle(28,26,74,74),Image=Image.FromStream(Resource("Stark.png")),SizeMode=PictureBoxSizeMode.Zoom});
 AddText("Stark Remote",118,26,288,43,32,Color.White,true);
 AddText("WINDOWS  x64     /     RUSTDESK",121,73,280,23,13,mint,true);
 var languages=new Panel{Bounds=new Rectangle(394,41,180,40),BackColor=BackColor};
 Controls.Add(languages); var transport=AddText("",32,124,540,24,16,gray);
 AddText(Host,30,149,545,42,26,Color.White,true);
 var info=AddText("",32,204,540,109,17,gray);
 status=AddText("",32,322,540,77,16,mint);
 install=new Button{Bounds=new Rectangle(302,408,269,44),FlatStyle=FlatStyle.Flat,BackColor=mint,ForeColor=BackColor,Font=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel)};
 install.FlatAppearance.BorderSize=0;Controls.Add(install);
 var close=new Button{Bounds=new Rectangle(32,408,136,44),ForeColor=gray,FlatStyle=FlatStyle.Flat,Font=install.Font};close.FlatAppearance.BorderSize=0;close.Click+=(s,e)=>Close();Controls.Add(close);
 Action<int> selectLanguage=choice=>{
 lang=choice;
 foreach(Button button in languages.Controls){bool on=(int)button.Tag==lang;button.BackColor=on?mint:Color.FromArgb(29,49,71);button.ForeColor=on?BackColor:Color.White;}
 Text=T("Stark Remote Setup","Stark Remote installieren","Установка Stark Remote");
 transport.Text=T("Secure WebSocket","Sicherer WebSocket","Защищённый WebSocket")+"   /   TCP 443";
 info.Text=T("Install the latest stable RustDesk remote access service from GitHub and connect to this server. Setup creates a desktop shortcut without setting a permanent password.","Die neueste stabile RustDesk-Version von GitHub wird als Fernzugriffsdienst installiert und mit diesem Server verbunden. Es wird eine Desktopverknüpfung erstellt und kein festes Passwort gesetzt.","Установщик загрузит последнюю стабильную версию RustDesk с GitHub, подключит службу удалённого доступа к этому серверу и создаст ярлык на рабочем столе. Постоянный пароль не задаётся.");
 status.Text=T("Requires IPv6 and a PC without RustDesk.","Erfordert IPv6 und einen PC ohne RustDesk.","Требуется IPv6 и компьютер без RustDesk.");
 install.Text=T("Check and install","Prüfen und installieren","Проверить и установить");
 close.Text=T("Close","Schließen","Закрыть");};
 string locale=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
  for(int n=0;n<3;n++){
 int index=n;
 var language=new Button{Bounds=new Rectangle(60*n,0,55,36),Text=new[]{"EN","DE","RU"}[n],Tag=n,FlatStyle=FlatStyle.Flat,Font=install.Font,AccessibleName=new[]{"English","Deutsch","Русский"}[n]};
 language.FlatAppearance.BorderSize=0;language.Click+=(s,e)=>selectLanguage(index);languages.Controls.Add(language);
 }
 selectLanguage(locale=="de"?1:locale=="ru"?2:0);
 FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
 install.Click+=async(s,e)=>{
 busy=true;close.Enabled=install.Enabled=languages.Enabled=false;
 try{Fresh();status.Text=T("Checking WSS...","WSS wird geprüft…","Проверка WSS…");await Probe();
 status.Text=T("Checking GitHub for the latest stable release…","Neueste stabile Version auf GitHub wird gesucht…","Поиск последней стабильной версии на GitHub…");
 var release=await Task.Run(()=>Latest());
 status.Text=T("Verifying and installing ","Prüfung und Installation von ","Проверка и установка ")+release.name;
 await Task.Run(()=>Install(release));
 install.Visible=false;
 status.Text=T("Installed. Open Stark Remote and check for Ready.","Installiert. Stark Remote öffnen und den Status „Bereit“ prüfen.","Установка завершена. Откройте Stark Remote и проверьте статус готовности.");
 }catch(Exception ex){status.Text=ex is System.Net.WebException?T("GitHub unavailable. Retry later.","GitHub nicht erreichbar. Später erneut versuchen.","GitHub недоступен. Повторите попытку позже."):ex.Message;install.Text=T("Retry","Erneut versuchen","Повторить");}
 finally{busy=false;close.Enabled=install.Enabled=true;languages.Enabled=install.Visible;}
 };
 }
 [STAThread]static void Main(){Application.EnableVisualStyles();Application.Run(new Setup());}
}

