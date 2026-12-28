using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
[assembly:AssemblyCompany("Stark Industries")]
[assembly:AssemblyProduct("Stark Remote Connection Test")]
[assembly:AssemblyVersion("2.2.2.3")]

partial class Setup {
    const string Host="stark-indu.dynv6.net";
    // Diagnostic comparison only. Normal setup always uses DNS.
    const string Reference="2a00:6020:412f:8200:ba27:ebff:fe80:94e8";
    static string T(string en,string de,string ru) {
        string lang=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return lang=="de"?de:lang=="ru"?ru:en;
    }
    static async Task<string> Report() {
        var output=new StringBuilder("Stark Remote  2.2.2   /   Stark Industries\r\n");
        output.AppendLine(DateTime.Now.ToString("g")+"   /   Windows "+Environment.OSVersion.Version+
            (Environment.Is64BitOperatingSystem?" x64":" x86"));
        output.AppendLine(Host+"   /   TLS 1.2\r\n");
        string target=Reference;
        try {
            var lookup=Dns.GetHostAddressesAsync(Host);
            if(await Task.WhenAny(lookup,Task.Delay(9000)).ConfigureAwait(false)!=lookup) {
                ObserveAfterTimeout(lookup);
                throw new TimeoutException("DNS timeout");
            }
            var addresses=await lookup.ConfigureAwait(false);
            var usable=addresses.FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetworkV6 &&
                !IPAddress.IPv6Any.Equals(a) && !IPAddress.IsLoopback(a) && !a.IsIPv6LinkLocal);
            output.AppendLine("DNS   "+String.Join(", ",addresses.Select(a=>a.ToString())));
            if(usable!=null)target=usable.ToString();
            else output.AppendLine(T("No usable IPv6 record.","Kein nutzbarer IPv6-Eintrag.","Нет доступной записи IPv6."));
        } catch(Exception e) { output.AppendLine("DNS   "+e.GetBaseException().Message); }
        output.AppendLine(T("Reference","Vergleich","Сравнение")+"   "+Reference);
        output.AppendLine(T("Testing","Testadresse","Проверка")+"   "+target+"\r\n");
        using(var tcp=new TcpClient(AddressFamily.InterNetworkV6)) {
            try {
                var ready=tcp.ConnectAsync(IPAddress.Parse(target),443);
                if(await Task.WhenAny(ready,Task.Delay(6500)).ConfigureAwait(false)!=ready) {
                    ObserveAfterTimeout(ready);
                    throw new TimeoutException(T("Timeout","Zeitlimit erreicht","Время ожидания истекло"));
                }
                await ready.ConfigureAwait(false);
                output.AppendLine("TCP 443   OK");
            } catch(Exception e){output.AppendLine("TCP 443   "+e.GetBaseException().Message);}
        }
        foreach(var part in new[]{"/ws/id","/ws/relay"}){
            try{
                await CheckEndpoint(target,part).ConfigureAwait(false);
                output.AppendLine(part+"   HTTP 101   OK");
            } catch(Exception e){output.AppendLine(part+"   "+e.Message);}
        }
        output.AppendLine("\r\n"+T("A direct test can succeed even when DNS fails.",
            "Der direkte Test kann auch bei einem DNS-Fehler funktionieren.",
            "Прямая проверка может пройти даже при ошибке DNS."));
        return output.ToString();
    }

    static readonly Color Slate=Color.FromArgb(16,28,43), Ink=Color.FromArgb(244,249,255),
        Muted=Color.FromArgb(196,213,228), Accent=Color.FromArgb(0,219,240),
        Panel=Color.FromArgb(23,41,60), Line=Color.FromArgb(49,72,93);

    static void RoundBox(Graphics g,Rectangle bounds,int radius,Color fill,Color border) {
        using(var path=new System.Drawing.Drawing2D.GraphicsPath())
        using(var brush=new SolidBrush(fill))
        using(var pen=new Pen(border)) {
            int d=radius*2;
            path.AddArc(bounds.Left,bounds.Top,d,d,180,90);
            path.AddArc(bounds.Right-d,bounds.Top,d,d,270,90);
            path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);
            path.AddArc(bounds.Left,bounds.Bottom-d,d,d,90,90);
            path.CloseFigure();
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillPath(brush,path);
            g.DrawPath(pen,path);
        }
    }

    sealed class CopyButton : Button {
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            bool hover=Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
            Color fill=!Enabled ? Panel : hover ? Color.FromArgb(0,234,255) : Accent;
            Color fg=Enabled ? Color.FromArgb(5,5,5) : Muted;
            int edge=Height/5;
            g.Clear(Slate);
            RoundBox(g,new Rectangle(1,1,Width-2,Height-2),edge,fill,Enabled ? fill : Line);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,fg,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
            if(Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-edge,-edge),fg,fill);
        }
    }

    sealed class ConnectionWindow : Form {
        readonly TextBox box=new TextBox();
        readonly Button copy=new CopyButton();
        readonly string title=T("Connection test","Verbindungstest","Проверка связи");
        readonly Font heading;
        readonly float zoom;
        string status=T("Testing…","Test läuft…","Проверка…");
        int Px(int n){return (int)Math.Round(n*zoom);}
        public ConnectionWindow(){
            AutoScaleMode=AutoScaleMode.None;
            DoubleBuffered=true;
            ResizeRedraw=true;
            Text="Stark Remote  ·  "+title;
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;
            BackColor=Slate;
            var area=Screen.PrimaryScreen.WorkingArea;
            using(var g=Graphics.FromHwnd(IntPtr.Zero)) zoom=g.DpiX/96f;
            Font=new Font("Segoe UI",15*zoom,GraphicsUnit.Pixel);
            heading=new Font("Segoe UI",24*zoom,FontStyle.Bold,GraphicsUnit.Pixel);
            MinimumSize=SizeFromClientSize(new Size(Px(470),Px(275)));
            ClientSize=new Size(Math.Min(Px(710),area.Width-Px(32)),Math.Min(Px(516),area.Height-Px(66)));
            box.ReadOnly=true;
            box.Multiline=true;
            box.ScrollBars=ScrollBars.Vertical;
            box.BorderStyle=BorderStyle.None;
            box.ForeColor=Ink;
            box.BackColor=Panel;
            box.Font=new Font("Consolas",15*zoom,GraphicsUnit.Pixel);
            box.AccessibleName=title;
            box.Text=T("Testing DNS, TCP and WSS…","DNS, TCP und WSS werden getestet…","Проверка DNS, TCP и WSS…");
            box.SetBounds(Px(42),Px(110),ClientSize.Width-Px(84),ClientSize.Height-Px(210));
            box.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom;
            copy.Text=T("Copy results","Ergebnis kopieren","Скопировать результат");
            copy.Font=new Font(Font,FontStyle.Bold);
            copy.Enabled=false;
            copy.FlatStyle=FlatStyle.Flat;
            copy.FlatAppearance.BorderSize=0;
            copy.Cursor=Cursors.Hand;
            copy.SetBounds(ClientSize.Width-Px(258),ClientSize.Height-Px(66),Px(234),Px(44));
            copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
            copy.Click+=(s,e)=>{
                box.SelectAll();box.Copy();
                status=T("Copied","Kopiert","Скопировано");
                Invalidate();
            };
            Controls.Add(box);Controls.Add(copy);
        }

        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            int w=ClientSize.Width,h=ClientSize.Height;
            g.DrawIcon(Icon,new Rectangle(Px(26),Px(30),Px(32),Px(32)));
            const TextFormatFlags line=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
                TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g,title,heading,new Rectangle(Px(72),Px(16),w-Px(96),Px(34)),Ink,line);
            TextRenderer.DrawText(g,"Stark Remote   ·   "+Host,Font,
                new Rectangle(Px(72),Px(50),w-Px(96),Px(23)),Muted,line);
            RoundBox(g,new Rectangle(Px(24),Px(92),w-Px(48),h-Px(174)),Px(12),Panel,Line);
            TextRenderer.DrawText(g,status,Font,new Rectangle(Px(26),h-Px(66),w-Px(298),Px(44)),Muted,line);
        }

        protected override async void OnShown(EventArgs e){
            base.OnShown(e);
            string result;
            try {result=await Task.Run(()=>Report());}
            catch(Exception ex){result=ex.GetBaseException().Message;}
            if(IsDisposed)return;
            try {
                string path=Path.Combine(Path.GetTempPath(),"StarkRemote-"+Guid.NewGuid().ToString("N")+".txt");
                using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                using(var writer=new StreamWriter(file,Encoding.UTF8))writer.Write(result);
                result+="\r\n"+T("Saved to","Gespeichert in","Файл")+"   "+path;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            box.Text=result;copy.Enabled=true;
            status=T("Test complete","Test beendet","Проверка завершена");
            Invalidate();
        }

        protected override void Dispose(bool disposing) {
            if(disposing && heading!=null) heading.Dispose();
            base.Dispose(disposing);
        }
    }

    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        using(var window=new ConnectionWindow())Application.Run(window);
    }
}
