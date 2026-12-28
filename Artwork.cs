using System.Drawing;
using System.Drawing.Drawing2D;
partial class Setup
{
    // All coordinates are in the sidebar's logical pixel grid.
    static void Artwork(Graphics g)
    {
        var saved = g.Save();
        g.SetClip(new Rectangle(0, 0, 298, 588), CombineMode.Intersect);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // A single frosted backdrop carries the wordmark and the server.
        using (var sky = new LinearGradientBrush(new Point(0,-1),new Point(0,399),Color.White,C("ABCDE3"))) {
            sky.InterpolationColors = new ColorBlend {
                Positions = new[]{0f,.19f,.54f,1f},
                Colors = new[]{Color.White,C("FAFDFF"),C("DBEFFA"),C("95C4DF")}
            };
            g.FillRectangle(sky,0,0,298,398);
        }
        var field = g.Save();
        g.TranslateTransform(149, 239);
        using (var fine = new Pen(Color.FromArgb(21, C("8ADEFF")), .7f))
        {
            for (int i = -6; i <= 6; i++)
            {
                float y = i * 36;
                float length = (float)System.Math.Sqrt(System.Math.Max(0, 206*206 - y*y));
                if (length <= 0) continue;
                float x = length * .82f;
                using (var shade = new LinearGradientBrush(new PointF(-x-1,0), new PointF(x+1,0), Color.Transparent, Color.Transparent))
                {
                    Color line = Color.FromArgb(46 - System.Math.Abs(i)*7, C("459BCC"));
                    shade.InterpolationColors = new ColorBlend {
                        Positions = new[]{0f, .5f, 1f},
                        Colors = new[]{Color.FromArgb(0,line), line, Color.FromArgb(0,line)}
                    };
                    fine.Brush = shade;
                    g.DrawLine(fine, -x, y-x/2, x, y+x/2);
                    g.DrawLine(fine, -x, y+x/2, x, y-x/2);
                }
            }
        }
        g.Restore(field);

        // Traces wind behind the rack with a brighter pulse at each junction.
        Trace(g, 0, 165, 42, 186, 42, 221, 80, 240);
        Trace(g, 0, 250, 34, 267, 34, 302, 81, 326, 115, 309);
        Trace(g, 298, 125, 258, 145, 258, 192, 230, 206);
        Trace(g, 298, 269, 264, 286, 264, 315, 203, 345, 170, 328);
        Trace(g, 0, 340, 70, 375, 131, 344, 131, 309);
        Junction(g, 42, 186); Junction(g, 34, 302);
        Junction(g, 258, 145); Junction(g, 264, 286); Junction(g, 70, 375);
        Glow(g, 150, 308, 148, 73, "124875", 148);
        Glow(g, 149, 323, 100, 38, "092D51", 119);

        for (int n = 2; n >= 0; n--) Rack(g, 149, 178 + 44*n, n==0);

        // Echo the tapered rule above the lettering in the Stark wordmark.
        using (var ribbon = new LinearGradientBrush(new Point(-1,0),new Point(300,0),C("0878B5"),C("20BBF5")))
            g.FillPolygon(ribbon,new[]{new Point(0,394),new Point(298,351),new Point(298,400),new Point(0,400)});
        using (var lower = new SolidBrush(PanelColor))
            g.FillPolygon(lower,new[]{new Point(0,395),new Point(298,362),new Point(298,588),new Point(0,588)});
        g.Restore(saved);
    }

    static void Glow(Graphics g, float x, float y, float rx, float ry, string rgb, int alpha)
    {
        Color c = C(rgb);
        using (var ellipse = new GraphicsPath())
        {
            ellipse.AddEllipse(x-rx, y-ry, rx*2, ry*2);
            using (var b = new PathGradientBrush(ellipse))
            {
                b.CenterColor = Color.FromArgb(alpha, c);
                b.SurroundColors = new[]{Color.FromArgb(0, c)};
                b.Blend = new Blend {Positions = new[]{0f, .25f, .7f, 1f}, Factors = new[]{0f, .06f, .58f, 1f}};
                g.FillPath(b, ellipse);
            }
        }
    }

    static void Trace(Graphics g, params int[] xy)
    {
        var points = new Point[xy.Length/2];
        for (int i=0; i<points.Length; i++) points[i] = new Point(xy[2*i], xy[2*i+1]);
        using (var p = new Pen(Color.FromArgb(160,C("3C98C7")),1.15f)) g.DrawLines(p,points);
    }

