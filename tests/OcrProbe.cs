using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace CueReplay
{
    // Opt-in: Windows Server and clean CI machines may have no OCR packs.
    // Generated text and the built-in flight are the only inputs.
    internal static class OcrProbe
    {
        internal static void Run()
        {
            var tags = FrameText.Languages();
            Console.WriteLine("Windows OCR: " + string.Join(", ", tags));
            if (tags.Length == 0) throw new NotSupportedException("Install one Windows OCR language first.");
            int tested = 0;
            bool success = true;
            foreach (string tag in tags)
            {
                bool zh = tag.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase);
                if (!zh && !tag.StartsWith("en-", StringComparison.OrdinalIgnoreCase)) continue;
                string phrase = zh ? "向左移动" : "Turn left";
                using (var page = new Bitmap(640, 196))
                using (var font = new Font(zh ? "Microsoft YaHei" : "Segoe UI", 43, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    using (var g = Graphics.FromImage(page))
                    {
                        g.Clear(Color.White);
                        g.DrawString(phrase, font, Brushes.Black, 22, 14);
                        g.DrawString("9999", font, Brushes.Black, 22, 112);
                    }
                    var frame = Frame.FromImage(page, 0);
                    var masked = new Redaction();
                    var area = new Rect(.01, .01, .65, .46);
                    string visible = Read(masked, frame, area, tag);
                    Console.WriteLine(tag + " -> " + visible);
                    Checks.Is(visible.Equals(phrase, StringComparison.OrdinalIgnoreCase), "Windows OCR reads only the requested label");
                    using (var voice = new Reader())
                    {
                        var choice = voice.Choose("", visible);
                        if (choice == null) Console.WriteLine("No SAPI voice for synthesis check");
                        else
                        {
                            var audio = voice.Wave(visible, choice.Name);
                            Checks.Is(audio.Length > 4096 && audio[0] == 'R' && audio.Skip(200).Any(b => b != 0),
                                "recognized words to WAV in memory / " + choice.Culture + " / " + audio.Length + " bytes");
                        }
                    }
                    masked.Add(new Rect(0,0,1,.5));
                    Checks.Is(Read(masked,frame,area,tag) == "", "opaque mask blocks the selected label");
                    string lower = Read(masked,frame,new Rect(0,0,1,1),tag);
                    Console.WriteLine("Full frame covered above -> " + lower);
                    success &= lower.Contains("9999");
                }
                if (!zh)
                {
                    var practice = Practice.Create();
                    string result = Read(new Redaction(), practice.Frames.Last(), new Rect(705/960.0,185/540.0,224/960.0,49/540.0),tag);
                    Console.WriteLine("Practice -> " + result);
                    success &= result.Equals("Gate missed", StringComparison.OrdinalIgnoreCase);
                }
                ++tested;
            }
            Checks.Is(success, "small label and partial mask");
            if (tested == 0) throw new NotSupportedException("The probe requires an English or Simplified Chinese pack.");
        }

        internal static string Read(Redaction mask, Frame frame, Rect region, string tag)
        {
            var covered = mask.Render(frame, 1280);
            var bounds = FrameText.Bounds(region, covered.PixelWidth, covered.PixelHeight);
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15)))
                return Task.Run(() => FrameText.Read(covered, bounds, tag, timeout.Token)).GetAwaiter().GetResult();
        }
    }
}
