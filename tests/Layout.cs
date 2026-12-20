using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void Snapshot(Window target, string path, int w, int h, double scale)
        {
            var root = (FrameworkElement)target.Content;
            if (target == Main) FitContents(h);
            root.Measure(new Size(w,h));
            root.Arrange(new Rect(0,0,w,h));
            root.UpdateLayout();
            var png = new PngBitmapEncoder();
            var bmp = new RenderTargetBitmap((int)(w*scale), (int)(h*scale), scale*96, scale*96,PixelFormats.Pbgra32);
            bmp.Render(root);
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var stream=File.Create(path))png.Save(stream);
        }

        public void Layout()
        {
            Directory.CreateDirectory("build/screens");
            Directory.CreateDirectory("build/practice");
            foreach (int index in board.Picks)
                File.WriteAllBytes("build/practice/f" + index + ".jpg", board.Frames[index].Jpeg);
            using (var scene = Practice.Scene(.45f, true))
                scene.Save("build/practice/canyon.jpg", System.Drawing.Imaging.ImageFormat.Jpeg);
            foreach (bool zh in new[] { false, true })
            {
                prefs.Chinese = zh;
                timing.Observe(Mic.NotRunning, 0, 60);
                answer.Text = Cue(zh);
                Language();
                string lang = zh ? "zh" : "en";
                Snapshot(Main, "build/screens/board-" + lang + ".png", 1140, 666, 1);
                Snapshot(Main, "build/screens/small-" + lang + ".png", 844, 504, 1.5);
                Snapshot(Bar, "build/screens/bar-" + lang + ".png", 470, 153, 1.5);
                focus = true;
                latinQuestion = zh;
                ReplayLabels();
                HelpText();
                string current = answer.Text;
                answer.Clear();
                Snapshot(Main, "build/screens/review-" + lang + ".png", 1140, 666, 1);
                focus = latinQuestion = false;
                ReplayLabels();
                HelpText();
                answer.Text = current;
                ToggleArea();
                UseBox(new Rect(.4,.33,.15,.26));
                Snapshot(Main, "build/screens/area-" + lang + ".png", 1140, 666, 1);
                ToggleArea();
                cover.Add(new Rect(.02,.02,.2,.125));
                PaintFrames();
                Snapshot(Main, "build/screens/mask-" + lang + ".png", 1040, 630, 1);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(Card()));
                using (var s = File.Create("build/screens/card-" + lang + ".png")) png.Save(s);
                cover.Reset();
                PaintFrames();
            }
        }
    }
}
