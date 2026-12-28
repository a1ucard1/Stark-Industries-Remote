using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

partial class Setup {
    const int CanvasWidth = 876, CanvasHeight = 588;
    static Color C(string hex) { return ColorTranslator.FromHtml("#" + hex); }
    static bool dark = true;
    static Color Ink { get { return C(dark ? "F7FAFF" : "10273C"); } }
    static Color Body { get { return C(dark ? "CDDBEB" : "3D5368"); } }
    static Color Paper { get { return C(dark ? "101D2D" : "FAFCFF"); } }
    static Color Accent { get { return C(dark ? "73F2D5" : "006B61"); } }
    static Color Line { get { return C(dark ? "304256" : "D6E1EB"); } }
    static Color Alert { get { return C(dark ? "FFB8AB" : "A32B1F"); } }
    static Color Quiet { get { return C(dark ? "AFC6DB" : "50657A"); } }
    static Color Soft { get { return C(dark ? "1B3045" : "EAF1F6"); } }
    static readonly Color Mint = C("78F4D8");
    static readonly Color Navy = C("092333");
    static readonly Color PanelColor = C("112E45");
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
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var brush = new SolidBrush(color))
        using (var format = new StringFormat()) {
            if (center) {
                format.Alignment = format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
            }
            g.DrawString(value, face, brush, area, format);
        }
    }

    sealed class CopyLabel : Label {
        protected override void OnPaint(PaintEventArgs e) {
            CopyText(e.Graphics, Text, Font, ClientRectangle, ForeColor, false);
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
            Color bg = probe ? PanelColor : style == Kind.Language ? Soft : Paper;
            Color fill = hover ? (dark ? C("283D53") : C("DFEAF4")) : bg;
            Color fg = Enabled ? Ink : Quiet;
            Color border = Color.Transparent;
            int left = 0, right = 0;
            if (style == Kind.Main && Enabled) {
                fill = down ? C(dark ? "54D6BE" : "00524A") : hover ? C(dark ? "A0FFE9" : "007E70") : Accent;
                fg = dark ? Navy : Color.White;
                if (forward) right = 24;
            } else if (style == Kind.Main) {
                fill = Soft;
            } else if (style == Kind.Language && selected) {
                fill = dark ? C("2B4D60") : Color.White;
                fg = Accent;
                border = dark ? C("457485") : C("B2CDD2");
            } else if (style == Kind.Probe) {
                fill = hover ? C("214C60") : PanelColor;
                fg = Enabled ? Mint : C("BAD6E4");
                border = C("376273");
                left = 24;
            } else if (style == Kind.Theme) {
                left = 23;
                border = Line;
            } else if (style == Kind.More) {
                fg = Accent;
            }
            g.Clear(bg);
            int w = (int)Math.Round(Width / zoom), h = (int)Math.Round(Height / zoom);
            var state = g.Save();
            g.ScaleTransform(zoom, zoom);
            Box(g, new Rectangle(1,1,w-2,h-2), style == Kind.Language ? 7 : 10, fill, border);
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
                    g.DrawLine(p,w-36,y,w-22,y);
                    g.DrawLines(p,new[] { new Point(w-28,y-6),new Point(w-22,y),new Point(w-28,y+6) });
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
            Font = new Font("Segoe UI",size*zoom,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel),
            ForeColor = color, BackColor = Color.Transparent, UseMnemonic = false
        };
        Controls.Add(c);
        return c;
    }

    KeyButton ButtonAt(string name,Kind style,int x,int y,int w,int h,int size) {
        var b = new KeyButton {
            Bounds=BoundsAt(x,y,w,h), Font=new Font("Segoe UI",size*zoom,FontStyle.Bold,GraphicsUnit.Pixel),
            Name=name, style=style, zoom=zoom
        };
        Controls.Add(b);
        return b;
    }

    void CacheSidebar() {
        sidebar = new Bitmap(Px(298),Px(CanvasHeight));
        using (var g = Graphics.FromImage(sidebar)) {
            g.ScaleTransform(zoom,zoom);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(C("0B2034"));
            Artwork(g);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            using (var data=Resource("Stark.png"))
            using (var mark=Image.FromStream(data)) g.DrawImage(mark,25,30,54,54);
            Box(g,new Rectangle(19,404,260,163),16,PanelColor,C("2E4C62"));
            using (var p = Stroke(Mint,1.7f)) {
                g.DrawArc(p,40,477,9,12,180,180);
                g.DrawRectangle(p,38,483,13,9);
            }
        }
    }

    void DrawStep(Graphics g,int index,int y) {
        bool done=stage>=0 && index<CurrentRow;
        bool active=stage>=0 && index==CurrentRow;
        bool failed=active && HasError;
        Color fill = failed ? C(dark?"522C34":"FFE4DE")
                   : done || active ? C(dark?"164847":"D5F5EA")
                   : C(dark?"19384A":"E2F3F4");
        var save = g.Save();
        g.TranslateTransform(360,y);
        using (var b = new SolidBrush(fill)) g.FillEllipse(b,-21,-21,42,42);
        using (var p=Stroke(failed?Alert:Accent,2)) {
            if (failed) {
                g.DrawLine(p,0,-8,0,1); g.DrawLine(p,0,6,0,7);
            } else if (done) {
                g.DrawLines(p,new[]{new Point(-9,0),new Point(-3,6),new Point(9,-7)});
            } else if (active) {
                g.DrawArc(p,-11,-11,22,22,spinAngle,265);
            } else if (index==0) {
                g.DrawEllipse(p,-10,-10,20,20);g.DrawEllipse(p,-4,-10,8,20);g.DrawLine(p,-10,0,10,0);
            } else if (index==1) {
                g.DrawLine(p,0,-10,0,3);
                g.DrawLines(p,new[]{new Point(-5,-1),new Point(0,4),new Point(5,-1)});
                g.DrawLines(p,new[]{new Point(-9,4),new Point(-9,9),new Point(9,9),new Point(9,4)});
            } else {
                g.DrawRectangle(p,-10,-8,20,13);g.DrawLine(p,0,5,0,9);g.DrawLine(p,-5,9,5,9);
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
            for(int j=0;j<4;j++) g.FillRectangle(pane,340+9*(j%2),42+9*(j/2),7,7);
        Box(g,new Rectangle(671,30,163,40),10,Soft,Color.Transparent);
        using(var pen=new Pen(Line)) {
            g.DrawLine(pen,339,500,834,500);
            for(int j=0;j<2;j++)g.DrawLine(pen,360,264+j*68,360,283+j*68);
        }
        for(int i=0;i<3;i++) DrawStep(g,i,240+i*68);
        if(stage>=0) {
            Box(g,new Rectangle(339,417,495,5),2,Line,Color.Transparent);
            Box(g,new Rectangle(339,417,Math.Max(6,495*stage/6),5),2,HasError?Alert:Accent,Color.Transparent);
        } else {
            using(var pen=Stroke(HasError?Alert:Quiet,1.7f)) {
                g.DrawEllipse(pen,340,442,16,16);
                g.DrawLine(pen,348,449,348,454);g.DrawLine(pen,348,445,348,445.5f);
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
