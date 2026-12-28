using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class Mark {
 static void Main(){
 int[] sizes={16,24,32,48,64,128,256};
 using(var file=new BinaryWriter(File.Create("Stark.ico"))){
 file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)sizes.Length);
 int offset=6+16*sizes.Length;
 for(int k=0;k<sizes.Length;k++){
 int n=sizes[k];
 using(var b=new Bitmap(n,n))
 using(var g=Graphics.FromImage(b))
 using(var bg=new LinearGradientBrush(new Point(20,0),new Point(220,256),Color.FromArgb(26,54,79),Color.FromArgb(7,15,34)))
 using(var ink=new LinearGradientBrush(new Point(30,40),new Point(220,220),Color.FromArgb(110,255,213),Color.FromArgb(51,172,255))){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(n/256f,n/256f);
 var p=new GraphicsPath();p.AddArc(4,4,104,104,180,90);p.AddArc(148,4,104,104,270,90);p.AddArc(148,148,104,104,0,90);p.AddArc(4,148,104,104,90,90);p.CloseFigure();g.FillPath(bg,p);
 g.FillPolygon(ink,new Point[]{new Point(209,51),new Point(178,88),new Point(112,88),new Point(94,109),new Point(171,109),new Point(199,137),new Point(142,205),new Point(45,205),new Point(76,168),new Point(125,168),new Point(144,146),new Point(68,146),new Point(41,118),new Point(97,51)});
 if(n==256)b.Save("Stark.png",ImageFormat.Png);
 using(var m=new MemoryStream()){b.Save(m,ImageFormat.Png);var bytes=m.ToArray();file.BaseStream.Position=6+16*k;file.Write((byte)n);file.Write((byte)n);file.Write((ushort)0);file.Write((ushort)1);file.Write((ushort)32);file.Write(bytes.Length);file.Write(offset);file.BaseStream.Position=offset;file.Write(bytes);offset+=bytes.Length;}
 }
 }
 }
 }
}
