using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Stark.png is the original wordmark. Only the round emblem fits a Windows icon.
class Mark {
    static readonly Rectangle Emblem = new Rectangle(0,6,127,127);
    static readonly int[] Sizes = {16,24,32,48,64,128,256};

    static byte[] Frame(Bitmap symbol,int size) {
        using (var bitmap = new Bitmap(size,size,PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bitmap))
        using (var data = new MemoryStream()) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(size/136f,size/136f);
            // White backing keeps the negative space and grey dot legible on dark desktops.
            g.FillEllipse(Brushes.White,1,1,134,134);
            g.FillEllipse(Brushes.White,73,1,62,62);
            g.DrawImage(symbol,new RectangleF(4.5f,4.5f,127,127));
            // .NET Framework Icon.ToBitmap expects a DIB for ordinary icon sizes.
            if (size==256) bitmap.Save(data,ImageFormat.Png);
            else WriteDib(bitmap,data);
            return data.ToArray();
        }
    }

    static void WriteDib(Bitmap image,Stream data) {
        int n=image.Width, stride=((n+31)/32)*4;
        var mask=new byte[n*stride];
        using (var output=new BinaryWriter(data,System.Text.Encoding.UTF8,true)) {
            output.Write(40);  // BITMAPINFOHEADER
            output.Write(n);
            output.Write(n*2); // colour plane and one-bit transparency mask
            output.Write((ushort)1);
            output.Write((ushort)32);
            output.Write(0);
            output.Write(n*n*4);
            for(int i=0;i<4;i++) output.Write(0);
            for(int row=0;row<n;row++) {
                for(int x=0;x<n;x++) {
                    var pixel=image.GetPixel(x,n-1-row);
                    output.Write(pixel.ToArgb());
                    if(pixel.A==0) mask[row*stride+x/8]|=(byte)(0x80>>(x%8));
                }
            }
            output.Write(mask);
        }
    }

    static void Main() {
        using (var logo = new Bitmap("Stark.png"))
        using (var symbol = logo.Clone(Emblem,PixelFormat.Format32bppArgb))
        using (var file = new BinaryWriter(File.Create("Stark.ico"))) {
            file.Write((ushort)0);
            file.Write((ushort)1);
            file.Write((ushort)Sizes.Length);
            int offset = 6 + 16 * Sizes.Length;
            for (int k=0;k<Sizes.Length;k++) {
                int n = Sizes[k];
                byte[] bytes = Frame(symbol,n);
                file.BaseStream.Position = 6 + 16*k;
                file.Write((byte)(n==256 ? 0 : n));
                file.Write((byte)(n==256 ? 0 : n));
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)32);
                file.Write(bytes.Length);
                file.Write(offset);
                file.BaseStream.Position = offset;
                file.Write(bytes);
                offset += bytes.Length;
            }
        }
    }
}
