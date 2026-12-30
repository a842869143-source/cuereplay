using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // Normalized image rectangles, never window coordinates. All previews and exports
    // use the same opaque replacement. Undo is possible until the original board is cleared.
    internal sealed class Redaction
    {
        private readonly List<Rect> masks = new List<Rect>();
        public int Count { get { return masks.Count; } }
        internal Rect[] Areas { get { return masks.ToArray(); } }
        public const int Limit = 24;
        public void Reset() { masks.Clear(); }
        public void Undo() { if (masks.Count != 0) masks.RemoveAt(masks.Count - 1); }

        public bool Add(Rect rect)
        {
            rect.Intersect(new Rect(0, 0, 1, 1));
            if (masks.Count >= Limit || rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0) return false;
            masks.Add(rect);
            return true;
        }

        public BitmapSource Render(Frame frame, int maxWidth)
        {
            if (masks.Count == 0) return frame.View(maxWidth);
            var original = frame.View(maxWidth);
            int w = original.PixelWidth, h = original.PixelHeight;
            var layer = new DrawingVisual();
            using (var dc = layer.RenderOpen())
            {
                dc.DrawImage(original, new Rect(0, 0, w, h));
                foreach (var mask in masks)
                {
                    double left = Math.Floor(mask.X * w) - 2;
                    double top = Math.Floor(mask.Y * h) - 2;
                    double right = Math.Ceiling(mask.Right * w) + 2;
                    double bottom = Math.Ceiling(mask.Bottom * h) + 2;
                    dc.DrawRectangle(Brushes.Black, null, new Rect(left, top, right-left, bottom-top));
                }
            }
            var flat = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            flat.Render(layer);
            flat.Freeze();
            return flat;
        }

        public static Rect ContentRect(double w, double h, double imageW, double imageH)
        {
            if (w <= 0 || h <= 0 || imageW <= 0 || imageH <= 0) return Rect.Empty;
            var scale = Math.Min(w / imageW, h / imageH);
            return new Rect((w - imageW * scale) / 2, (h - imageH * scale) / 2,
                             imageW * scale, imageH * scale);
        }

        // Use the same covered pixels as preview. Sample the marked area at the
        // original aspect ratio, even when the source was resized during capture.
        public byte[] Signature(Frame frame, Rect region, int widthLimit=640)
        {
            region.Intersect(new Rect(0, 0, 1, 1));
            if (region.IsEmpty || region.Width <= 0 || region.Height <= 0)
                throw new ArgumentOutOfRangeException("region");
            var pixels = new FormatConvertedBitmap(Render(frame, widthLimit), PixelFormats.Bgr32, null, 0);
            int w = pixels.PixelWidth, h = pixels.PixelHeight;
            int left = Math.Min(w-1, (int)(region.X * w));
            int top = Math.Min(h-1, (int)(region.Y * h));
            int width = Math.Max(1, Math.Min(w, (int)Math.Ceiling(region.Right * w)) - left);
            int height = Math.Max(1, Math.Min(h, (int)Math.Ceiling(region.Bottom * h)) - top);
            byte[] crop = new byte[4 * width * height];
            pixels.CopyPixels(new Int32Rect(left,top,width,height), crop, 4*width, 0);
            byte[] signature = new byte[24*14*3];
            int next = 0;
            for (int y = 0; y < 14; y++)
            for (int x = 0; x < 24; x++)
            {
                int x1 = x * width / 24, x2 = Math.Max(x1+1, (x+1)*width/24);
                int y1 = y * height / 14, y2 = Math.Max(y1+1, (y+1)*height/14);
                int r = 0, g = 0, b = 0, total = (x2-x1)*(y2-y1);
                for (int py = y1; py < y2; py++)
                for (int px = x1; px < x2; px++)
                {
                    int offset = (py * width + px) * 4;
                    r += crop[offset+2]; g += crop[offset+1]; b += crop[offset];
                }
                signature[next++] = (byte)(r/total);
                signature[next++] = (byte)(g/total);
                signature[next++] = (byte)(b/total);
            }
            return signature;
        }
    }
}
