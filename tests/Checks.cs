using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using PixelFormats = System.Windows.Media.PixelFormats;
using System.Windows.Threading;

namespace CueReplay
{
    internal static class Checks
    {
        private static int passed;
        internal static void Is(bool yes, string name)
        {
            if (!yes) throw new InvalidOperationException("Failed: " + name);
            Console.WriteLine("ok  " + name);
            passed++;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                if (args.Contains("--desktop")) return DesktopProbe.Run(args.Contains("--long"));
                if (args.Contains("--sound")) { SoundProbe.Run(); return 0; }
                if (args.Contains("--study")) { Study.Run(); return 0; }
                if (args.Contains("--clips"))
                {
                    var worker = System.Threading.Tasks.Task.Run(() => TestClips(args.Skip(1).ToArray()));
                    worker.GetAwaiter().GetResult();
                    return 0;
                }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.Resources = UI.Load<ResourceDictionary>("Theme.xaml");
                if (args.Contains("--ocr"))
                {
                    OcrProbe.Run();
                    var sample = new Studio(new Preferences { Chinese = true });
                    sample.ReadSample();
                    sample.ProbeWordSearch();
                    sample.Main.Close();
                    return 0;
                }
                if (args.Contains("--inspect-window"))
                {
                    var sample = new Studio(new Preferences { Chinese = true, Monitor = true, Wait = true });
                    app.MainWindow = sample.Main;
                    sample.TestWordWindow();
                    sample.TestStepWindow();
                    sample.TestReferenceWindow();
                    sample.TestInspectorWindow();
                    sample.Main.Close();
                    return 0;
                }
                if (args.Contains("--windows")) return TestNative();
                if (args.Contains("--walkthrough"))
                {
                    var tour = new Studio(new Preferences { Chinese = false });
                    app.MainWindow = tour.Main;
                    tour.Walkthrough();
                    tour.Main.Close();
                    return 0;
                }
                TestTiming();
                TestImages();
                IntakeChecks.Run();
                TestText();
                var studio = new Studio(new Preferences { Chinese = false });
                app.MainWindow = studio.Main;
                studio.CheckMarkingAndActions();
                studio.CheckPlayback();
                studio.CheckGif();
                studio.CheckWordSearch();
                studio.CheckGuideSteps();
                studio.CheckGuideInput();
                studio.CheckReference();
                if (args.Contains("--render")) studio.Layout();
                studio.Verify();
                studio.Main.Close();
                Console.WriteLine("All {0} assertions passed.", passed);
                return 0;
            }
            catch (Exception e)
            {
                while(e != null)
                {
                    Console.Error.WriteLine("{0}: {1}", e.GetType(), e.Message);
                    Console.Error.WriteLine(e.StackTrace);
                    e = e.InnerException;
                }
                return 1;
            }
        }

        private static void TestClips(string[] paths)
        {
            if (paths.Length != 2) throw new ArgumentException("Use the 5 s and 20 s synthetic MP4 files.");
            var token = System.Threading.CancellationToken.None;
            var first = Clip.Open(paths[0], null, true, token);
            Is(first.Frames.Length==20 && first.Video && first.Stamp(0)=="00:00.12", "short H.264 file and absolute clock");
            var all = Clip.Open(paths[1], null, true, token);
            Is(all.Frames.Length == 10 && all.End == 20000, "longer clip overview");
            var range = Clip.Open(paths[1], 15000, false, token);
            Is(range.Frames.Length == 48 && range.Frames.First().Ms==3125 &&
                range.Frames.Last().Ms==14875, "12-second excerpt from the middle of a clip");
            Is(range.Frames.First().Difference(range.Frames[16]) > .002, "different visual samples");
            var full = Clip.Open(paths[1], null, false, token);
            Is(full.Frames.Length == 48 && full.End == 20000, "full-clip sampling limit");
            bool canceled = false;
            try { Clip.Open(paths[1], null, false, new System.Threading.CancellationToken(true)); }
            catch (OperationCanceledException) { canceled = true; }
            Is(canceled, "local clip cancellation");
        }

