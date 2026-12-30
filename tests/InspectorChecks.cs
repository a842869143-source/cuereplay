using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private static void ClickOn(Button button)
        {
            Checks.Is(button.IsEnabled, "enabled: " + button.Content);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }

        private static void Pick(Window box, int i)
        {
            ClickOn((Button)((StackPanel)box.FindName("Sources")).Children[i]);
        }

        private static void Finish(Task task)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
            var deadline = DateTime.UtcNow.AddSeconds(20);
            timer.Tick += delegate { if (task.IsCompleted || DateTime.UtcNow > deadline) frame.Continue = false; };
            try { timer.Start(); Dispatcher.PushFrame(frame); }
            finally { timer.Stop(); }
            if (!task.IsCompleted) throw new TimeoutException("Frame text");
            task.GetAwaiter().GetResult();
        }

        private void VerifyInspector()
        {
            VerifyDifferencePixels();
            bool direct = false;
            inspectDialog = delegate(Window window)
            {
                direct = ((Grid)window.FindName("ThresholdPanel")).Visibility == Visibility.Visible &&
                    ((Slider)window.FindName("Threshold")).Value == DifferenceMap.DefaultThreshold;
                window.Close();
            };
            try { Inspect(false, true); }
            finally { inspectDialog = null; }
            Checks.Is(direct, "open directly in difference mode from a board command");
            Checks.Is(FrameText.Bounds(new Rect(.9,.9,.3,.4),100,100) == new Int32Rect(90,90,10,10) &&
                FrameText.Bounds(Rect.Empty, 100, 100).IsEmpty &&
                FrameText.Bounds(new Rect(0,0,.001,.1),100,100).IsEmpty, "OCR clips to the image and skips tiny areas");
            Checks.Is(FrameText.DefaultLanguage(new string[0],false) == -1 &&
                FrameText.DefaultLanguage(new[]{"en-US","zh-Hans-CN"},true)==1 &&
                FrameText.DefaultLanguage(new[]{"ja-JP"},true)==0, "OCR language availability and fallback");
            Checks.Is(FrameText.CleanLine(" 向 左 移 动 Go left ") == "向左移动 Go left", "CJK spacing and Latin word boundaries");

            string original = answer.Text;
            cover.Add(new Rect(.01, .02, .22, .13));
            cover.Add(new Rect(.77, .02, .22, .13));
            using (var inspector = CreateInspector(false))
            {
                var box = inspector.Box;
                var root = (FrameworkElement)box.Content;
                root.Measure(new Size(1080,712));
                root.Arrange(new Rect(0,0,1080,712));
                root.UpdateLayout();
                var surface = inspector.Surface;
                var view = surface.View;
                Checks.Is(view.Width > 800 && surface.Fraction == .5, "large comparison with centered divider");
                var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(surface);
                var slider = (System.Windows.Automation.Provider.IRangeValueProvider)peer.GetPattern(
                    System.Windows.Automation.Peers.PatternInterface.RangeValue);
                slider.SetValue(37);
                Checks.Is(slider.Value == 37 && surface.Fraction == .37, "accessibility slider sets the actual divider");
                slider.SetValue(50);
                surface.Navigate(Key.Right, false);
                Checks.Is(Math.Abs(surface.Fraction - .51)<.001, "one percent arrow step");
                surface.Navigate(Key.End,false); surface.Navigate(Key.Right,false);
                Checks.Is(surface.Fraction == 1, "divider stops at right edge");
                surface.Navigate(Key.Home,false); surface.Navigate(Key.Left,false);
                Checks.Is(surface.Fraction == 0, "divider stops at left edge");
                var anchor = new Point(view.Left + view.Width*.64, view.Top + view.Height*.36);
                var source = surface.SourcePoint(anchor);
                surface.Magnify(2,anchor);
                Checks.Is((surface.SourcePoint(anchor)-source).Length < .0001, "zoom stays under cursor");
                surface.Navigate(Key.OemPlus,false); surface.Pan(new Vector(5,-5));
                var visibleBox = surface.Region(view.BottomRight, new Point(-80,-50));
                Checks.Is(surface.Zoom == 4 && Math.Abs(visibleBox.Width-.25)<.001 &&
                    visibleBox.Left >= .749 && visibleBox.Top == 0, "pan bounds, reverse drag and zoomed crop");
                Checks.Is(surface.Region(new Point(-10,-10),anchor).IsEmpty, "ignore letterbox starts");
                Pick(box, 1);
                Checks.Is(surface.Zoom == 4 && surface.Region(view.BottomRight,new Point(-80,-50)) == visibleBox,
                    "compare another pair without losing a magnified detail");
                surface.Navigate(Key.D0,false);
                ClickOn((Button)box.FindName("Blend"));
                Checks.Is(surface.Zoom == 1 && surface.Blend && surface.Fraction == .5, "reset and blend");
                for (int i=0; i<3; ++i)
                {
                    Pick(box,i);
                    foreach (bool blend in new[]{false,true})
                    {
                        surface.SetBlend(blend);
                        var output = surface.Comparison("Review");
                        Checks.Is(Checks.Black(output,110,130) && Checks.Black(output,1460,130) && !Checks.Black(output,500,500),
                            "comparison preserves both masks and visible pixels: pair " + i + " blend " + blend);
                    }
                }
                Checks.Is(inspector.Export != null, "comparison has a review and annotation step before writing");
                BitmapSource image = null;
                inspector.Export = (prepared, owner) =>
                {
                    Checks.Is(owner == box && prepared.IsFrozen, "pass an immutable preview to the review window");
                    image = prepared;
                };
                ClickOn((Button)box.FindName("Export"));
                Checks.Is(image != null && Checks.Black(image,110,130) && Checks.Black(image,1460,130) &&
                    ((Grid)box.FindName("Work")).Visibility == Visibility.Visible && surface.Blend,
                    "returning from export preserves both masks and the original comparison");
                VerifyDifferenceControls(inspector);
            }

            var frames = board.Picks.Select(i => cover.Render(board.Frames[i], 1280)).ToArray();
            var stamps = board.Picks.Select(board.Stamp).ToArray();
            using (var missing = new FrameInspector(frames, stamps, 1, true, prefs, true, new string[0]))
            {
                Checks.Is(!((Button)missing.Box.FindName("Full")).IsEnabled, "missing OCR does not block opening a frame");
                var manual = (TextBox)missing.Box.FindName("Result");
                manual.Text = "Keep this line.";
                missing.Read(new Rect(0,0,.5,.5));
                Checks.Is(manual.Text=="Keep this line.","missing recognition language preserves a manual correction");
                ClickOn((Button)missing.Box.FindName("CompareTab"));
                Checks.Is(((Border)missing.Box.FindName("Effects")).Visibility == Visibility.Visible, "compare without OCR");
            }
            var oldContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try
            {
                using (var read = new FrameInspector(frames, stamps, 1, true, prefs, true, new[]{"en-US","zh-Hans-CN"}))
                {
                    var box = read.Box;
                    var result = (TextBox)box.FindName("Result");
                    var say = (Button)box.FindName("Say");
                    var copy = (Button)box.FindName("Copy");
                    string clipboard = null;
                    read.CopyText = value => clipboard = value;
                    var operation = new TaskCompletionSource<string>();
                    read.Recognize = (image, rect, tag, cancel) => operation.Task;
                    ClickOn((Button)box.FindName("Full"));
                    Checks.Is(!copy.IsEnabled && clipboard == null, "pending OCR does not expose stale text");
                    var stale = read.CurrentRead;
                    Pick(box, 2);
                    read.Recognize = (image, rect, tag, cancel) => Task.FromResult(
                        image == frames[2] && Checks.Black(image,64,42) && rect.Width == 960 ? tag : "uncovered");
                    ClickOn((Button)box.FindName("Full"));
                    Finish(read.CurrentRead);
                    operation.SetResult("stale");
                    Finish(stale);
                    Checks.Is(result.Text == "en-US" && !result.CanUndo, "covered OCR input and stale result suppressed");
                    ((ComboBox)box.FindName("Language")).SelectedIndex = 1;
                    Finish(read.CurrentRead);
                    Checks.Is(result.Text == "zh-Hans-CN", "language change repeats the current crop");
                    result.Text = new string('x', Reader.Limit+1);
                    Checks.Is(!say.IsEnabled, "long recognition is never silently truncated");
                    Checks.Is(copy.IsEnabled && clipboard == null, "recognition and edits do not write to the clipboard");
                    ClickOn(copy);
                    Checks.Is(clipboard == result.Text, "copy retains text longer than the speech limit");
                    result.Select(3,20);
                    Checks.Is(say.IsEnabled, "explicit shorter selection is accepted");
                    ClickOn(copy);
                    Checks.Is(clipboard == new string('x',20) && read.Reply == null && !read.Speak,
                        "copy just the selection without accepting a reply or speaking");
                    result.Text = "  Gate missed.\r\n向左移动。";
                    ClickOn(copy);
                    Checks.Is(clipboard == result.Text && clipboard.Contains("\r\n"), "copy keeps spacing and line breaks");
                    read.CopyText = value => { throw new System.Runtime.InteropServices.ExternalException(); };
                    ClickOn(copy);
                    Checks.Is(result.Text == clipboard && read.Reply == null, "a busy clipboard retains the proofread text");
                    read.Read(new Rect(.4,.5,.0001,.0001));
                    Checks.Is(result.Text==clipboard && copy.IsEnabled, "tiny OCR gesture keeps corrections and permits copying");
                    ((ComboBox)box.FindName("Language")).SelectedIndex = 0;
                    Checks.Is(result.Text==clipboard && copy.IsEnabled && read.CurrentRead==null,
                        "changing languages without a crop preserves manual text");
                    Pick(box, 0);
                    Checks.Is(!say.IsEnabled && !copy.IsEnabled && !result.CanUndo && result.Text.Length==0,
                        "new frame clears text, copy action and undo");
                    read.Recognize = (image, rect, tag, cancel) => { throw new NotSupportedException(); };
                    ClickOn((Button)box.FindName("Full"));
                    Finish(read.CurrentRead);
                    Checks.Is(!say.IsEnabled && !result.IsReadOnly, "recover from Windows OCR failure");
                    operation = new TaskCompletionSource<string>();
                    read.Recognize = (image, rect, tag, cancel) => operation.Task;
                    ClickOn((Button)box.FindName("Full"));
                    var delayed = read.CurrentRead;
                    read.Dispose();
                    operation.SetResult("too late");
                    Finish(delayed);
                    Checks.Is(result.Text == "" && read.Reply == null, "closing ignores late recognition");
                }
            }
            finally { SynchronizationContext.SetSynchronizationContext(oldContext); }
            cover.Reset();
            region = new Rect(.72, .28, .15, .09);
            using (var linked = CreateInspector(false))
            {
                Checks.Is(linked.Surface.Zoom == 4 && ((Button)linked.Box.FindName("Marked")).Visibility == Visibility.Visible,
                    "reuse the area from Find a change in Compare");
                ClickOn((Button)linked.Box.FindName("ReadTab"));
                Checks.Is(linked.Surface.Selection == region && linked.CurrentRead == null,
                    "Read text reuses the mark and waits for explicit recognition");
            }
            region = Rect.Empty;
            Checks.Is(answer.Text == original && board.Selected == 1 && board.Picks.SequenceEqual(new[]{0,7,12}),
                "inspector leaves timeline and reply untouched");
        }

        internal void ReadSample()
        {
            if (!FrameText.Languages().Any(l => l.StartsWith("en-", StringComparison.OrdinalIgnoreCase))) return;
            Directory.CreateDirectory("build/screens");
            var prior = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            try
            {
                foreach (bool zh in new[]{false,true})
                {
                    prefs.Chinese = zh;
                    using (var tool = CreateInspector(true))
                    {
                        Pick(tool.Box,2);
                        tool.Read(new Rect(705/960.0,185/540.0,224/960.0,49/540.0));
                        Finish(tool.CurrentRead);
                        var result = (TextBox)tool.Box.FindName("Result");
                        Checks.Is(result.Text == "Gate missed", "real recognition in the review tray");
                        Snapshot(tool.Box, "build/screens/read-" + (zh ? "zh" : "en") + ".png", 1080, 712, 1);
                    }
                }
            }
            finally { SynchronizationContext.SetSynchronizationContext(prior); }
        }

        // Off-screen WPF dialog, no registered shortcuts, desktop capture or playback.
        internal void TestInspectorWindow()
        {
            CheckEditingDialogs();
            foreach (bool speak in new[]{false,true})
            {
                using (var tool = CreateInspector(true))
                {
                    var box = tool.Box;
                    box.WindowStartupLocation = WindowStartupLocation.Manual;
                    box.Left = box.Top = -24000;
                    box.ShowActivated = false;
                    box.Loaded += delegate
                    {
                        var result = (TextBox)box.FindName("Result");
                        result.Text = "Select the left gate.";
                        result.Select(11,4);
                        ClickOn((Button)box.FindName(speak ? "Say" : "Use"));
                    };
                    timing.Observe(Mic.Active, Now, 60);
                    if (Modal(box)) ApplyText(tool, board);
                    Checks.Is(answer.Text=="left" && line.Text=="left" && timing.Waiting==speak && !reader.Speaking,
                        "modal applies only the selected part and honors mic hold " + speak);
                }
                StopVoice();
            }
            using (var tool = CreateInspector(true))
            {
                var box = tool.Box;
                box.WindowStartupLocation = WindowStartupLocation.Manual;
                box.Left = box.Top = -24000;
                box.ShowActivated = false;
                box.Loaded += delegate { Lock(); };
                Checks.Is(!Modal(box) && board.Empty && answer.Text == "" && tool.Reply == null, "lock closes inspector without applying");
            }
            Demo();
            using (var tool=CreateInspector(false))
            {
                var box=tool.Box;
                Offscreen(box);
                box.Loaded+=delegate
                {
                    tool.Surface.SetDifference();
                    box.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
                        Checks.Is(nestedExport!=null && nestedExport.IsVisible && nestedExport.Owner==box,"comparison opens the nested annotation window");
                        var surface=(MarkSurface)((Grid)nestedExport.FindName("Page")).Children[0];
                        surface.Choose(MarkKind.Step,0);
                        surface.Navigate(Key.Space,false);
                        Lock();
                    }));
                    ClickOn((Button)box.FindName("Export"));
                };
                Checks.Is(!Modal(box) && board.Empty && answer.Text=="" && nestedExport==null,"session lock closes an unsaved nested export and clears the board");
            }
        }

        private static void Offscreen(Window box)
        {
            box.WindowStartupLocation = WindowStartupLocation.Manual;
            box.Left = box.Top = -24000;
            box.ShowActivated = false;
        }

        private void CheckEditingDialogs()
        {
            var editor=CreateCardEditor();
            Offscreen(editor.Box);
            editor.Box.Loaded+=delegate
            {
                var box=editor.Box;
                editor.Surface.Choose(MarkKind.Step,1);
                editor.Surface.Navigate(Key.Space,false);
                ClickOn((Button)box.FindName("Still"));
                ClickOn((Button)box.FindName("Done"));
                var warning=(Grid)box.FindName("DiscardPanel");
                Checks.Is(warning.IsVisible && !((Button)box.FindName("CopyImage")).IsEnabled,
                    "a mark on the other sheet blocks accidental close");
                ClickOn((Button)box.FindName("KeepEditing"));
                ClickOn((Button)box.FindName("Full"));
                Checks.Is(!warning.IsVisible && editor.Surface.Sheet.Count==1,"cancel closing keeps the annotation");
                box.Close();
                ClickOn((Button)box.FindName("Discard"));
            };
            Modal(editor.Box);
            Checks.Is(!dialog && !board.Empty && !editor.Box.IsVisible,"discard closes the editor and preserves original frames");
            var player=CreatePlayer();
            Offscreen(player.Box);
            player.Box.Loaded+=delegate
            {
                Checks.Is(player.Run.Playing,"opening the player starts the preview");
                ClickOn((Button)player.Box.FindName("Peak"));
                ClickOn((Button)player.Box.FindName("Keep"));
            };
            Checks.Is(Modal(player.Box) && !player.Run.Playing && player.Run.At>0,"peak selection returns from native player without a running timer");
        }
    }
}
