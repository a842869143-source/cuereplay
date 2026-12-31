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
        // Inspect the shipping dialog tree without showing it, writing settings or invoking a file picker.
        private Action<Window> inspectDialog;

        private void RenderDialog(string name, Action open)
        {
            bool seen = false;
            inspectDialog = delegate(Window win)
            {
                var page = (DockPanel)win.Content;
                int width = (int)win.Width - 4;
                page.Measure(new Size(width,782));
                Snapshot(win, "build/screens/" + name + ".png", width, (int)Math.Ceiling(page.DesiredSize.Height), 1);
                var footer = (Border)page.Children[1];
                var buttons = (StackPanel)footer.Child;
                page.Measure(new Size(width,392));
                page.Arrange(new Rect(0,0,width,392));
                page.UpdateLayout();
                double bottom = buttons.TranslatePoint(new Point(0,buttons.ActualHeight),page).Y;
                seen = bottom <= 392 && bottom > 340 && buttons.Children.Count > 0 && buttons.ActualHeight >= 30;
                win.Close();
            };
            try { open(); }
            finally { inspectDialog = null; }
            Checks.Is(seen,"short window keeps actions in view: " + name);
        }

        private void Snapshot(Window target, string path, int w, int h, double scale)
        {
            var root = (FrameworkElement)target.Content;
            if (target == Main) FitContents(h, w);
            root.UpdateLayout();
            root.Measure(new Size(w,h));
            root.Arrange(new Rect(0,0,w,h));
            root.UpdateLayout();
            if (target == Main && !focus && !board.Empty)
            {
                foreach (var button in new[]{ Btn("Commands"),Btn("Record"),Btn("Import"),Btn("Paste"),Btn("Compare"), Btn("Extract"), Btn("Edit"), Btn("Focus"), Btn("Card"), Btn("Undo"),
                    Btn("Steps"),Btn("WordSearch"),Btn("Gif"),Btn("Alternative"), Btn("NewBox"), Btn("FindArea"), Btn("Read"), Btn("Ask"), modes[0], modes[1], modes[2], modes[3] })
                {
                    if (button.Visibility != Visibility.Visible) continue;
                    var label = (ContentPresenter)button.Template.FindName("Label",button);
                    var content = (FrameworkElement)VisualTreeHelper.GetParent(label);
                    double x = button.TranslatePoint(new Point(), root).X;
                    if (content.ActualWidth + content.Margin.Left + content.Margin.Right > button.ActualWidth + 1 ||
                        x < -1 || x + button.ActualWidth > w + 1)
                        throw new InvalidOperationException(path + " clips " + button.Content);
                }
            }
            var png = new PngBitmapEncoder();
            var bmp = new RenderTargetBitmap((int)(w*scale), (int)(h*scale), scale*96, scale*96,PixelFormats.Pbgra32);
            bmp.Render(root);
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var stream=File.Create(path))png.Save(stream);
        }

        private void VerifyShotFocus()
        {
            Directory.CreateDirectory("build/screens");
            var root = (FrameworkElement)Main.Content;
            var next = System.Windows.Input.FocusNavigationDirection.Next;
            Select(1);
            foreach (bool light in new[] {false,true})
            {
                SetTheme(light);
                Main.UpdateLayout();
                string theme = light ? "light" : "dark";
                shots[0].Focus();
                shots[0].MoveFocus(new System.Windows.Input.TraversalRequest(next));
                Main.UpdateLayout();
                Checks.Is(shots[1].IsKeyboardFocused && board.Selected == 1, "Tab onto selected B: " + theme);
                Snapshot(Main, "build/screens/focus-" + theme + ".png",
                    (int)Math.Round(root.ActualWidth), (int)Math.Round(root.ActualHeight), 1);
                shots[1].MoveFocus(new System.Windows.Input.TraversalRequest(next));
                Main.UpdateLayout();
                Checks.Is(shots[2].IsKeyboardFocused && board.Selected == 1, "Tab away keeps B selected: " + theme);
                Snapshot(Main, "build/screens/away-" + theme + ".png",
                    (int)Math.Round(root.ActualWidth), (int)Math.Round(root.ActualHeight), 1);
            }
            SetTheme(false);
        }

        public void Layout()
        {
            Directory.CreateDirectory("build/screens");
            Directory.CreateDirectory("build/practice");
            foreach (int index in board.Picks)
                File.WriteAllBytes("build/practice/f" + index + ".jpg", board.Frames[index].Encoded);
            foreach (bool zh in new[] { false, true })
            {
                prefs.Chinese = zh;
                timing.Observe(Mic.NotRunning, 0, 60);
                answer.Text = Cue(zh);
                Language();
                string lang = zh ? "zh" : "en";
                Snapshot(Main, "build/screens/board-" + lang + ".png", 1140, 666, 1);
                using (var inspector = CreateInspector(false))
                {
                    Snapshot(inspector.Box, "build/screens/compare-" + lang + ".png", 1080, 712, 1);
                    inspector.Surface.SetDifference();
                    Snapshot(inspector.Box, "build/screens/diff-" + lang + ".png", 1080, 712, 1);
                    Snapshot(inspector.Box, "build/screens/diff-small-" + lang + ".png", 758, 466, 1);
                    inspector.Export = (image,window) => {
                        var review = new MarkupWindow(prefs,image,() => true);
                        Snapshot(review.Box,"build/screens/pair-export-"+lang+".png",1030,684,1);
                        review.Box.Close();
                    };
                    ClickOn((Button)inspector.Box.FindName("Export"));
                    inspector.Surface.SetBlend(true);
                    Snapshot(inspector.Box, "build/screens/blend-" + lang + ".png", 758, 466, 1);
                }
                using (var inspector = CreateInspector(true))
                {
                    Snapshot(inspector.Box, "build/screens/text-" + lang + ".png", 1080, 712, 1);
                    Snapshot(inspector.Box, "build/screens/text-small-" + lang + ".png", 758, 466, 1);
                }
                int picked = board.Picks[board.Selected];
                PreviewAt(Find<Border>("Rail").ActualWidth * .35);
                Snapshot(Main, "build/screens/preview-" + lang + ".png", 1140, 666, 1);
                Checks.Is(previewIndex == 4 && board.Picks[board.Selected] == picked &&
                    FrameAt(-1) == 0 && FrameAt(2000) == 12, "hover does not change a pick: " + lang);
                HidePreview();
                Snapshot(Main, "build/screens/small-" + lang + ".png", 844, 504, 1.5);
                var bar = (FrameworkElement)Bar.Content;
                bar.Measure(new Size(498,double.PositiveInfinity));
                Snapshot(Bar, "build/screens/bar-" + lang + ".png", 498, (int)Math.Ceiling(bar.DesiredSize.Height), 1.5);
                RenderDialog("settings-" + lang, ShowSettings);
                RenderDialog("guide-" + lang, ShowGuide);
                RenderActions(lang);
                RenderMarkup(lang);
                RenderPlayback(lang);
                RenderGif(lang);
                RenderSteps(lang);
                RenderReference(lang);
                Brush dark = UI.Brush("Paper");
                SetTheme(true);
                using (var inspector = CreateInspector(false))
                {
                    Snapshot(inspector.Box, "build/screens/compare-light-" + lang + ".png", 1080, 712, 1);
                    inspector.Surface.Magnify(2);
                    Snapshot(inspector.Box, "build/screens/zoom-light-" + lang + ".png", 760, 466, 1.5);
                }
                Snapshot(Main, "build/screens/board-light-" + lang + ".png", 1140, 666, 1);
                RenderMarkup("light-" + lang);
                RenderPlayback("light-" + lang);
                RenderGif("light-" + lang);
                RenderSteps("light-" + lang);
                RenderReference("light-" + lang);
                bool light = Find<Grid>("Root").Background == UI.Brush("Paper") && UI.Brush("Paper") != dark;
                SetTheme(false);
                Checks.Is(light && UI.Brush("Paper") == dark && answer.Text == Cue(zh),
                    "theme round trip preserves the reply: " + lang);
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
                Checks.Is(Btn("FindArea").ToolTip.ToString().Contains("Esc"), "cancel drawing tooltip: " + lang);
                UseBox(new Rect(.4,.33,.15,.26));
                Checks.Is(Btn("FindArea").ToolTip.ToString().Contains(T("restore","恢复")),
                    "restore picks tooltip: " + lang);
                Snapshot(Main, "build/screens/area-" + lang + ".png", 1140, 666, 1);
                cover.Add(new Rect(.02,.02,.2,.125));
                PaintFrames();
                Snapshot(Main, "build/screens/combined-" + lang + ".png", 836, 496, 1);
                ToggleArea();
                PaintFrames();
                Snapshot(Main, "build/screens/mask-" + lang + ".png", 1040, 630, 1);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(Card()));
                using (var s = File.Create("build/screens/card-" + lang + ".png")) png.Save(s);
                PreviewAt(10);
                var masked = (BitmapSource)Find<Image>("PreviewFrame").Source;
                Checks.Is(masked != null && Checks.Black(masked,28,16), "hover preview preserves masks: " + lang);
                cover.Reset();
                PaintFrames();
                Checks.Is(Find<Image>("PreviewFrame").Source == null, "clear hover cache on repaint: " + lang);
                var one = board.Frames[0];
                var two = board.Frames[12];
                Replace(new Board(new[] { one },0,true),false);
                Snapshot(Main, "build/screens/one-" + lang + ".png", 1140, 666, 1);
                Checks.Is(Card().PixelHeight > 1000, "single image uses full export width: " + lang);
                Replace(new Board(new[] { one, two },1,true),false);
                Snapshot(Main, "build/screens/two-" + lang + ".png", 836, 496, 1);
                Checks.Is(Card().PixelHeight > 700, "two images have a taller export: " + lang);
                Clear();
                Snapshot(Main, "build/screens/empty-" + lang + ".png", 836, 496, 1);
                Demo();
                ToggleArea();
                Snapshot(Main, "build/screens/search-" + lang + ".png", 836, 496, 1);
                ToggleArea();
                timing.Observe(Mic.Active,Now,60);
                timing.Hold(Now);
                SignalUi();
                VoiceUi();
                Snapshot(Main, "build/screens/wait-" + lang + ".png", 836, 496, 1);
                bar.Measure(new Size(498,double.PositiveInfinity));
                Snapshot(Bar, "build/screens/bar-wait-" + lang + ".png", 498, (int)Math.Ceiling(bar.DesiredSize.Height), 1);
                timing = new Timing();
                VoiceUi();
            }
        }
    }
}