        private static void TestTiming()
        {
            var t = new Timing();
            Is(t.State == Mic.Unknown && t.NeedHold(true) && !t.NeedHold(false), "conservative first observation");
            t.Observe(Mic.NotRunning, 0, 30);
            Is(!t.NeedHold(true), "voice bar without Skydive");
            for (int i = 1; i <= 30; i++) t.Observe(Mic.Active, i*1000, 30);
            Is(t.NeedHold(true) && t.Tick(30999,30) == Alert.None, "no early reminder");
            Is(t.Tick(31000,30) == Alert.Mic && t.Elapsed(31000)==30000, "continuous stream time");
            Is(t.Tick(31001,30) == Alert.None, "reminder fires once per interval");
            t.Hold(31000);
            t.Observe(Mic.NoStream, 31400,30);
            Is(t.State == Mic.Active && !t.ReleaseIfReady(31400), "one quiet sample does not release a reply");
            t.Observe(Mic.Active, 32000,30);
            Is(!t.ReleaseIfReady(32000), "device change resets quiet streak");
            t.Observe(Mic.NoStream, 33000,30);
            t.Observe(Mic.NoStream, 34000,30);
            Is(t.Elapsed(34000)==0 && t.ReleaseIfReady(34000) && !t.ReleaseIfReady(34001), "release once on two quiet samples");
            t.Observe(Mic.Active, 35000,30);
            t.Hold(35100);
            t.Observe(Mic.Unknown, 36000,30);
            t.Observe(Mic.NoStream, 37000,30);
            t.Observe(Mic.NoStream, 38000,30);
            Is(!t.ReleaseIfReady(38000) && t.Waiting, "no automatic sound after detection gap");
            Is(!t.ReleaseIfReady(65100) && !t.Waiting, "pending speech expires");
            t.Observe(Mic.Active, 66000,30);
            t.Tick(72000,30);
            Is(t.State == Mic.Unknown && t.Elapsed(72000)==0, "stale status becomes unknown");
            t.Observe(Mic.Disabled, 72000,30);
            t.ToggleTimer(73000,30);
            Is(t.Armed && t.Remaining(74000)==29000, "independent manual timer");
            Is(t.Tick(103000,30)==Alert.Manual && !t.Armed, "manual alert works while monitor is off");
            t.ToggleTimer(104000,30); t.ToggleTimer(105000,30);
            Is(!t.Armed && t.Tick(148000,30)==Alert.None, "cancel leaves no stale alert");
            t.Observe(Mic.Active, 150000,30);
            t.ToggleTimer(150000,30);
            for(int i=151;i<181;i++) t.Observe(Mic.Active,i*1000,30);
            Is(t.Tick(180000,30)==Alert.Mic && !t.Armed, "coalesce simultaneous reminders");
            for(int i=181;i<211;i++) t.Observe(Mic.Active,i*1000,30);
            Is(t.Tick(210000,30)==Alert.Mic, "repeat on extended capture");
            t.Hold(210000); t.Cancel();
            Is(!t.ReleaseIfReady(210000), "cancel queued answer");
        }

        private static Frame Solid(Color color, long ms)
        {
            using (var image = new Bitmap(128,72))
            {
                using (var g = Graphics.FromImage(image)) g.Clear(color);
                return Frame.FromImage(image,ms);
            }
        }

        internal static bool Black(BitmapSource image, int x, int y)
        {
            if (image.Format!=PixelFormats.Bgra32 && image.Format!=PixelFormats.Pbgra32)
                image=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
            byte[] bytes = new byte[4];
            image.CopyPixels(new Int32Rect(x,y,1,1),bytes,4,0);
            return bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0 && bytes[3] == 255;
        }

