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
 TestScreens(t);
 if(Array.IndexOf(args,"--online")>=0){
 try{
 ((Task)t.GetMethod("Probe").Invoke(null,null)).GetAwaiter().GetResult();
 Console.WriteLine("Both secure WebSocket handshakes passed");
 var release=t.GetMethod("Latest",flags).Invoke(null,null);
 Console.WriteLine(release.GetType().GetProperty("name").GetValue(release,null));
 string tmp=Path.GetFullPath(Guid.NewGuid().ToString("N")+".msi");
 try{t.GetMethod("Package",flags).Invoke(null,new object[]{release,tmp});
 using(var f=File.OpenRead(tmp))t.GetMethod("CheckPackage",flags).Invoke(null,new object[]{release,tmp,f});}finally{File.Delete(tmp);}
 Console.WriteLine("Live release and signature passed");
 }catch(Exception e){Console.WriteLine(e.GetBaseException().Message);Environment.Exit(1);}
 }
 }
 const BindingFlags Instance = BindingFlags.Instance|BindingFlags.NonPublic;
 const BindingFlags Static = BindingFlags.Static|BindingFlags.NonPublic;
 static int failures;
 static void CheckLayout(Form form, string name, float scale, bool save) {
    var type = form.GetType();
    bool closing=(bool)type.GetField("finished",Instance).GetValue(form)||
                 (bool)type.GetField("blocked",Instance).GetValue(form);
    bool error=(bool)type.GetProperty("HasError",Instance).GetValue(form,null);
    using(var bitmap = new Bitmap(save?form.ClientSize.Width:2,save?form.ClientSize.Height:2,
                                  System.Drawing.Imaging.PixelFormat.Format24bppRgb))
    using(var g=Graphics.FromImage(bitmap)) {
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        if(save) {
            g.Clear(form.BackColor);
            type.GetMethod("OnPaintBackground",Instance).Invoke(form,new object[]{new PaintEventArgs(g,form.ClientRectangle)});
        }
        foreach(Control c in form.Controls) {
            if(c.Name=="close" && closing || c.Name=="more" && !error)continue;
            int width=c.Width;
            if(c.Name=="theme"||c.Name=="install"||c.Name=="test") width-=(int)Math.Round(24*scale);
            using(var format=new StringFormat()) {
                if(c is Button) format.FormatFlags=StringFormatFlags.NoWrap;
                var size=g.MeasureString(c.Text,c.Font,new SizeF(width,2000),format);
                if(size.Height>c.Height+1 || c is Button && g.MeasureString(c.Text,c.Font).Width>width+1 ||
                   !form.ClientRectangle.Contains(c.Bounds)) {
                    Console.WriteLine("Layout mismatch {0} x{1} {2} {3} [{4}x{5}]",name,scale,c.Text,size,width,c.Height);
                    failures++;
                }
            }
            if(save) {
                var old=g.Save();
                g.TranslateTransform(c.Left,c.Top);
                g.SetClip(c.ClientRectangle);
                c.GetType().GetMethod("OnPaint",Instance).Invoke(c,new object[]{new PaintEventArgs(g,c.ClientRectangle)});
                g.Restore(old);
            }
        }
        if(save)bitmap.Save(name+".png",System.Drawing.Imaging.ImageFormat.Png);
    }
 }

 static void TestScreens(Type t) {
    foreach(float scale in new[]{1f,1.25f,1.5f,2f,.85f}) {
        using(var form=(Form)Activator.CreateInstance(t,Instance,null,new object[]{scale},null)) {
            Action<string,object> set=(name,val)=>t.GetField(name,Instance).SetValue(form,val);
            Action<int> step=n=>t.GetMethod("Step",Instance).Invoke(form,new object[]{n});
            Action<string> click=name=>typeof(Button).GetMethod("OnClick",Instance).Invoke(form.Controls[name],new object[]{EventArgs.Empty});
            for(int i=0;i<3;i++) {
                set("finished",false);set("blocked",false);set("serverOk",false);set("failure",null);
                step(-1);
                click("lang"+i);
                string code=new[]{"en","de","ru"}[i];
                if(!t.GetMethod("LanguageConfig",Static).Invoke(null,null).ToString().Contains("'"+code+"'"))throw new Exception("Language error");
                if(code=="de" && ((Label)t.GetField("notice",Instance).GetValue(form)).Text!="Es wird auf IPV6 & GitHub zugegriffen.")throw new Exception("German notice mismatch");
                CheckLayout(form,i==0?"Preview":"Preview-"+code,scale,scale==1);
                click("theme");
                CheckLayout(form,"Light-"+code,scale,scale==1);
                click("theme");
                bool publish=scale==1&&i==1;
                set("serverOk",true);step(-1);CheckLayout(form,"Connected",scale,publish);
                set("serverOk",false);set("busy",true); set("testing",true);step(-1);
                CheckLayout(form,"Testing",scale,false);
                set("testing",false);
                for(int n=0;n<6;n++) {
                    set("serverOk",n>=1);
                    set("busy",true);set("blocked",false);set("failure",null);step(n);
                    if((int)t.GetProperty("CurrentRow",Instance).GetValue(form,null)!=new[]{0,1,1,1,2,2}[n])throw new Exception("Step mismatch");
                    if(form.Controls["install"].Enabled||form.Controls["test"].Enabled)throw new Exception("Unexpected action");
                    CheckLayout(form,"Progress",scale,publish&&n==3);
                    set("failure",new Exception("Simulated failure"));set("blocked",n>=4);set("busy",false);step(n);
                    CheckLayout(form,"Error",scale,publish&&n==0);
                }
                set("blocked",true);set("serverOk",false);
                set("failure",Activator.CreateInstance(t.GetNestedType("ExistingClientException",BindingFlags.NonPublic)));
                step(-1);
                CheckLayout(form,"Existing",scale,publish);
                set("blocked",false);set("failure",null);set("finished",true);set("serverOk",true);step(6);
                if(form.CancelButton!=form.Controls["install"])throw new Exception("No Close action on Escape");
                CheckLayout(form,"Complete",scale,publish);
            }
        }
    }
    if(failures!=0) throw new Exception("Layout failures "+failures);
    Console.WriteLine("Verified three languages, five scales, both themes, progress, errors and completion");
 }
}
