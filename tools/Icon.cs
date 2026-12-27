using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class IconMaker
{
    // Draw each icon at its destination size. Small shell and title-bar icons need a wider stroke.
    private static Bitmap Draw(int size)
    {
        var image = new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(image))
        using (var tile = new GraphicsPath())
        using (var bg = new LinearGradientBrush(new Rectangle(0,0,256,256),
            Color.FromArgb(255,219,148), Color.FromArgb(255,180,75), 62f))
        using (var ink = new SolidBrush(Color.FromArgb(38,28,20)))
        using (var pen = new Pen(ink, size <= 24 ? 21 : 17))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size/256f,size/256f);
            tile.AddArc(4,4,110,110,180,90);
            tile.AddArc(142,4,110,110,270,90);
            tile.AddArc(142,142,110,110,0,90);
            tile.AddArc(4,142,110,110,90,90);
            tile.CloseFigure();
            g.FillPath(bg,tile);
            pen.StartCap = pen.EndCap = LineCap.Round;
            g.DrawArc(pen,48,48,160,160,-143,253);
            g.FillPolygon(ink,new PointF[] { new PointF(47,47),new PointF(48,104),new PointF(106,100) });
            using (var play = new GraphicsPath())
            {
                play.AddBezier(117,98,117,91,122,89,128,93);
                play.AddLine(128,93,173,121);
                play.AddBezier(173,121,180,125,180,131,173,135);
                play.AddLine(173,135,128,163);
                play.AddBezier(128,163,122,167,117,165,117,158);
                play.CloseFigure();
                g.FillPath(ink,play);
            }
            pen.Width = size <= 24 ? 17 : 14;
            g.DrawLine(pen,49,144,49,164);
            g.DrawLine(pen,78,130,78,185);
        }
        return image;
    }

    private static void Main()
    {
        var sizes = new[] {16,24,32,48,64,128,256};
        var blobs = new List<byte[]>();
        foreach (int size in sizes)
        {
            using (var image = Draw(size))
            using (var buffer = new MemoryStream())
            {
                image.Save(buffer,ImageFormat.Png);
                blobs.Add(buffer.ToArray());
                if (size == 256) File.WriteAllBytes(@"build\Logo.png",buffer.ToArray());
            }
        }
        using (var icon = new BinaryWriter(File.Create(@"build\CueReplay.ico")))
        {
            icon.Write((short)0); icon.Write((short)1); icon.Write((short)sizes.Length);
            int offset = 6 + 16*sizes.Length;
            for (int i=0; i<sizes.Length; i++)
            {
                byte unit = (byte)(sizes[i] % 256);
                icon.Write(new byte[] {unit,unit,0,0,1,0,32,0});
                icon.Write(blobs[i].Length);
                icon.Write(offset);
                offset += blobs[i].Length;
            }
            foreach (byte[] blob in blobs) icon.Write(blob);
        }
    }
}