        private static void TestImages()
        {
            var ring = new Ring();
            Is(Clip.Times(0,5000,48).Length == 20, "short clips sampled up to four times a second");
            Is(Clip.Times(8000,20000,48).SequenceEqual(Enumerable.Range(0,48).Select(i=>8125L + i*250)), "MP4 sampling grid");
            Is(Clip.Times(0,300000,48).Length == 48, "five-minute frame ceiling");
            bool overflow=false;
            try { Clip.Times(0,300001,48); } catch(ArgumentOutOfRangeException) { overflow = true; }
            Is(overflow,"reject overlong clips");
            for (int i=0; i<55; i++) ring.Push(Solid(Color.OrangeRed, i*200));
            var snapshots = ring.Snapshot(11000);
            Is(snapshots.Length == 48 && snapshots[0].Ms==1400, "frame ceiling");
            Is(ring.Snapshot(22800).Length == 1 && ring.Count(22801)==0, "inclusive 12-second cutoff without new frames");
            ring.Clear();
            Is(ring.Count(11000)==0, "discard ring");
            var b = new Board(snapshots,11000,false);
            Is(Board.Alternatives(snapshots.Select(f=>f.Signature).ToArray()).Length == 1,
               "no fake alternatives in a static clip");
            var events = new[]{new byte[1008], Enumerable.Repeat((byte)255,1008).ToArray(),
                new byte[1008], Enumerable.Repeat((byte)90,1008).ToArray(), new byte[1008]};
            var options = Board.Alternatives(events);
            Is(options.Length==2 && options[0][1]==1 && options[1][1]==3, "find another alert at the same location");
            var ramp = Enumerable.Range(0, 16).Select(x => Enumerable.Repeat((byte)(8*x),1008).ToArray()).ToArray();
            Is(Board.Alternatives(ramp).SelectMany(x => x).SequenceEqual(Board.Alternatives(ramp, false).SelectMany(x => x)),
               "steady fade does not invent a brief change");
            ramp[11] = Enumerable.Repeat((byte)230,1008).ToArray();
            var cues = Board.Alternatives(ramp);
            Is(cues[0].SequenceEqual(Board.PickSignatures(ramp)) && cues.Any(x => x.Contains(11)) && cues.Length <= 3,
               "transient selection keeps first choice and three-set limit");
            Is(b.Picks[0]==0 && b.Picks[2]==47 && Math.Abs(b.Picks[1]-24)<=1, "time prior for identical frames");
            b.Move(80); Is(b.Picks[1]==46, "middle cannot cross end");
            b.Move(-3); Is(b.Picks[1]==1, "middle cannot cross beginning");
            Is(b.Stamp(47)=="−0.20 s", "timestamp relative to freeze");
            Is(Board.Choose(new Frame[0]).Length==0 && Board.Choose(snapshots.Take(2).ToArray()).Length==2, "short boards");
            snapshots[11] = Solid(Color.Blue,2200);
            var pivot = Board.Choose(snapshots);
            Is(pivot[1]==11 && pivot[2]==47, "preserve a short visual change");
            var cover = new Redaction();
            Is(!cover.Add(new Rect(2,2,.1,.1)), "reject outside masks");
            Is(cover.Add(new Rect(.2,.15,.2,.2)), "mask in normalized coordinates");
            var masked = cover.Render(snapshots[0],128);
            Is(Black(masked,35,17) && !Black(masked,88,51), "opaque pixels and preserved neighbors");
            Is(Black(cover.Render(snapshots[11],64),18,8), "mask follows another frame and thumbnail");
            Is(cover.Signature(snapshots[11],new Rect(.22,.17,.12,.10)).All(c => c == 0),
               "local comparison respects opaque masks");
            Is(cover.Signature(snapshots[0],new Rect(.999,.999,.001,.001)).Length==1008, "tiny corner selection stays in bounds");
            cover.Undo();
            Is(cover.Count==0 && !Black(cover.Render(snapshots[0],128),35,17), "undo before export");
            var content = Redaction.ContentRect(320,320,1920,1080);
            Is(content==new Rect(0,70,320,180), "exclude letterbox from normalized mask");
            for(int i=0; i<40; i++) cover.Add(new Rect(0,0,.1,.1));
            Is(cover.Count==Redaction.Limit, "bounded masks");
            cover.Reset();
            Is(cover.Count==0, "mask reset");
            Directory.CreateDirectory("build/fixtures");
            string prefix = "build/fixtures/synthetic";
            File.WriteAllBytes(prefix+".jpg",snapshots[11].Encoded);
            using (var pic = Practice.Scene(.5f)) pic.Save(prefix+".png",System.Drawing.Imaging.ImageFormat.Png);
            Is(Frame.Import(prefix+".jpg",0).Width==128 && Frame.Import(prefix+".png",1).Height==540, "PNG and JPEG import");
            File.WriteAllText(prefix+"-bad.png","not a picture");
            bool rejected = false;
            try { Frame.Import(prefix+"-bad.png",0); } catch (Exception) { rejected = true; }
            Is(rejected, "malformed image rejected");
        }

