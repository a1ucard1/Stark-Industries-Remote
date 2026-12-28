using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
class Verify {
 static void CheckBranding(Assembly a){
    foreach(var name in new[]{"Stark.png","Stark.ico","RussoOne-Regular.ttf","PT_Sans-Web-Regular.ttf","RussoOne-OFL.txt","PTSans-OFL.txt"}){
        using(var stream=a.GetManifestResourceStream(name))
        using(var source=File.OpenRead(name))
        using(var hash=System.Security.Cryptography.SHA256.Create()){
            if(stream==null || !System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(stream),hash.ComputeHash(source)))
                throw new Exception("Embedded artwork mismatch: "+name);
        }
    }
    foreach(int size in new[]{16,24,32,48,64,128}){
        using(var stream=a.GetManifestResourceStream("Stark.ico"))
        using(var icon=new Icon(stream,size,size))
        using(var pixels=icon.ToBitmap()){
            if(pixels.Size!=new Size(size,size) || pixels.GetPixel(0,0).A>32)
                throw new Exception("Wrong icon size or transparency at "+size);
        }
    }
    // The 256px directory entry has a zero width byte. Legacy Icon can pick 128px instead.
    using(var reader=new BinaryReader(a.GetManifestResourceStream("Stark.ico"))){
        reader.BaseStream.Position=4;
        int count=reader.ReadUInt16();
        reader.BaseStream.Position=6+16*(count-1)+12;
        int offset=reader.ReadInt32();
        reader.BaseStream.Position=offset;
        using(var frame=new MemoryStream(reader.ReadBytes((int)reader.BaseStream.Length-offset)))
        using(var pixels=new Bitmap(frame)){
            if(count!=7 || pixels.Size!=new Size(256,256) || pixels.GetPixel(0,0).A>32)
                throw new Exception("Invalid large icon");
        }
    }
    Console.WriteLine("Verified original logo, seven transparent Windows icon sizes, two fonts and licenses");
 }
 [STAThread] static void Main(string[] args){
 var a=Assembly.LoadFile(Path.GetFullPath("dist/StarkRemote-Setup.exe"));
 var t=a.GetType("Setup");var flags=BindingFlags.NonPublic|BindingFlags.Static;
 using(var s=a.GetManifestResourceStream("client.msi")){t.GetMethod("Verify",flags).Invoke(null,new object[]{s});Console.WriteLine("MSI verified: "+s.Length);}
 CheckBranding(a);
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
 PortableExecutableKinds pe; ImageFileMachine machine;
 a.ManifestModule.GetPEKind(out pe,out machine);
 if((pe & PortableExecutableKinds.ILOnly)==0 || (pe & PortableExecutableKinds.Required32Bit)!=0 || machine!=ImageFileMachine.I386)throw new Exception("Expected AnyCPU");
 ProbeTests.Run(t);
 CompatibilityTests.Run(t,Array.IndexOf(args,"--online")>=0);
 Application.EnableVisualStyles();
 TestScreens(t);
 if(Array.IndexOf(args,"--online")>=0){
 try{
 ((Task)t.GetMethod("Probe").Invoke(null,null)).GetAwaiter().GetResult();
 Console.WriteLine("Both secure WebSocket handshakes passed");
 var diag=Assembly.LoadFile(Path.GetFullPath("dist/StarkRemote-Verbindungstest.exe")).GetType("Setup");
 var report=Task.Run(()=>(Task<string>)diag.GetMethod("Report",Static).Invoke(null,null));
 if(!report.Wait(50000))throw new TimeoutException("Diagnostic test deadline exceeded");
 var result=report.GetAwaiter().GetResult();
 if(!result.Contains("/ws/id   HTTP 101   OK")||!result.Contains("/ws/relay   HTTP 101   OK"))throw new Exception(result);
 Console.WriteLine("Standalone diagnostic passed");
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
            // Use the same hinting as CopyText. Grid fitting can select embedded bitmaps
            // with different advance widths on small PT Sans text.
            g.TextRenderingHint=c.Font.Name=="PT Sans" ? System.Drawing.Text.TextRenderingHint.AntiAlias :
                                                        System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int width=c.Width;
            if(c.Name=="theme"||c.Name=="install"||c.Name=="test") width-=(int)Math.Round((c.Name=="test"?34:24)*scale);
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
    foreach(string scenario in new[]{"Win10x64","Win10x86","Win7"}) {
      bool legacy=scenario=="Win7";
      bool x86=scenario!="Win10x64";
      foreach(float scale in new[]{1f,1.25f,1.5f,2f,.85f,.75f}) {
        using(var form=(Form)Activator.CreateInstance(t,Instance,null,new object[]{scale,legacy,x86},null)) {
            if(((Label)t.GetField("title",Instance).GetValue(form)).Font.Name!="Russo One" ||
               ((Label)t.GetField("description",Instance).GetValue(form)).Font.Name!="PT Sans")
                throw new Exception("Embedded typefaces did not load");
            Action<string,object> set=(name,val)=>t.GetField(name,Instance).SetValue(form,val);
            Action<int> step=n=>t.GetMethod("Step",Instance).Invoke(form,new object[]{n});
            Action<string> click=name=>typeof(Button).GetMethod("OnClick",Instance).Invoke(form.Controls[name],new object[]{EventArgs.Empty});
            for(int i=0;i<3;i++) {
                set("finished",false);set("blocked",false);set("serverOk",false);set("failure",null);
                step(-1);
                click("lang"+i);
                string code=new[]{"en","de","ru"}[i];
                if(!t.GetMethod("LanguageConfig",Static).Invoke(null,null).ToString().Contains("'"+code+"'"))throw new Exception("Language error");
                if(code=="de" && !legacy && ((Label)t.GetField("notice",Instance).GetValue(form)).Text!="Es wird auf IPV6 & GitHub zugegriffen.")throw new Exception("German notice mismatch");
                CheckLayout(form,(legacy?"Win7-":x86?"Win10x86-":"")+(i==0?"Preview":"Preview-"+code),scale,scale==1 && (!x86||i==1));
                click("theme");
                CheckLayout(form,"Light-"+code,scale,scale==1 && !x86);
                click("theme");
                bool publish=scale==1&&i==1&&!x86;
                Func<string,int,bool> row=(method,index)=>(bool)t.GetMethod(method,Instance).Invoke(form,new object[]{index});
                set("serverOk",true);step(-1);CheckLayout(form,"Connected",scale,publish);
                if(!row("IsCompleteRow",0)||row("IsCompleteRow",1)||row("IsCompleteRow",2))
                    throw new Exception("Test-only pass may check off only the connection row");
                set("serverOk",false);set("busy",true); set("testing",true);step(-1);
                CheckLayout(form,"Testing",scale,false);
                if(!row("IsActiveRow",0)||row("IsCompleteRow",0)||row("IsActiveRow",1))
                    throw new Exception("Testing spinner belongs on the connection row");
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
    }
    if(failures!=0) throw new Exception("Layout failures "+failures);
    Console.WriteLine("Verified Win7 and Win10 x86/x64 layouts, three languages, six scales, both themes, progress, errors and completion");
 }
}
