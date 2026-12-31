using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal enum IntakeIssue { None, Unsupported, TooMany, VideoAlone, GuideAlone, GuideFormat, LocalOnly, Size, Clipboard }

    // A short-lived request. Only re-encoded stills survive on the board.
    internal sealed class IntakeFiles
    {
        internal const int Limit = 12;
        internal readonly string[] Paths;
        private readonly BitmapSource clipboard;
        internal readonly bool Video;
        internal readonly bool Guide;
        internal int Count { get { return clipboard != null ? 1 : Paths.Length; } }

        private IntakeFiles(string[] paths, bool video, BitmapSource image, bool guide=false)
        {
            Paths = paths;
            Video = video;
            Guide = guide;
            clipboard = image;
        }

        // Compare digit runs without parsing integers. Padding breaks otherwise equal ties.
        private static bool Digit(char c) { return c >= '0' && c <= '9'; }

        private static int CompareNames(string left, string right)
        {
            string a = Path.GetFileName(left), b = Path.GetFileName(right);
            int i = 0, j = 0, padding = 0;
            while (i < a.Length && j < b.Length)
            {
                if (Digit(a[i]) && Digit(b[j]))
                {
                    int first = i, second = j;
                    while (i < a.Length && a[i] == '0') ++i;
                    while (j < b.Length && b[j] == '0') ++j;
                    if (padding == 0) padding = (i - first) - (j - second);
                    first = i; second = j;
                    while (i < a.Length && Digit(a[i])) ++i;
                    while (j < b.Length && Digit(b[j])) ++j;
                    int length = (i - first) - (j - second);
                    if (length != 0) return length;
                    int value = string.CompareOrdinal(a, first, b, second, i - first);
                    if (value != 0) return value;
                }
                else
                {
                    int order = string.Compare(a, i++, b, j++, 1, StringComparison.OrdinalIgnoreCase);
                    if (order != 0) return order;
                }
            }
            int tail = (a.Length - i) - (b.Length - j);
            if (tail != 0) return tail;
            return padding != 0 ? padding : string.CompareOrdinal(left, right);
        }

        internal static IntakeIssue Plan(string[] input, out IntakeFiles request)
        {
            request = null;
            if (input == null || input.Length == 0) return IntakeIssue.Unsupported;
            if (input.Length > Limit) return IntakeIssue.TooMany;
            bool video = false, guide = false;
            var files = new string[input.Length];
            for (int i = 0; i < input.Length; ++i)
            {
                string p = input[i];
                // Reject URLs, UNC, device paths, streams and relative paths before any file access.
                if (string.IsNullOrEmpty(p) || p.Length < 4 || p[1] != ':' ||
                    !(p[0] >= 'A' && p[0] <= 'Z' || p[0] >= 'a' && p[0] <= 'z') ||
                    !(p[2] == '\\' || p[2] == '/') || p.IndexOf(':', 2) >= 0)
                    return IntakeIssue.LocalOnly;
                try { files[i] = Path.GetFullPath(p); }
                catch (Exception) { return IntakeIssue.Unsupported; }
                string ext = Path.GetExtension(files[i]).ToLowerInvariant();
                if (ext == ".mp4") video = true;
                else if (ext == ".html") guide = true;
                else if (ext != ".png" && ext != ".jpg" && ext != ".jpeg")
                    return IntakeIssue.Unsupported;
            }
            if (guide && files.Length != 1) return IntakeIssue.GuideAlone;
            if (video && files.Length != 1) return IntakeIssue.VideoAlone;
            Array.Sort(files, CompareNames);
            request = new IntakeFiles(files, video, null, guide);
            return IntakeIssue.None;
        }

        internal static void RequireLocal(string file)
        {
            var type = new DriveInfo(Path.GetPathRoot(file)).DriveType;
            if (type == DriveType.Network || type == DriveType.Unknown || type == DriveType.NoRootDirectory)
                throw new IOException();
            // Avoid resolving a local-looking junction into a share. Do not hydrate cloud placeholders.
            string part = Path.GetPathRoot(file);
            foreach (string name in file.Substring(part.Length).Split(Path.DirectorySeparatorChar))
            {
                part = Path.Combine(part, name);
                var flags = File.GetAttributes(part);
                if ((flags & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                    throw new IOException();
            }
        }

        internal static bool Supported(IDataObject data)
        {
            return data != null && (data.GetDataPresent(DataFormats.FileDrop, false) ||
                                     data.GetDataPresent(DataFormats.Bitmap, false));
        }

        internal static IntakeIssue FromData(IDataObject data, out IntakeFiles request)
        {
            request = null;
            if (!Supported(data)) return IntakeIssue.Clipboard;
            // Never interpret pasted text/HTML as a location. Only request the two built-in formats.
            if (data.GetDataPresent(DataFormats.FileDrop, false))
                return Plan(data.GetData(DataFormats.FileDrop, false) as string[], out request);
            var source = data.GetData(DataFormats.Bitmap, false) as BitmapSource;
            if (source == null) return IntakeIssue.Clipboard;
            int w = source.PixelWidth, h = source.PixelHeight;
            if (w < 1 || h < 1 || w > 12000 || h > 12000 || (long)w * h > 32000000)
                return IntakeIssue.Size;
            // Detach the pixels before returning control to the drag/clipboard owner.
            double scale = Math.Min(1, Math.Min(1280.0 / w, 800.0 / h));
            if (scale < 1) source = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            var image = new WriteableBitmap(new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0));
            image.Freeze();
            request = new IntakeFiles(null, false, image);
            return IntakeIssue.None;
        }

        private Frame PasteFrame()
        {
            using (var image = new Bitmap(clipboard.PixelWidth, clipboard.PixelHeight,
                                          System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                var rect = new Rectangle(0, 0, image.Width, image.Height);
                var bits = image.LockBits(rect, ImageLockMode.WriteOnly, image.PixelFormat);
                try { clipboard.CopyPixels(Int32Rect.Empty, bits.Scan0, bits.Stride * image.Height, bits.Stride); }
                finally { image.UnlockBits(bits); }
                return Frame.FromImage(image, 0);
            }
        }

        internal Frame[] ReadPictures(CancellationToken stop)
        {
            if (Video || Guide) throw new InvalidOperationException();
            stop.ThrowIfCancellationRequested();
            if (clipboard != null) return new[] { PasteFrame() };
            var frames = new Frame[Count];
            for (int i = 0; i < frames.Length; ++i)
            {
                stop.ThrowIfCancellationRequested();
                RequireLocal(Paths[i]);
                frames[i] = Frame.Import(Paths[i], i);
            }
            return frames;
        }
    }
}