        private static void TestText()
        {
            var p = new Preferences { Chinese = false, Wait = false, Rate = 3, Monitor = false,
                                      Voice = "Test", Hotkey = 5, Seconds = 300 };
            Is(p.Lines().SequenceEqual(Preferences.Parse(p.Lines()).Lines()), "settings round-trip");
            var legacy = Preferences.Parse(p.Lines().Take(7).ToArray());
            Is(!legacy.LightTheme && legacy.Lines().SequenceEqual(p.Lines()), "load preferences from v0.1");
            p.LightTheme = true;
            Is(Preferences.Parse(p.Lines()).LightTheme, "light theme persists");
            Is(!Preferences.Parse(p.Lines().Take(7).Concat(new[]{"invalid"}).ToArray()).LightTheme,
               "unknown theme uses dark palette");
            var malformed = Preferences.Parse(new[]{"en","-8","maybe","on","\r","99","12"});
            Is(malformed.Monitor && malformed.Voice=="" && malformed.Seconds==60 &&
                malformed.Rate==0 && malformed.Hotkey==8, "bad preferences use defaults");
            Is(p.Chord(1)=="Ctrl+Alt+F6" && Prompts.Shortcut(p).Contains("Ctrl+Alt+F5"), "instruction matches configured keys");
            Is(Reader.Plain(" one\r\n two\u0001 \tthree ")=="one two three", "plain single line speech");
            Is(Reader.Plain(new string('a',239) + "\U0001f642").Length == 239, "no split surrogate at speech limit");
            Is(Reader.Plain("<audio src='x'/>")=="<audio src='x'/>", "markup stays plain text");
            var alt = Enumerable.Range(0,4).Select(i => Prompts.Question(i,3,true,true)).ToArray();
            Is(alt.All(s => s.All(c => c >= 32 && c <= 126) && s.Contains("A, B, C") &&
                s.Contains("Simplified Chinese") && s.Contains("Enter")) && !alt[2].Contains("English"),
                "ASCII paste option preserves Chinese answers and translation");
            Is(!Prompts.Question(2,1,true,true).Contains("A, B") && !Prompts.Question(0,2,false).Contains("→ C"),
                "single and double prompts only reference visible frames");
            foreach(bool zh in new[]{false,true})
                Is(Enumerable.Range(0,4).Select(i => Prompts.Question(i,3,zh)).All(q =>
                    q.Contains("A → B → C") && q.Contains("Enter") && q.Contains("CueReplay")), "bounded prompts " + (zh ? "zh" : "en"));
        }

