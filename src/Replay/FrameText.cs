using System;
using System.Linq;
using Windows.Storage.Streams;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace CueReplay
{
    // The only input to this boundary is an already covered, visible surface.
    // No file path, clipboard, raw frame, or online OCR fallback.
    internal static class FrameText
    {
        public static string[] Languages()
        {
            try { return OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag).ToArray(); }
            catch (Exception) { return new string[0]; }
        }

        public static int DefaultLanguage(string[] tags, bool chinese)
        {
            string language = chinese ? "zh" : "en";
            int index = Array.FindIndex(tags, tag => tag.Split('-')[0].Equals(language,
                StringComparison.OrdinalIgnoreCase));
            return tags.Length == 0 ? -1 : Math.Max(0, index);
        }

        public static Int32Rect Bounds(Rect box, int width, int height)
        {
            box.Intersect(new Rect(0, 0, 1, 1));
            if (box.IsEmpty || !(box.Width > 0) || !(box.Height > 0)) return Int32Rect.Empty;
            int x = (int)Math.Floor(box.X * width);
            int y = (int)Math.Floor(box.Y * height);
            int w = Math.Min(width, (int)Math.Ceiling(box.Right * width)) - x;
            int h = Math.Min(height, (int)Math.Ceiling(box.Bottom * height)) - y;
            return w < 4 || h < 4 ? Int32Rect.Empty : new Int32Rect(x, y, w, h);
        }

        // Windows may insert spaces between individual CJK characters. Leave
        // word boundaries in Latin text and the engine's line breaks intact.
        internal static string CleanLine(string text)
        {
            const string cjk = @"[\u3040-\u30ff\u3400-\u9fff\uf900-\ufaff]";
            return Regex.Replace(text.Trim(), "(?<=" + cjk + ") +(?=" + cjk + ")", "");
        }

        public static async Task<string> Read(BitmapSource covered, Int32Rect area, string tag, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (area.IsEmpty) throw new ArgumentException("Empty selection");
            var engine = OcrEngine.TryCreateFromLanguage(new Language(tag));
            if (engine == null) throw new NotSupportedException();
            // Give small labels a second chance while bounding the working set.
            int longest = Math.Max(area.Width, area.Height);
            int limit = (int)Math.Min(2560u, OcrEngine.MaxImageDimension);
            int scale = Math.Min(longest <= 600 ? 3 : 2, limit / longest);
            if (scale < 1) throw new ArgumentOutOfRangeException("area");
            BitmapSource crop = new CroppedBitmap(covered, area);
            crop.Freeze();
            string result = await ReadAtScale(engine, crop, scale, token);
            if (result.Length == 0 && scale > 1)
                result = await ReadAtScale(engine, crop, 1, token);
            return result;
        }

        private static async Task<string> ReadAtScale(OcrEngine engine, BitmapSource crop, int scale, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (scale > 1) crop = new TransformedBitmap(crop, new ScaleTransform(scale, scale));
            var bgra = new FormatConvertedBitmap(crop, PixelFormats.Bgra32, null, 0);
            int width = bgra.PixelWidth, height = bgra.PixelHeight;
            var pixels = new byte[checked(4 * width * height)];
            bgra.CopyPixels(pixels, width * 4, 0);
            token.ThrowIfCancellationRequested();
            using (var writer = new DataWriter())
            {
                writer.WriteBytes(pixels);
                using (var input = SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(),
                    BitmapPixelFormat.Bgra8, width, height, BitmapAlphaMode.Ignore))
                {
                    var result = await Recognize(engine.RecognizeAsync(input), token);
                    token.ThrowIfCancellationRequested();
                    return string.Join(Environment.NewLine, result.Lines.Select(l => CleanLine(l.Text))).Trim();
                }
            }
        }

        // Use the system WinMD types directly, like the MP4 reader. Keep the
        // software bitmap alive until Windows acknowledges cancellation.
        private static async Task<OcrResult> Recognize(Windows.Foundation.IAsyncOperation<OcrResult> operation, CancellationToken token)
        {
            var ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                operation.Completed = (o, status) => ready.TrySetResult(true);
                using (token.Register(() => { try { operation.Cancel(); } catch (Exception) { } }))
                    await ready.Task;
                token.ThrowIfCancellationRequested();
                return operation.GetResults();
            }
            finally
            {
                operation.Close();
            }
        }
    }
}
