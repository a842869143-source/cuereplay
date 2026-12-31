using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    // Synthetic WPF data objects exercise the same payload reader without touching the system clipboard.
    internal static class IntakeChecks
    {
        private static void CheckOrientation()
        {
            const int w = 160, h = 96;
            int[] pixels = new int[w * h];
            for (int y = 0; y < h; ++y)
                for (int x = 0; x < w; ++x)
                {
                    int corner = (x < w/2 ? 0 : 1) + (y < h/2 ? 0 : 2);
                    pixels[y*w+x] = (35 + corner * 60) * 0x010101;
                }
            var image = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, pixels, w*4);
            // Source quadrant at each displayed corner. An unknown value keeps the original orientation.
            string[] corners = { "0123", "1032", "3210", "2301", "0213", "2031", "3120", "1302", "0123" };
            string path = "build/fixtures/orientation.jpg";
            for (int i = 0; i < corners.Length; ++i)
            {
                var metadata = new BitmapMetadata("jpg");
                metadata.SetQuery("/app1/ifd/{ushort=274}", (ushort)(i+1));
                var encoder = new JpegBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image, null, metadata, null));
                using (var file = File.Create(path)) encoder.Save(file);
                byte[] original = File.ReadAllBytes(path);
                var frame = Frame.Import(path, i);
                bool swap = i >= 4 && i < 8;
                var samples = new[] { 3*24+5, 3*24+18, 10*24+5, 10*24+18 };
                bool upright = samples.Select((p,j) =>
                    Math.Abs(frame.Signature[p*3] - (35 + (corners[i][j] - '0') * 60)) < 12).All(x => x);
                using (var data = new MemoryStream(frame.Encoded, false))
                using (var result = System.Drawing.Image.FromStream(data))
                    Checks.Is(frame.Width == (swap ? h : w) && frame.Height == (swap ? w : h) && upright &&
                        original.SequenceEqual(File.ReadAllBytes(path)) && !result.PropertyIdList.Contains(0x0112),
                        (i == 8 ? "unknown JPEG orientation ignored" : "JPEG orientation " + (i+1) + " normalized") +
                        ", original intact and tag dropped");
            }
        }

        internal static void Run()
        {
            CheckOrientation();
            IntakeFiles request;
            var original = new[] { @"D:\图10.jpg", @"D:\图02.PNG", @"D:\图2.png", @"D:\图1.jpeg" };
            Checks.Is(IntakeFiles.Plan(original, out request) == IntakeIssue.None &&
                request.Paths.SequenceEqual(new[] { original[3], original[2], original[1], original[0] }) &&
                original[0] == @"D:\图10.jpg", "natural filename order and unchanged file list");
            string longRun = @"C:\step" + new string('8', 85) + ".jpg";
            Checks.Is(IntakeFiles.Plan(new[]{longRun, @"C:\Step88.jpg", @"C:\step7-11.jpg", @"C:\step7-9.jpg"},
                out request) == IntakeIssue.None && request.Paths.Last() == longRun &&
                request.Paths.First() == @"C:\step7-9.jpg", "numeric segments have no integer overflow");
            Checks.Is(IntakeFiles.Plan(new[]{@"C:\flight.MP4"}, out request) == IntakeIssue.None && request.Video &&
                IntakeFiles.Plan(new[]{@"C:\flight.MP4", original[0]}, out request) == IntakeIssue.VideoAlone &&
                IntakeFiles.Plan(Enumerable.Repeat(original[0], 13).ToArray(), out request) == IntakeIssue.TooMany &&
                IntakeFiles.Plan(new[]{@"C:\picture.txt"}, out request) == IntakeIssue.Unsupported,
                "only one MP4 or at most 12 pictures");
            string[] blocked = { "https://example.invalid/a.jpg", @"\\server\dir\b.png", "c:local.jpg",
                @"\\?\C:\a.png", "file:///C:/a.png", @"C:\a.png:other.png", @"..\part.jpg" };
            Checks.Is(blocked.All(p => IntakeFiles.Plan(new[]{p}, out request) == IntakeIssue.LocalOnly &&
                request == null), "reject network and non-local inputs before file access");
            var text = new DataObject(DataFormats.UnicodeText, @"C:\a.png");
            Checks.Is(!IntakeFiles.Supported(text) &&
                IntakeFiles.FromData(text, out request) == IntakeIssue.Clipboard, "never open pasted text or URLs");
            var local = Path.GetFullPath("build/fixtures/synthetic");
            var files = new DataObject(DataFormats.FileDrop, new[]{local+".png", local+".jpg"});
            Checks.Is(IntakeFiles.FromData(files, out request) == IntakeIssue.None &&
                request.ReadPictures(CancellationToken.None).Select(f => f.Width).SequenceEqual(new[]{128, 960}),
                "file drop and file paste share local PNG and JPEG decoding");
            bool cancelled = false;
            try { request.ReadPictures(new CancellationToken(true)); }
            catch (OperationCanceledException) { cancelled = true; }
            Checks.Is(cancelled, "cancelled batch skips decoding");

            var clipboard = new DataObject();
            var picture = new WriteableBitmap(1792, 1008, 96, 96, PixelFormats.Bgr32, null);
            int[] red = Enumerable.Repeat(0x00FF0000, 1792 * 1008).ToArray();
            picture.WritePixels(new Int32Rect(0,0,1792,1008),red,1792*4,0);
            clipboard.SetImage(picture);
            Checks.Is(IntakeFiles.FromData(clipboard, out request) == IntakeIssue.None &&
                request.Count == 1 && request.Paths == null, "read an image without storing a path");
            picture.WritePixels(new Int32Rect(0,0,1792,1008),new int[red.Length],1792*4,0);
            var decoded = Task.Run(() => request.ReadPictures(CancellationToken.None)).GetAwaiter().GetResult()[0];
            int center = (7 * 24 + 12) * 3;
            Checks.Is(decoded.Width == 1280 && decoded.Height == 720 &&
                decoded.Signature[center] > 220 && decoded.Signature[center + 2] < 40,
                "bitmap copy detaches visible pixels and scales to board size");
            clipboard.SetImage(new WriteableBitmap(12001, 1, 96, 96, PixelFormats.Bgr24, null));
            IntakeFiles tooLarge;
            Checks.Is(IntakeFiles.FromData(clipboard, out tooLarge) == IntakeIssue.Size,
                "oversized clipboard picture rejected before copying pixels");
            IntakeFiles bad;
            IntakeFiles.Plan(new[]{local+".jpg", local+"-bad.png"}, out bad);
            var studio = new Studio(new Preferences { Chinese = false, Monitor = false, Hotkey = 0 });
            try { studio.VerifyIntake(request, bad); }
            finally { studio.Main.Close(); }
        }
    }

    internal sealed partial class Studio
    {
        internal void VerifyIntake(IntakeFiles valid, IntakeFiles bad)
        {
            var saved = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Main.Dispatcher));
            try
            {
                Checks.Is(CanImportMaterial && Main.AllowDrop && !NeedsReplaceConfirmation,
                    "an untouched example allows direct import");
                ShowDrop();
                ShowDrop();
                Checks.Is(dropHint != null && !dropHint.IsHitTestVisible, "drop guidance never takes pointer input");
                HideDrop();
                var example = board;
                answer.Text = "my answer";
                Checks.Is(NeedsReplaceConfirmation, "changed sample reply is protected");
                Finish(ReadPictures(bad));
                Checks.Is(board == example && answer.Text == "my answer" && CanImportMaterial,
                    "partial decode failure keeps the reply and entire board");
                answer.Text = Cue(prefs.Chinese);
                Finish(ReadPictures(valid));
                Checks.Is(board.Imported && board.Frames.Length == 1 && NeedsReplaceConfirmation &&
                    CanAppendPictures(11) && !CanAppendPictures(12), "first paste allows up to twelve total pictures");
                int actions = 0;
                inspectDialog = win =>
                {
                    var body = (DockPanel)win.Content;
                    actions = ((StackPanel)((Border)body.Children[1]).Child).Children.Count;
                    win.Close();
                };
                var first = board;
                Finish(ReadPictures(valid));
                Checks.Is(board == first && actions == 3, "declining add or replace leaves the original picture");
                cover.Add(new Rect(.1, .1, .4, .25));
                Finish(ReadPictures(valid));
                Checks.Is(actions == 2 && board == first && cover.Count == 1 && !CanAppendPictures(1) &&
                    !ApplyPictures(first, first.Frames, Change.Append), "no append path around a privacy mask");
                inspectDialog = null;
                cover.Reset();
                answer.Text = "keep this";
                Checks.Is(!CanAppendPictures(1), "append protects the reply");
                ClearAnswer();
                Checks.Is(ApplyPictures(first, first.Frames, Change.Append) && board.Frames.Length == 2 &&
                    board.Frames[1].Ms == 1 && board.Stamp(1) == "#2" && first.Frames[0].Ms == 0,
                    "explicit append yields an ordered pair without changing the source");
                Checks.Is(!ApplyPictures(first, first.Frames, Change.Replace),
                    "never commit a stale batch");
                board.Selected = 1;
                Checks.Is(!CanAppendPictures(1), "hand selection disables append");
                board.Selected = 0;
                finding = true;
                Checks.Is(!CanAppendPictures(1), "area search disables append");
                finding = false;
                focus = true;
                Checks.Is(!CanImportMaterial, "clean view blocks intake");
                focus = false;
                var pending = ReadPictures(valid);
                Checks.Is(!CanImportMaterial, "active import blocks a second request");
                Lock();
                Finish(pending);
                Checks.Is(board.Empty && !NeedsReplaceConfirmation && CanImportMaterial,
                    "lock clears the board and invalidates a pending image");
            }
            finally
            {
                inspectDialog = null;
                SynchronizationContext.SetSynchronizationContext(saved);
            }
        }
    }
}
