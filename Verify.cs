using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
class Verify {
 [STAThread] static void Main(string[] args){
 var a=Assembly.LoadFile(Path.GetFullPath("dist/StarkRemote-Setup-x64.exe"));
 var t=a.GetType("Setup");var flags=BindingFlags.NonPublic|BindingFlags.Static;
 using(var s=a.GetManifestResourceStream("client.msi")){t.GetMethod("Verify",flags).Invoke(null,new object[]{s});Console.WriteLine("MSI verified: "+s.Length);}
 using(var i=new Icon(a.GetManifestResourceStream("Stark.ico"),48,48)){Console.WriteLine("Icon "+i.Size);}
 var settings=(string[,])t.GetField("Settings",flags).GetValue(null);
 for(int k=0;k<settings.GetLength(0);k++)Console.WriteLine(settings[k,0]+" "+settings[k,1]);
 var mock=new System.Collections.Generic.Dictionary<string,string>();
 Action<string,string> write=(k,val)=>mock.Add(k,val);
 Func<string,string,bool> read=(k,val)=>mock[k]==val;
 var configure=t.GetMethod("Configure",flags);
 configure.Invoke(null,new object[]{write,read});
 if(mock.Count!=7||mock["allow-websocket"]!="Y"||mock["websocket-port"]!="443"||mock["allow-insecure-tls-fallback"]!="N"||mock["api-server"]!="https://stark-indu.dynv6.net")throw new Exception("Wrong settings");
 Console.WriteLine("Simulated settings passed");
 mock.Clear();
 Func<string,string,bool> bad=(k,val)=>k!="key";
 try{configure.Invoke(null,new object[]{write,bad});throw new Exception("Failed to flag missing key");}
 catch(TargetInvocationException ex){if(!ex.InnerException.Message.Contains("confirm key"))throw;Console.WriteLine("Missing key correctly rejected");}
 try{t.GetMethod("Verify",flags).Invoke(null,new object[]{new MemoryStream(new byte[16])});throw new Exception("Accepted damaged package");}
 catch(TargetInvocationException ex){if(!ex.InnerException.Message.Contains("Damaged"))throw;Console.WriteLine("Corruption correctly rejected");}
 Application.EnableVisualStyles();
 using(var form=(Form)Activator.CreateInstance(t))using(var b=new Bitmap(form.ClientSize.Width,form.ClientSize.Height)){
 for(int i=0;i<3;i++){foreach(Control ctrl in form.Controls)if(ctrl is Panel)typeof(Button).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ctrl.Controls[i],new object[]{EventArgs.Empty});
 var code=new[]{"en","de","ru"}[i];
 if(!t.GetMethod("LanguageConfig",flags).Invoke(null,null).ToString().Contains("'"+code+"'"))throw new Exception("Language error");
 form.CreateControl();using(var g=Graphics.FromImage(b)){g.Clear(form.BackColor);foreach(Control c in form.Controls){if(c is Panel){foreach(Control btn in c.Controls)using(var thumb=new Bitmap(btn.Width,btn.Height)){btn.DrawToBitmap(thumb,btn.ClientRectangle);g.DrawImageUnscaled(thumb,c.Left+btn.Left,c.Top+btn.Top);}continue;}using(var part=new Bitmap(c.Width,c.Height)){c.DrawToBitmap(part,c.ClientRectangle);g.DrawImageUnscaled(part,c.Location);}}}
 b.Save(i==0?"Preview.png":"Preview-"+code+".png",System.Drawing.Imaging.ImageFormat.Png);}}
 if(args.Length>0){
 try{
 var release=t.GetMethod("Latest",flags).Invoke(null,null);
 Console.WriteLine(release.GetType().GetProperty("name").GetValue(release,null));
 string tmp=Path.GetFullPath(Guid.NewGuid().ToString("N")+".msi");
 try{t.GetMethod("Package",flags).Invoke(null,new object[]{release,tmp});
 using(var f=File.OpenRead(tmp))t.GetMethod("CheckPackage",flags).Invoke(null,new object[]{release,tmp,f});}finally{File.Delete(tmp);}
 Console.WriteLine("Live release and signature passed");
 }catch(Exception e){Console.WriteLine(e.GetBaseException().Message);Environment.Exit(1);}
 }
 }}



