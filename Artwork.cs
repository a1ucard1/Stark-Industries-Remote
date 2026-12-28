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
        using (var sky = new LinearGradientBrush(new Point(0,-1), new Point(0,589), C("0F2A43"), C("071629")))
            g.FillRectangle(sky, 0, 0, 298, 588);

        Glow(g, 150, 236, 240, 172, "067A9B", 115);
        Glow(g, 73, 226, 130, 100, "24BBB7", 45);
        var field = g.Save();
        g.TranslateTransform(149, 238);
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
                    Color line = Color.FromArgb(29 - System.Math.Abs(i)*4, C("76CCFD"));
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
        Trace(g, 298, 127, 238, 157, 238, 202, 200, 221);
        Trace(g, 298, 269, 264, 286, 264, 315, 203, 345, 170, 328);
        Trace(g, 62, 348, 109, 371, 139, 356, 139, 309);
        Junction(g, 42, 186); Junction(g, 34, 302);
        Junction(g, 238, 157); Junction(g, 264, 286); Junction(g, 109, 371);
        Glow(g, 148, 322, 128, 62, "020918", 204);

        for (int n = 2; n >= 0; n--) Rack(g, 149, 184 + 44*n, n==0);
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
        using (var p = new Pen(Color.FromArgb(143,C("33C5DB")),1.15f)) g.DrawLines(p,points);
    }

    static void Junction(Graphics g, int x, int y)
    {
        Glow(g,x,y,18,18,"1CF4ED",128);
        using (var p=new Pen(Color.FromArgb(160,C("3DE1E1")),1))
            g.DrawEllipse(p,x-6,y-6,12,12);
        g.FillEllipse(Brushes.Aquamarine,x-2.5f,y-2.5f,5,5);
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
                Colors = new[]{C("0B304F"),C("286B88"),C("174669"),C("123358"),C("185673"),C("0A203C"),C("081731"),C("103453"),C("0A2341")}
            };
            g.FillPath(metal,wall);
            using (var pen=new Pen(C("367B9D"),1f)) g.DrawPath(pen,wall);
            using (var surface=new LinearGradientBrush(new Point(-25,-56),new Point(24,56),C("307B9D"),C("113353")))
            using (var edge=new Pen(C("6DC7ED"),1.1f))
            {
                if(!top) {
                    var spacer=g.Save();
                    g.TranslateTransform(0,-7);g.ScaleTransform(.88f,.95f);
                    using(var beam=new Pen(C("53F8DC"),2.8f))g.DrawPath(beam,plate);
                    g.Restore(spacer);
                }
                g.FillPath(surface,plate);
                g.DrawPath(edge,plate);
            }
            if(top) Emblem(g);
        }
        using(var rail=new Pen(C("061B34"),8f))
        using(var signal=new Pen(C("4AF6DB"),2.5f))
        using(var grille=new Pen(C("061D39"),2f))
        {
            rail.StartCap=rail.EndCap=signal.StartCap=signal.EndCap=LineCap.Round;
            g.DrawLine(rail,18,56,81,24.5f);
            g.DrawLine(signal,21,54.5f,60,35);
            for (int n=0;n<3;n++) {
                float dx=67+5*n;
                g.FillEllipse(Brushes.CadetBlue,dx-1.25f,64-dx/2,2.5f,2.5f);
            }
            for(int n=0;n<7;n++) {
                float dx=-45+4*n;
                g.DrawLine(grille,dx,60+dx/2,dx,70+dx/2);
            }
            for(int n=0;n<3;n++) {
                float dx=-80+n*9, dy=65+dx/2;
                Glow(g,dx,dy,8,7,"48FFE6",140);
                g.FillEllipse(n==0?Brushes.Aquamarine:Brushes.LightSkyBlue,dx-2,dy-2,4,4);
            }
        }
        g.Restore(saved);
    }

    static void Emblem(Graphics g)
    {
        using(var trim=Plate(92))
        using(var rim=new Pen(Color.FromArgb(130,C("92DEF1")),.8f))g.DrawPath(rim,trim);
        Glow(g,0,0,68,31,"05EFD6",146);
        var state=g.Save();
        g.ScaleTransform(.42f,.24f);g.TranslateTransform(-128,-128);
        var s=new[]{new Point(209,51),new Point(178,88),new Point(112,88),new Point(94,109),new Point(171,109),new Point(199,137),new Point(142,205),new Point(45,205),new Point(76,168),new Point(125,168),new Point(144,146),new Point(68,146),new Point(41,118),new Point(97,51)};
        using(var ink=new LinearGradientBrush(new Point(35,45),new Point(202,214),C("ABFFF0"),C("30DEEF")))
        using(var baseInk=new SolidBrush(C("048C9F"))){
            g.TranslateTransform(0,10);g.FillPolygon(baseInk,s);
            g.TranslateTransform(0,-10);g.FillPolygon(ink,s);
        }
        g.Restore(state);
    }
}
