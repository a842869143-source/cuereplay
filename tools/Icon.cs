using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class IconMaker
{
    private static void Main()
    {
        using (var image = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(image))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = new GraphicsPath())
            using (var bg = new SolidBrush(Color.FromArgb(30,92,216)))
            {
                shape.AddArc(4,4,100,100,180,90);
                shape.AddArc(152,4,100,100,270,90);
                shape.AddArc(152,152,100,100,0,90);
                shape.AddArc(4,152,100,100,90,90);
                shape.CloseFigure();
                g.FillPath(bg, shape);
            }
            using (var pen = new Pen(Color.White, 19))
            {
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, 43, 40, 168, 168, -139, 285);
            }
            g.FillPolygon(Brushes.White, new Point[] { new Point(40,35),new Point(104,85),new Point(40,104) });
            using (var sun = new SolidBrush(Color.FromArgb(255,208,91)))
                g.FillPolygon(sun, new Point[] { new Point(109,86), new Point(174,125), new Point(109,165) });
            using (var line = new Pen(Color.White, 14))
            {
                line.StartCap = line.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++) g.DrawLine(line, 42+i*23, 143-i*5, 42+i*23, 173+i*13);
            }
            image.Save(@"build\Logo.png", ImageFormat.Png);
            using (var stream = new MemoryStream())
            using (var icon = new BinaryWriter(File.Create(@"build\CueReplay.ico")))
            {
                image.Save(stream, ImageFormat.Png);
                icon.Write(new byte[] { 0,0,1,0,1,0, 0,0,0,0,1,0,32,0 });
                icon.Write((int)stream.Length);
                icon.Write(22);
                icon.Write(stream.ToArray());
            }
        }
    }
}
