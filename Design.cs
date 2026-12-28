using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Setup {
    const int CanvasWidth = 876, CanvasHeight = 588;
    static Color C(string hex) { return ColorTranslator.FromHtml("#" + hex); }
    static bool dark = true;
    static Color Ink { get { return C(dark ? "F4F9FF" : "132B40"); } }
    static Color Body { get { return C(dark ? "C4D5E4" : "384E61"); } }
    static Color Paper { get { return C(dark ? "101C2B" : "FFFFFF"); } }
    static Color Accent { get { return C(dark ? "00DBF0" : "006D79"); } }
    static Color Line { get { return C(dark ? "314459" : "D3E1EB"); } }
    static Color Alert { get { return C(dark ? "FFB399" : "A32B1F"); } }
    static Color Quiet { get { return C(dark ? "AEBDD0" : "526A7F"); } }
    static Color Soft { get { return C(dark ? "1B2C40" : "ECF3F8"); } }
    static Color Success { get { return C(dark ? "6EE4BC" : "076A56"); } }
    static readonly Color Sky = C("00DBF0");
    static readonly Color Navy = C("050505");
    static readonly Color PanelColor = C("0A1827");
    readonly float zoom;
    Bitmap sidebar;
    readonly ToolTip tips = new ToolTip();

    static GraphicsPath Round(Rectangle r, int n) {
        var p = new GraphicsPath();
        int d = n * 2;
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Box(Graphics g, Rectangle r, int radius, Color fill, Color border) {
        using (var path = Round(r, radius))
        using (var brush = new SolidBrush(fill))
        using (var pen = new Pen(border)) {
            g.FillPath(brush, path);
            if (border.A != 0) g.DrawPath(pen, path);
        }
    }

    static Pen Stroke(Color color, float width) {
        return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }

    static void CopyText(Graphics g, string value, Font face, Rectangle area, Color color, bool center) {
        g.TextRenderingHint = face.Name=="PT Sans" ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat()) {
            if (center) {
                format.Alignment = format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
            }
            g.DrawString(value, face, brush, area, format);
        }
    }

    // GDI+ draws the two bundled faces in-process. Keep the underlying bytes
    // pinned for the lifetime of the process. Recreating private collections per
    // window can make GDI+ reuse stale family information across windows.
    sealed class PanelType : IDisposable {
        readonly PrivateFontCollection collection = new PrivateFontCollection();
        System.Runtime.InteropServices.GCHandle memory;
        readonly FontFamily family;
        readonly FontStyle weight;
        readonly System.Collections.Generic.List<Font> fonts = new System.Collections.Generic.List<Font>();

        public PanelType(string resource, bool heavy) {
            using (var stream = Resource(resource))
            using (var reader = new System.IO.BinaryReader(stream)) {
                byte[] data = reader.ReadBytes(checked((int)stream.Length));
                memory = System.Runtime.InteropServices.GCHandle.Alloc(data, System.Runtime.InteropServices.GCHandleType.Pinned);
                try {
                    collection.AddMemoryFont(memory.AddrOfPinnedObject(),data.Length);
                    var families = collection.Families;
                    if (families.Length == 1) family = families[0];
                } catch (ArgumentException) { family = null; }
                  catch (System.Runtime.InteropServices.ExternalException) { family = null; }
                if (family == null) {
                    // Older systems may disallow fonts loaded by applications.
                    family = new FontFamily("Arial");
                    weight = heavy ? FontStyle.Bold : FontStyle.Regular;
                }
            }
            AppDomain.CurrentDomain.ProcessExit += (s,e) => Dispose();
        }
        public Font At(float pixels) {
            foreach(var font in fonts) if (font.Size == pixels) return font;
            var result = new Font(family, pixels, weight, GraphicsUnit.Pixel);
            fonts.Add(result);
            return result;
        }
        public void Dispose() {
            if(!memory.IsAllocated) return;
            foreach(var font in fonts) font.Dispose();
            family.Dispose();
            collection.Dispose();
            memory.Free();
        }
    }
    static readonly PanelType display = new PanelType("RussoOne-Regular.ttf",true);
    static readonly PanelType reading = new PanelType("PT_Sans-Web-Regular.ttf",false);

    // Keep the 18-degree forward slope of the STARK stems at every DPI.
    // Fit by the actual ink bounds, including accents and Cyrillic descenders.
    static void Lettering(Graphics g, string text, Font font, RectangleF area, Color color, float weight) {
        using (var path = new GraphicsPath())
        using (var brush = new SolidBrush(color)) {
            path.AddString(text,font.FontFamily,(int)font.Style,font.Size,PointF.Empty,StringFormat.GenericTypographic);
            if(path.PointCount==0) return;
            var bounds = path.GetBounds();
            float k = Math.Min(1f, (area.Width - weight*2) / (bounds.Width*1.07f + .325f*bounds.Height));
            using(var slant = new Matrix(1.07f*k,0,-.325f*k,k,0,0)) path.Transform(slant);
            bounds = path.GetBounds();
            using(var offset = new Matrix()) {
                offset.Translate(area.Left + weight - bounds.Left, area.Top + (area.Height - bounds.Height)*.5f - bounds.Top);
                path.Transform(offset);
            }
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPath(brush,path);
            using(var stroke = Stroke(color,weight*k)) g.DrawPath(stroke,path);
            g.Restore(saved);
        }
    }

    sealed class CopyLabel : Label {
        internal bool heading;
        protected override void OnPaint(PaintEventArgs e) {
            if(heading) Lettering(e.Graphics,Text,Font,ClientRectangle,ForeColor,Font.Size*.019f);
            else CopyText(e.Graphics, Text, Font, ClientRectangle, ForeColor, false);
        }
    }

    enum Kind { Language, Theme, Main, Close, Probe, More }
    sealed class KeyButton : Button {
        internal Kind style;
        internal bool selected, forward;
        internal float zoom;
        bool over, down;
        public KeyButton() {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool hover = Enabled && over;
            bool probe = style == Kind.Probe;
            Color bg = probe ? PanelColor : Paper;
            Color fill = hover ? (dark ? C("273E55") : C("DBEDF8")) : bg;
            Color fg = Enabled && (hover || style == Kind.Close) ? Ink : Quiet;
            Color border = Color.Transparent;
            int left = 0, right = 0;
            if (style == Kind.Main && Enabled) {
                fill = down ? C(dark ? "00B5CC" : "101619") : hover ? C(dark ? "00EAFF" : "20272C") : Accent;
                fg = dark ? Navy : Color.White;
                if (forward) right = 24;
            } else if (style == Kind.Main) {
                fill = Soft;
            } else if (style == Kind.Language && selected) {
                fg = Accent;
            } else if (style == Kind.Probe) {
                fill = hover ? C("1B4766") : C("102C43");
                fg = Enabled ? C("00DBF0") : C("AABFD1");
                border = Enabled ? C("00DBF0") : C("2B465F");
                left = 34;
            } else if (style == Kind.Theme) {
                left = 23;
            } else if (style == Kind.More) {
                fg = Accent;
            }
            g.Clear(bg);
            int w = (int)Math.Round(Width / zoom), h = (int)Math.Round(Height / zoom);
            var state = g.Save();
            g.ScaleTransform(zoom, zoom);
            if (probe) Box(g,new Rectangle(1,1,w-2,h-2),8,fill,border);
            else if (style == Kind.Main) {
                using(var brush = new SolidBrush(fill))
                    g.FillPolygon(brush,new[]{new Point(16,0),new Point(w,0),new Point(w-16,h),new Point(0,h)});
            } else {
                if(hover) Box(g,new Rectangle(1,1,w-2,h-2),3,fill,Color.Transparent);
                if (style == Kind.Language && selected)
                    using(var brush=new SolidBrush(Accent)) g.FillRectangle(brush,12,h-4,w-24,2);
            }
            using (var p = Stroke(fg, 1.8f)) {
                if (probe) {
                    int y = h / 2;
                    g.DrawLines(p, new[] { new Point(15,y),new Point(20,y),new Point(23,y-7),
                        new Point(28,y+7),new Point(31,y),new Point(36,y) });
                } else if (style == Kind.Theme) {
                    g.TranslateTransform(19,h/2);
                    if (dark) {
                        g.DrawEllipse(p,-4,-4,8,8);
                        for (int i=0;i<8;i++) { g.DrawLine(p,6.6f,0,8.2f,0); g.RotateTransform(45); }
                    } else {
                        g.DrawArc(p,-8,-8,16,16,15,243);
                        g.DrawArc(p,-3,-12,14,14,73,170);
                    }
                } else if (right > 0) {
                    int y = h / 2;
                    g.DrawLine(p,w-42,y,w-28,y);
                    g.DrawLines(p,new[] { new Point(w-34,y-6),new Point(w-28,y),new Point(w-34,y+6) });
                }
            }
            g.Restore(state);
            CopyText(g,Text,Font,new Rectangle(Px(left),-1,Width-Px(left+right),Height),fg,true);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-Px(5),-Px(5)),fg,fill);
        }
        int Px(int n) { return (int)Math.Round(n * zoom); }
    }

    int Px(int n) { return (int)Math.Round(n * zoom); }
    Rectangle BoundsAt(int x,int y,int w,int h) {
        return Rectangle.FromLTRB(Px(x),Px(y),Px(x+w),Px(y+h));
    }

    Label LabelAt(int x,int y,int w,int h,float size,Color color,bool bold=false) {
        var c = new CopyLabel {
            AutoSize = false, Bounds = BoundsAt(x,y,w,h),
            Font = x < 298 ? new Font("Segoe UI",size*zoom,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel)
                           : (bold ? display : reading).At(size*zoom),
            ForeColor = color, BackColor = Color.Transparent, UseMnemonic = false
        };
        Controls.Add(c);
        return c;
    }

    KeyButton ButtonAt(string name,Kind style,int x,int y,int w,int h,int size) {
        var b = new KeyButton {
            Bounds=BoundsAt(x,y,w,h), Font=style==Kind.Probe ? new Font("Segoe UI",size*zoom,FontStyle.Bold,GraphicsUnit.Pixel) : display.At(size*zoom),
            Name=name, style=style, zoom=zoom
        };
        Controls.Add(b);
        return b;
    }

    void CacheSidebar() {
        sidebar = new Bitmap(Px(298),Px(CanvasHeight));
        using (var g = Graphics.FromImage(sidebar)) {
            g.Clear(Color.White);
            // Render the bevels, grid and lights above screen resolution even at small DPI.
            using (var scene=new Bitmap(298*3,CanvasHeight*3))
            using (var art=Graphics.FromImage(scene)) {
                art.Clear(Color.White);
                art.ScaleTransform(3f,3f);
                Artwork(art);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                using(var attr=new System.Drawing.Imaging.ImageAttributes()) {
                    attr.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(scene,new Rectangle(0,0,sidebar.Width,sidebar.Height),0,0,scene.Width,scene.Height,GraphicsUnit.Pixel,attr);
                }
            }
            g.ScaleTransform(zoom,zoom);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using (var data=Resource("Stark.png"))
            using (var mark=Image.FromStream(data)) {
                const float width=228f;
                float height=width*mark.Height/mark.Width;
                g.DrawImage(mark,new RectangleF(149-width/2,64-height/2,width,height));
            }
            using (var p = Stroke(Sky,1.8f)) {
                g.DrawArc(p,36,476,9,12,180,180);
                g.DrawRectangle(p,34,482,13,9);
            }
        }
    }

    const int StepY = 232, StepGap = 74;
    void DrawStep(Graphics g,int index,int y) {
        bool done=IsCompleteRow(index);
        bool active=IsActiveRow(index);
        bool failed=active && HasError && !testing;
        Color ink=failed?Alert:done?Success:Accent;
        var save = g.Save();
        g.TranslateTransform(353,y);
        using (var p=Stroke(ink,2.4f)) {
            if (failed) {
                g.DrawLines(p,new[]{new Point(-11,9),new Point(0,-11),new Point(11,9),new Point(-11,9)});
                g.DrawLine(p,0,-3,0,1); g.DrawLine(p,0,5,0,5.25f);
            } else if (done) {
                g.DrawLines(p,new[]{new Point(-10,0),new Point(-3,7),new Point(10,-7)});
            } else if (active) {
                g.DrawArc(p,-10,-10,20,20,spinAngle,265);
            } else {
                Lettering(g,"0"+(index+1),display.At(20),new RectangleF(-16,-16,34,32),ink,.3f);
            }
        }
        g.Restore(save);
    }

    protected override void OnPaintBackground(PaintEventArgs e) {
        base.OnPaintBackground(e);
        if (sidebar == null) return;
        var g=e.Graphics;
        var save=g.Save();
        g.DrawImageUnscaled(sidebar,0,0);
        g.ScaleTransform(zoom,zoom);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pane=new SolidBrush(Quiet))
            for(int j=0;j<4;j++) g.FillRectangle(pane,338+8*(j%2),31+8*(j/2),6.5f,6.5f);
        using(var pen=new Pen(Line)) {
            g.DrawLine(pen,338,70,836,70);
            g.DrawLine(pen,681,29,681,47);
            g.DrawLine(pen,338,195,836,195);
            g.DrawLine(pen,338,417,836,417);
            for(int j=1;j<3;j++) g.DrawLine(pen,338,195+j*StepGap,836,195+j*StepGap);
        }
        for(int i=0;i<3;i++) DrawStep(g,i,StepY+i*StepGap);
        if(stage>=0 && !testing) {
            using(var b=new SolidBrush(HasError?Alert:finished?Success:Accent))
                g.FillRectangle(b,338,416,Math.Max(6,498*stage/6),3);
        } else {
            using(var pen=Stroke(HasError && !testing?Alert:serverOk?Success:Quiet,1.6f)) {
                g.DrawEllipse(pen,339,445,16,16);
                if (serverOk) g.DrawLines(pen,new[]{new Point(343,453),new Point(346,456),new Point(351,450)});
                else {
                    g.DrawLine(pen,347,452,347,457);
                    g.DrawLine(pen,347,448,347,448.5f);
                }
            }
        }
        g.Restore(save);
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            spinner.Dispose(); tips.Dispose();
            if (sidebar != null) { sidebar.Dispose(); sidebar=null; }
        }
        base.Dispose(disposing);
    }
}