        private static int TestNative()
        {
            var s = new Studio(new Preferences { Chinese = false, Monitor = false, Hotkey = 0 });
            Application.Current.MainWindow = s.Main;
            s.Main.ShowActivated = false;
            s.Main.ShowInTaskbar = false;
            s.Main.WindowStartupLocation = WindowStartupLocation.Manual;
            s.Main.Left = s.Main.Top = -24000;
            s.Start();
            s.Main.Show();
            try { s.CheckNative(); }
            finally { s.Main.Close(); }
            Console.WriteLine("Native window checks passed.");
            return 0;
        }
    }

    internal sealed partial class Studio
    {
        public void Verify()
        {
            Checks.Is(sample && board.Picks.SequenceEqual(new[]{0,7,12}), "original practice scene");
            VerifyInspector();
            timing.Observe(Mic.Active,Now,60);
            Checks.Is(!prefs.Monitor || PreviewBlocked(),"active microphone prevents settings voice preview");
            timing.Observe(Mic.NotRunning,Now,60);
            Checks.Is(!prefs.Monitor || PreviewBlocked(),"one negative sample does not enable voice preview");
            timing.Observe(Mic.NotRunning,Now+500,60);
            Checks.Is(!PreviewBlocked(),"preview available once the mic is free");
            Select(1); Step(1); Checks.Is(board.Picks[1]==8, "keyboard step");
            ToggleArea();
            UseBox(new Rect(.25,.25,.30,.32));
            Checks.Is(!region.IsEmpty && CanRestorePicks && !finding && !masking && board.Picks[2]==12,
                "search a region within a frozen board");
            int prev = board.Picks[1];
            NextArea();
            Checks.Is(board.Picks[1] != prev && optionIndex==1 && options.Length<=3, "cycle compact regional alternatives");
            ToggleArea();
            Checks.Is(region.IsEmpty && !CanRestorePicks && options==null && board.Picks[1]==8, "region search undo restores hand-picked frames");
            ToggleArea(); ReturnToEdit();
            Checks.Is(!finding && !masking, "escape cancels pending area selection");
            cover.Add(new Rect(.02,.02,.2,.12));
            var png = Card();
            Checks.Is(Checks.Black(png,92,120) && Checks.Black(png,676,120) && Checks.Black(png,1260,120),
                "flat export masks all three panels");
            Checks.Is(!Checks.Black(png,300,260), "unmasked art survives export");
            var bytes = new byte[1800*612*4];
            var other = new byte[bytes.Length];
            Card(false).CopyPixels(bytes,1800*4,0);
            answer.Text = "Withheld private reply";
            Card(false).CopyPixels(other,1800*4,0);
            Checks.Is(bytes.SequenceEqual(other), "share a question without revealing any reply pixels");
            Card(true).CopyPixels(other,1800*4,0);
            Checks.Is(!bytes.SequenceEqual(other), "explicit opt-in includes reply in card");
            line.Text = "A short answer.";
            Checks.Is(answer.Text == line.Text, "voice bar and board share one text");
            timing.Observe(Mic.Active,Now,60); Speak();
            Checks.Is(timing.Waiting && !reader.Speaking, "active mic holds speech");
            line.Text += " More.";
            Checks.Is(!timing.Waiting, "editing cancels pending speech");
            Clear();
            Checks.Is(board.Empty && cover.Count==0 && line.Text=="" && answer.Text=="" && !answer.CanUndo && !line.CanUndo,
                "clear removes frames, masks, reply and text undo");
            var one = Practice.Create().Frames[0];
            Replace(new Board(new []{one},0,true),false);
            Checks.Is(Btn("Compare").Visibility == Visibility.Collapsed && Btn("Extract").Visibility == Visibility.Visible,
                "one frame still offers Read text");
            Checks.Is(shots.Length==1 && board.Stamp(0)=="#1", "single imported image");
            Replace(new Board(new []{one,one},1,true),false);
            using (var inspector = CreateInspector(false))
                Checks.Is(((StackPanel)inspector.Box.FindName("Sources")).Children.Count == 1, "two frames offer one pair");
            Checks.Is(shots.Length==2 && Find<Grid>("Film").Visibility==Visibility.Collapsed, "two images do not invent a third");
            Demo();
            focus = true;
            latinQuestion = prefs.Chinese = true;
            ReplayLabels();
            Checks.Is(Label("Brief").Text == Prompts.Question(goal,3,true,true) &&
                Label("Brief").Visibility == Visibility.Visible && Label("AnswerLabel").Visibility == Visibility.Visible,
                "review shows the exact question and a persistent answer target");
            focus = latinQuestion = false;
            foreach(bool zh in new[]{true,false})
            {
                prefs.Chinese=zh;
                Language();
                Checks.Is(Btn("Ask").Content.ToString().Contains("Skydive") && Label("Placeholder").Text.Contains("Enter"),
                    "language controls " + (zh ? "zh" : "en"));
            }
        }

        public void CheckNative()
        {
            Main.UpdateLayout();
            Checks.Is(Main.IsLoaded && Find<Grid>("ImageArea").ActualHeight>110,"native window layout");
            Checks.Is(timing.State==Mic.Disabled && !shortcuts.Has(0),"disabled options stay off");
            var width = Main.Width;
            var height = Main.Height;
            Main.Width = Main.MinWidth;
            Main.Height = Main.MinHeight;
            Main.UpdateLayout();
            SetTheme(true);
            Main.UpdateLayout();
            Checks.Is(Btn("Focus").Content == null && Btn("Focus").ToolTip != null &&
                Find<Grid>("Root").Background == UI.Brush("Paper"), "compact native controls keep their names in light mode");
            Main.Width = width;
            Main.Height = height;
            SetTheme(false);
            Main.UpdateLayout();
            Checks.Is(Btn("Focus").ActualWidth > 78 && Btn("Focus").Content != null &&
                Main.ActualWidth >= 920, "native resize restores the full action without clipping");
            VerifyShotFocus();
            var key = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(Main), Environment.TickCount, System.Windows.Input.Key.Right)
                { RoutedEvent = System.Windows.Input.Keyboard.KeyDownEvent };
            shots[1].RaiseEvent(key);
            Checks.Is(key.Handled && board.Picks[1] == 8, "right arrow scrubs the focused frame");
            var owner = new System.Windows.Interop.WindowInteropHelper(Main).Handle;
            using (var keys = new Shortcuts(owner, i => {}))
            {
                var busy = keys.Set(8);
                Checks.Is(Enumerable.Range(0,3).All(i => keys.Has(i) != busy.Contains(i)), "WM_HOTKEY registration or explicit conflict");
                Console.WriteLine("Registered {0}/3 default chords.",3-busy.Count);
                keys.Set(0);
                Checks.Is(!keys.Has(0) && !keys.Has(1) && !keys.Has(2), "release global shortcuts");
            }
            var tip = CreateCaption("In B, go left.");
            tip.Left = -27000;
            tip.Top = -27000;
            tip.Show();
            var handle = new System.Windows.Interop.WindowInteropHelper(tip).Handle;
            const int layered = 0x80000;
            int mask = PassiveStyle | layered;
            Checks.Is((GetWindowLongW(handle,-20)&mask)==mask && !tip.IsActive, "layered click-through caption never activates");
            tip.Close();
            Bar.Left = Bar.Top = -22000;
            Bar.Show();
            Bar.UpdateLayout();
            Checks.Is(!Bar.IsActive && Bar.ActualHeight > 80 && line.ActualWidth > 170, "non-activating speech bar and answer field");
            Bar.Hide();
            var peer = new System.Windows.Automation.Peers.TextBoxAutomationPeer(answer);
            var provider = (System.Windows.Automation.Provider.IValueProvider)peer.GetPattern(
                System.Windows.Automation.Peers.PatternInterface.Value);
            provider.SetValue("First check the amber ring.");
            Checks.Is(line.Text == "First check the amber ring.", "accessibility text entry reaches bar");
            timing.Observe(Mic.Active,Now,30); prefs.Monitor = true;
            var e = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(Main),Environment.TickCount,System.Windows.Input.Key.Enter);
            e.RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent;
            answer.RaiseEvent(e);
            Checks.Is(e.Handled && timing.Waiting && !reader.Speaking,"Enter from reply field reaches guarded voice path");
            Lock();
            Checks.Is(!timing.Waiting && board.Empty && answer.Text.Length==0,"session lock clears volatile data");
        }
    }
}
