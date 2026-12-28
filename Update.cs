using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
partial class Setup {
 const string Api="https://api.github.com/repos/rustdesk/rustdesk/releases/latest";
 public class Asset { public string name{get;set;} public string digest{get;set;} public string browser_download_url{get;set;} }
 public class Release { public string tag_name{get;set;} public bool draft{get;set;} public bool prerelease{get;set;} public Asset[] assets{get;set;} }
 static Asset SelectAsset(string json,bool x86){
 var r=new JavaScriptSerializer().Deserialize<Release>(json);
 if(r.draft||r.prerelease||!Regex.IsMatch(r.tag_name,@"^[0-9]+\.[0-9]+\.[0-9]+$")||new Version(r.tag_name)<new Version("1.5.5"))throw new Exception(T("Invalid release.","Ungültige Version.","Недопустимая версия."));
 string name="rustdesk-"+r.tag_name+(x86?"-x86-sciter.exe":"-x86_64.msi");
 foreach(var a in r.assets)if(a.name==name&&a.browser_download_url=="https://github.com/rustdesk/rustdesk/releases/download/"+r.tag_name+"/"+name&&Regex.IsMatch(a.digest??"","^sha256:[0-9a-f]{64}$"))return a;
 throw new Exception(T("No verified package for this platform.","Kein geprüftes Paket für dieses System verfügbar.","Нет проверенного пакета для этой системы."));
 }
 static WebClient Client(){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 var c=new WebClient();c.Headers["User-Agent"]="StarkRemote-Setup/2.2.2";return c;
 }
 static Asset Windows7Package(){
    return new Asset {name=LegacyName, digest="sha256:"+LegacyHash.ToLowerInvariant()};
 }
 static Asset Latest(){
    if(LegacyWindows)return Windows7Package();
    using(var c=Client())return SelectAsset(c.DownloadString(Api),UseX86);
 }
 static void Package(Asset a,string path){
 if(a.digest.Substring(7).ToUpperInvariant()==Hash)Extract("client.msi",path);
 else if(a.digest.Substring(7).ToUpperInvariant()==LegacyHash)Extract("client-x86.exe",path);
 else using(var client=Client())client.DownloadFile(a.browser_download_url,path);
 }
 static void CheckPackage(Asset a,string path,Stream f){
 using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(f)).Replace("-","")!=a.digest.Substring(7).ToUpperInvariant())throw new Exception(T("Checksum mismatch.","Prüfsumme stimmt nicht überein.","Ошибка контрольной суммы."));
 PackageTrust.Verify(path);
 }
 static int lang;
 static string T(string en,string de,string ru){return lang==1?de:lang==2?ru:en;}
 static string LanguageConfig(){return "[options]\r\nlang = '"+T("en","de","ru")+"'\r\n";}
 static void PrepareLanguage(string dir){
 Directory.CreateDirectory(dir);
 string path=Path.Combine(dir,"RustDesk_local.toml");
 if(File.Exists(path))return;
 using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
 using(var writer=new StreamWriter(file,new UTF8Encoding(false)))writer.Write(LanguageConfig());
 }
}
