using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // Both inputs have already been flattened by Redaction.Render. Keep only
    // the luminance and largest channel change, at the first frame's resolution.
    // Threshold scrubbing reuses the output buffer without decoding either frame.
    internal sealed class DifferenceMap
    {
        internal const int DefaultThreshold = 12;
        private const int Outside = unchecked((int)0xff0a0d11);
        private static readonly int[] background = new int[256], highlights = new int[256];
        private readonly int[] samples, output;
        private readonly WriteableBitmap image;
        private readonly int peak;
        private int last = -1;

        static DifferenceMap()
        {
            for (int i = 0; i < 256; ++i)
            {
                background[i] = ColorAt(i * 48 >> 8, i * 65 >> 8, i * 82 >> 8);
                highlights[i] = ColorAt(255, 154 + (i * 71 >> 8), 36 + (i * 100 >> 8));
            }
        }

        private static int ColorAt(int r, int g, int b)
        {
            return unchecked((int)0xff000000) | (r << 16) | (g << 8) | b;
        }

        internal DifferenceMap(BitmapSource first, BitmapSource second, Rect[] masks)
        {
            int width = first.PixelWidth, height = first.PixelHeight;
            var target = Redaction.ContentRect(width, height, second.PixelWidth, second.PixelHeight);
            byte[] a = Read(first, width, height, new Rect(0, 0, width, height));
            byte[] b = Read(second, width, height, target);
            image = new WriteableBitmap(width, height, 96, 96, PixelFormats.Pbgra32, null);
            samples = new int[width * height];
            output = new int[samples.Length];
            for (int i = 0, p = 0; i < samples.Length; ++i, p += 4)
            {
                // Exclude the unused bands and antialiased edge of the centered
                // second frame. Comparing those to the first invents differences.
                if (b[p+3] != 255) { samples[i] = -1; continue; }
                int change = Math.Max(Math.Abs(a[p] - b[p]), Math.Max(
                    Math.Abs(a[p+1] - b[p+1]), Math.Abs(a[p+2] - b[p+2])));
                int tone = (54 * a[p+2] + 183 * a[p+1] + 19 * a[p]) >> 8;
                samples[i] = (change << 8) | tone;
            }
            // Aspect ratios and source resolutions may differ. Suppress the
            // union of both opaque covers so even a shifted mask stays black.
            foreach (Rect mask in masks)
            {
                Cover(mask, first, new Rect(0, 0, width, height));
                Cover(mask, second, target);
            }
            foreach (int sample in samples) peak = Math.Max(peak, sample >> 8);
        }

        private static byte[] Read(BitmapSource source, int width, int height, Rect target)
        {
            if (source.PixelWidth != width || source.PixelHeight != height)
            {
                var visual = new DrawingVisual();
                RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
                using (var dc = visual.RenderOpen()) dc.DrawImage(source, target);
                var fitted = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                fitted.Render(visual);
                source = fitted;
            }
            if (source.Format != PixelFormats.Pbgra32)
                source = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            byte[] data = new byte[width * height * 4];
            source.CopyPixels(data, width * 4, 0);
            return data;
        }

        private void Cover(Rect area, BitmapSource source, Rect target)
        {
            double scaleX = target.Width / source.PixelWidth, scaleY = target.Height / source.PixelHeight;
            int x1 = Math.Max(0, (int)Math.Floor(target.Left + (Math.Floor(area.Left * source.PixelWidth) - 2) * scaleX));
            int x2 = Math.Min(image.PixelWidth, (int)Math.Ceiling(target.Left + (Math.Ceiling(area.Right * source.PixelWidth) + 2) * scaleX));
            int y1 = Math.Max(0, (int)Math.Floor(target.Top + (Math.Floor(area.Top * source.PixelHeight) - 2) * scaleY));
            int y2 = Math.Min(image.PixelHeight, (int)Math.Ceiling(target.Top + (Math.Ceiling(area.Bottom * source.PixelHeight) + 2) * scaleY));
            for (int y = y1; y < y2; ++y) Array.Clear(samples, y * image.PixelWidth + x1, x2 - x1);
        }

        internal bool HasChanges(int threshold) { return peak * 100 > threshold * 255; }

        internal BitmapSource At(int threshold)
        {
            if (threshold < 0 || threshold > 100) throw new ArgumentOutOfRangeException("threshold");
            if (last != threshold)
            {
                int cutoff = threshold * 255 / 100;
                for (int i = 0; i < samples.Length; ++i)
                {
                    int value = samples[i], change = value >> 8;
                    output[i] = value < 0 ? Outside : change > cutoff ? highlights[change] : background[value & 255];
                }
                image.WritePixels(new Int32Rect(0, 0, image.PixelWidth, image.PixelHeight), output, image.PixelWidth * 4, 0);
                last = threshold;
            }
            return image;
        }
    }
}