    static void Junction(Graphics g, int x, int y)
    {
        using (var p=new Pen(C("60ACD3"),1.1f)) {
            g.FillEllipse(Brushes.AliceBlue,x-5,y-5,10,10);
            g.DrawEllipse(p,x-5,y-5,10,10);
        }
        using (var pin=new SolidBrush(C("099ACF"))) g.FillEllipse(pin,x-2.6f,y-2.6f,5.2f,5.2f);
    }

    // Rounded diamond plate in two-point projection.
    static GraphicsPath Plate(int radius)
    {
        var p = new GraphicsPath();
        int r=radius, h=r/2;
        p.AddLine(-r+10,-5,-10,-h+5);
        p.AddBezier(-10,-h+5,-3,-h+1,3,-h+1,10,-h+5);
        p.AddLine(10,-h+5,r-10,-5);
        p.AddBezier(r-10,-5,r-3,-2,r-3,2,r-10,5);
        p.AddLine(r-10,5,10,h-5);
        p.AddBezier(10,h-5,3,h-1,-3,h-1,-10,h-5);
        p.AddLine(-10,h-5,-r+10,5);
        p.AddBezier(-r+10,5,-r+3,2,-r+3,-2,-r+10,-5);
        p.CloseFigure();
        return p;
    }

    static void Rack(Graphics g, int x, int y, bool top)
    {
        var saved=g.Save();
        g.TranslateTransform(x,y);
        using (var wall=new GraphicsPath())
        using (var metal = new LinearGradientBrush(new Point(-102,0), new Point(102,0), Color.White,Color.Black))
        using (var plate=Plate(102))
        {
            wall.AddLine(-97,0,-97,25);
            wall.AddBezier(-97,25,-97,28,-95,30,-92,31);
            wall.AddLine(-92,31,-10,72);
            wall.AddBezier(-10,72,-3,76,3,76,10,72);
            wall.AddLine(10,72,92,31);
            wall.AddBezier(92,31,95,30,97,28,97,25);
            wall.AddLine(97,25,97,0);wall.CloseFigure();
            metal.InterpolationColors = new ColorBlend {
                Positions = new[]{0f,.05f,.1f,.42f,.5f,.56f,.91f,.96f,1f},
                Colors = new[]{C("324962"),C("657D97"),C("40576F"),C("293F57"),C("3F5871"),C("13273D"),C("0C2036"),C("1A354E"),C("152C43")}
            };
            g.FillPath(metal,wall);
            using (var pen=new Pen(C("1E4666"),1f)) g.DrawPath(pen,wall);
            using (var surface=new LinearGradientBrush(new Point(-25,-56),new Point(24,56),top ? Color.White : C("BBDEFA"),top ? C("B8D7E9") : C("6595BB")))
            using (var edge=new Pen(C("F8FDFF"),1.15f))
            {
                g.FillPath(surface,plate);
                g.DrawPath(edge,plate);
            }
            if(top) Emblem(g);
        }
        using(var rail=new Pen(C("061B34"),8f))
        using(var signal=new Pen(C("48D4FF"),2.7f))
        using(var grille=new Pen(C("0C2239"),2.2f))
        {
            rail.StartCap=rail.EndCap=signal.StartCap=signal.EndCap=LineCap.Round;
            g.DrawLine(rail,18,56,81,24.5f);
            g.DrawLine(signal,21,54.5f,60,35);
            for (int n=0;n<3;n++) {
                float dx=67+5*n;
                g.FillEllipse(Brushes.SteelBlue,dx-1.25f,64-dx/2,2.5f,2.5f);
            }
            for(int n=0;n<7;n++) {
                float dx=-45+4*n;
                g.DrawLine(grille,dx,60+dx/2,dx,70+dx/2);
            }
            for(int n=0;n<3;n++) {
                float dx=-80+n*9, dy=65+dx/2;
                Glow(g,dx,dy,8,7,"44DBFF",180);
                g.FillEllipse(n==0?Brushes.White:Brushes.DeepSkyBlue,dx-2,dy-2,4,4);
            }
        }
        g.Restore(saved);
    }

    static void Emblem(Graphics g)
    {
        using(var trim=Plate(93))
        using(var rim=new Pen(Color.FromArgb(153,C("7CABCB")),.85f))g.DrawPath(rim,trim);
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        using(var data=Resource("Stark.png"))
        using(var logo=Image.FromStream(data))
            g.DrawImage(logo,new Rectangle(-39,-20,78,40),0,6,127,127,GraphicsUnit.Pixel);
        g.Restore(state);
    }
}
