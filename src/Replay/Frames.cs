using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // The rolling buffer owns compressed stills only. No paths or window titles.
    internal sealed class Frame
    {
        public readonly long Ms;
        public readonly byte[] Encoded;
        public readonly byte[] Signature;
        public readonly int Width;
        public readonly int Height;
        internal readonly string OriginalStamp;

        private Frame(long ms, byte[] encoded, byte[] signature, int width, int height, string originalStamp=null)
        {
            Ms = ms;
            Encoded = encoded;
            Signature = signature;
            Width = width;
            Height = height;
            OriginalStamp = originalStamp;
        }

        private static readonly ImageCodecInfo Codec =
            ImageCodecInfo.GetImageEncoders().First(x => x.FormatID == ImageFormat.Jpeg.Guid);

        internal static Frame FromImage(Image source, long ms, bool lossless=false)
        {
            double scale = Math.Min(1, Math.Min(1280.0 / source.Width, 800.0 / source.Height));
            int w = Math.Max(1, (int)Math.Round(scale * source.Width));
            int h = Math.Max(1, (int)Math.Round(scale * source.Height));
            using (var image = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            using (var tiny = new Bitmap(24, 14, PixelFormat.Format24bppRgb))
            using (var stream = new MemoryStream())
            using (var options = new EncoderParameters(1))
            {
                using (var g = Graphics.FromImage(image))
                {
                    g.Clear(Color.FromArgb(17, 38, 54));
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(source, new Rectangle(0, 0, w, h));
                }
                using (var g = Graphics.FromImage(tiny))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(image, new Rectangle(0, 0, tiny.Width, tiny.Height));
                }
                byte[] signature = new byte[tiny.Width * tiny.Height * 3];
                int i = 0;
                for (int y = 0; y < tiny.Height; ++y)
                for (int x = 0; x < tiny.Width; ++x)
                {
                    var c = tiny.GetPixel(x, y);
                    signature[i++] = c.R;
                    signature[i++] = c.G;
                    signature[i++] = c.B;
                }
                if (lossless) image.Save(stream,ImageFormat.Png);
                else
                {
                    options.Param[0] = new EncoderParameter(Encoder.Quality, 87L);
                    image.Save(stream, Codec, options);
                }
                return new Frame(ms, stream.ToArray(), signature, w, h);
            }
        }

        // Joined screenshot batches share the sampled pixels. Only the sequence number changes.
        internal Frame WithOrdinal(int ordinal)
        {
            return Ms == ordinal ? this : new Frame(ordinal, Encoded, Signature, Width, Height, OriginalStamp);
        }

        // A guide only carries flattened images. Use their visible time labels but
        // never use them for ordering or as playback timestamps.
        internal Frame WithStamp(string value)
        {
            return new Frame(Ms,Encoded,Signature,Width,Height,value);
        }

        public BitmapImage View(int width)
        {
            using (var stream = new MemoryStream(Encoded, false))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = Math.Min(width, Width);
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        public double Difference(Frame other)
        {
            return Distance(Signature, other.Signature);
        }

        public static double Distance(byte[] a, byte[] b)
        {
            long sum = 0;
            for (int i = 0; i < a.Length; ++i) sum += Math.Abs(a[i] - b[i]);
            return sum / (255.0 * a.Length);
        }

        // Normalize JPEG orientation before discarding metadata. Ignore absent or malformed tags.
        private static RotateFlipType Orientation(BitmapFrame frame)
        {
            try
            {
                var metadata = frame.Metadata as BitmapMetadata;
                object tag = metadata == null ? null : metadata.GetQuery("/app1/ifd/{ushort=274}");
                if (tag is ushort)
                {
                    switch ((ushort)tag)
                    {
                        case 2: return RotateFlipType.RotateNoneFlipX;
                        case 3: return RotateFlipType.Rotate180FlipNone;
                        case 4: return RotateFlipType.RotateNoneFlipY;
                        case 5: return RotateFlipType.Rotate90FlipX;
                        case 6: return RotateFlipType.Rotate90FlipNone;
                        case 7: return RotateFlipType.Rotate270FlipX;
                        case 8: return RotateFlipType.Rotate270FlipNone;
                    }
                }
            }
            catch (NotSupportedException) { }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }
            catch (FormatException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            return RotateFlipType.RotateNoneFlipNone;
        }

        public static Frame Import(string path, long ordinal)
        {
            // Read local PNG/JPEG only. Decode with a size bound and drop metadata on re-encode.
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length < 8 || stream.Length > 32 * 1024 * 1024)
                    throw new InvalidDataException("Image file size");
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation,
                                                   BitmapCacheOption.None);
                if (!(decoder is PngBitmapDecoder || decoder is JpegBitmapDecoder))
                    throw new InvalidDataException("Use JPEG or PNG");
                var first = decoder.Frames[0];
                if ((long)first.PixelWidth * first.PixelHeight > 32000000 ||
                    first.PixelWidth > 12000 || first.PixelHeight > 12000)
                    throw new InvalidDataException("Image dimensions");
                var transform = decoder is JpegBitmapDecoder ? Orientation(first) : RotateFlipType.RotateNoneFlipNone;
                stream.Position = 0;
                using (var image = Image.FromStream(stream, false, true))
                {
                    if (transform != RotateFlipType.RotateNoneFlipNone) image.RotateFlip(transform);
                    return FromImage(image, ordinal);
                }
            }
        }
    }

    internal sealed class Ring
    {
        public const int Duration = 12000;
        public const int MaximumFrames = 48;
        public const int MaximumBytes = 24 * 1024 * 1024;
        private readonly Queue<Frame> items = new Queue<Frame>();
        private int bytes;

        public void Push(Frame frame)
        {
            lock (items)
            {
                items.Enqueue(frame);
                bytes += frame.Encoded.Length;
                Trim(frame.Ms);
            }
        }

        private void Trim(long now)
        {
            while (items.Count > 0 && (items.Count > MaximumFrames || bytes > MaximumBytes ||
                                      now - items.Peek().Ms > Duration))
                bytes -= items.Dequeue().Encoded.Length;
        }

        public Frame[] Snapshot(long now)
        {
            lock (items) { Trim(now); return items.ToArray(); }
        }

        public int Count(long now)
        {
            lock (items) { Trim(now); return items.Count; }
        }

        public void Clear()
        {
            lock (items) { items.Clear(); bytes = 0; }
        }
    }

    internal sealed class Board
    {
        public readonly Frame[] Frames;
        public readonly long End;
        public readonly bool Imported;
        public readonly bool Video;
        public readonly int[] Picks;
        public int Selected;
        public bool Empty { get { return Frames.Length == 0; } }

        public Board(Frame[] frames, long end, bool imported, bool video = false)
        {
            Frames = frames;
            End = end;
            Imported = imported;
            Video = video;
            Picks = Choose(frames);
            Selected = Picks.Length >= 3 ? 1 : 0;
        }

        // A small notice can be lost when averaging a whole screen. Compare the most
        // changed 2 x 2 area of the 24 x 14 signature with both ends of the clip.
        // Smooth motion and persistent changes are handled by the global score below.
        private static double LocalChange(byte[] first, byte[] middle, byte[] last)
        {
            var sums = new int[24];
            int peak = 0;
            for (int y = 0; y < 14; ++y)
            {
                int previous = 0;
                for (int x = 0; x < 24; ++x)
                {
                    int before = 0, after = 0;
                    for (int i = (24*y+x)*3, stop = i+3; i < stop; i++)
                    {
                        before += Math.Abs(middle[i] - first[i]);
                        after += Math.Abs(middle[i] - last[i]);
                    }
                    int value = Math.Min(before,after);
                    int column = sums[x] + value;
                    if (x != 0 && y != 0) peak = Math.Max(peak, previous + column);
                    previous = column;
                    sums[x] = value;
                }
            }
            return peak / (4.0 * 3 * 255);
        }

        // Keep the end. A temporal prior breaks ties for static scenes. This does not infer events.
        public static int[] Choose(Frame[] frames)
        {
            return PickSignatures(frames.Select(f => f.Signature).ToArray());
        }

        public static int[] PickSignatures(byte[][] data)
        {
            int n = data.Length;
            if (n <= 3) return Enumerable.Range(0, n).ToArray();
            int last = n - 1, a = 0, b = last / 2;
            double score = double.NegativeInfinity;
            var endDiff = data.Select(s => Frame.Distance(s, data[last])).ToArray();
            // On nearly static UI, even a small colored indicator can be useful.
            // Keep a low floor so quantization noise cannot outweigh all spacing.
            double timingWeight = Math.Min(.12, .015 + 2 * endDiff.Max());
            for (int j = 1; j < last; j++)
            {
                double local = LocalChange(data[0],data[j],data[last]);
                for (int i = 0; i < j; i++)
                {
                    double ab = Frame.Distance(data[i],data[j]);
                    double diversity = Math.Min(ab, endDiff[j]) + .45 * (ab + endDiff[i] + endDiff[j]);
                    double spread = (j - i) * (last - j) * 4.0 / (last * last);
                    double v = diversity + timingWeight * spread + .45 * local;
                    if (v > score) { score = v; a = i; b = j; }
                }
            }
            return new[] { a, b, last };
        }

        // Preserve the original first choice. Give one of the two alternatives
        // to a short-lived change if it is distinct from what is already shown.
        public static int[][] Alternatives(byte[][] data)
        {
            return Alternatives(data, true);
        }

        internal static int[][] Alternatives(byte[][] data, bool includeBrief)
        {
            var first = PickSignatures(data);
            var options = new List<int[]> { first };
            int last = data.Length-1;
            if (last <= 2) return options.ToArray();
            var seen = new HashSet<int>(first) { 0 };
            if (includeBrief)
            {
                int flash = BriefChange(data, seen);
                if (flash > 0)
                {
                    options.Add(new[] { 0, flash, last });
                    seen.Add(flash);
                }
            }
            while (options.Count < 3)
            {
                int chosen = -1;
                double best = .018; // Ignore small changes such as JPEG rounding.
                for (int i = 1; i < last; i++)
                {
                    if (seen.Contains(i)) continue;
                    double novelty = 1;
                    foreach (int j in seen) novelty = Math.Min(novelty, Frame.Distance(data[i], data[j]));
                    if (novelty > best) { chosen = i; best = novelty; }
                }
                if (chosen < 0) break;
                options.Add(new[] {0, chosen, last});
                seen.Add(chosen);
            }
            return options.ToArray();
        }

        // A switch stays changed. A flash changes and then goes back. For each
        // RGB component, (|a-b| + |b-c| - |a-c|) / 2 is the distance of b
        // outside the interval between its neighbours. A linear fade scores zero.
        // Cache pair distances across the small window instead of decoding again.
        private static int BriefChange(byte[][] data, HashSet<int> seen)
        {
            int n = data.Length, span = Math.Min(6, Math.Max(1, n / 4));
            var dist = new double[n, n];
            for (int i = 0; i < n; ++i)
            for (int j = i + 1; j < n && j <= i + span + 1; ++j)
                dist[i,j] = Frame.Distance(data[i], data[j]);

            int choice = -1;
            double best = .018;
            for (int i = 1; i < n - 1; ++i)
            {
                if (seen.Contains(i) || seen.Any(j => Frame.Distance(data[i], data[j]) <= .018)) continue;
                for (int a = Math.Max(0, i-span); a < i; ++a)
                for (int c = i+1; c < n && c-a <= span+1; ++c)
                {
                    double score = (dist[a,i] + dist[i,c] - dist[a,c]) / (2 + .12 * (c-a-2));
                    if (score > best) { choice = i; best = score; }
                }
            }
            return choice;
        }

        public void Move(int index)
        {
            if (Empty) return;
            int low = Selected == 0 ? 0 : Picks[Selected - 1] + 1;
            int high = Selected == Picks.Length - 1 ? Frames.Length - 1 : Picks[Selected + 1] - 1;
            Picks[Selected] = Math.Min(high, Math.Max(low, index));
        }

        public string Stamp(int index)
        {
            if (Imported && Frames[index].OriginalStamp!=null) return Frames[index].OriginalStamp;
            if (Imported) return "#" + (index + 1);
            if (Video) return TimeSpan.FromMilliseconds(Frames[index].Ms).ToString(@"mm\:ss\.ff");
            long ms = Math.Max(0, End - Frames[index].Ms);
            return (ms < 5 ? "" : "−") + (ms / 1000.0).ToString("0.00",
                System.Globalization.CultureInfo.InvariantCulture) + " s";
        }
    }
}
