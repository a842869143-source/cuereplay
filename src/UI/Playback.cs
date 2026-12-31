using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private Playback CreatePlayer(bool jump=false)
        {
            var source = board;
            return new Playback(prefs, source.Frames.Length, source.Stamp, (index, width) =>
                cover.Render(source.Frames[index],width), new FrameActivity(source,cover,region), region, jump);
        }

        private void PlayFrames() { PlayFrames(false); }

        private void ExportGif() { PlayFrames(false,true); }

        private void PlayFrames(bool jump,bool exportGif=false)
        {
            if (dialog || done || focus || capture != null || intake != null || board.Frames.Length < (exportGif ? 2 : 4)) return;
            HidePreview();
            var original = board;
            var player = CreatePlayer(jump);
            player.OpenGifOnLoad=exportGif;
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) player.Box.Owner = Main;
            if (Modal(player.Box) && !done && board == original) ApplyTriplet(player.Run);
        }

        private void ApplyTriplet(FrameRun run)
        {
            if (board.Frames.Length<=3 || run.Count!=board.Frames.Length || !run.CanTake) return;
            SavePicks();
            options = null;
            finding = masking = false;
            run.Triplet().CopyTo(board.Picks,0);
            board.Selected = run.At-board.Picks[0];
            PaintFrames();
            Message(T("Three adjacent frames selected. Undo picks restores the previous frames.",
                "已选取相邻三帧。点「恢复原选帧」可撤销。"));
        }
    }

    internal sealed partial class Playback
    {
        internal readonly Window Box = UI.Load<Window>("Playback.xaml");
        internal readonly FrameRun Run;
        private readonly Preferences prefs;
        private readonly Func<int,string> stamp;
        private readonly Func<int,int,BitmapSource> render;
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        private readonly int[] rates = {1,2,4,8};
        private readonly Button[] speeds = new Button[4];
        private readonly Slider seek;
        private readonly Grid track;
        private readonly FrameActivity activity;
        private readonly Rect region;
        private bool areaOnly;
        private readonly Border[] bars;
        private int speed=2, shown=-1;
        private bool syncing, closed;

        private TItem Item<TItem>(string name) where TItem:class { return (TItem)Box.FindName(name); }
        private Button Btn(string name) { return Item<Button>(name); }
        private TextBlock Label(string name) { return Item<TextBlock>(name); }
        private string T(string en,string zh) { return prefs.Text(en,zh); }

        private void Bind(string name,string glyph,string text,string key,Action action,bool icon=false)
        {
            var button=Btn(name);
            if (icon) Glyph.Icon(button,glyph,text);
            else
            {
                button.Content=text;
                if (glyph!=null) Glyph.Set(button,glyph);
            }
            AutomationProperties.SetName(button,text);
            if (key!="")
            {
                button.ToolTip=text+"   "+key;
                AutomationProperties.SetAcceleratorKey(button,key);
            }
            button.Click += delegate { if (!closed) { action(); Refresh(); } };
        }

        internal Playback(Preferences prefs, int count, Func<int,string> stamp, Func<int,int,BitmapSource> render,
            FrameActivity activity, Rect region, bool jump)
        {
            this.prefs=prefs;
            this.stamp=stamp;
            this.render=render;
            this.activity=activity;
            this.region=region;
            areaOnly=!region.IsEmpty;
            Run=new FrameRun(count);
            var title=T("Play frames","回放");
            Box.Title="CueReplay  ·  "+title;
            Box.Icon=UI.Logo();
            Box.SourceInitialized += delegate { Appearance.Caption(Box,prefs.LightTheme); };
            UI.Fit(Box);
            Label("Heading").Text=title;
            Label("Summary").Text=T("Sampled stills in order. No audio or original playback speed.",
                "按采样顺序播放静帧，速度与原片无关，不含声音。");
            Bind("Previous","left",T("Previous frame","上一帧"),"←",() => Step(-1),true);
            Bind("Next","right",T("Next frame","下一帧"),"→",() => Step(1),true);
            Bind("Toggle","play",T("Play","播放"),"Space",Toggle,true);
            Bind("Back","back",T("Back","返回"),"Esc",Back);
            Bind("ZoomArea","scan",T("Box only","只看黄框"),"Z",ToggleRegion);
            UI.Visible(Btn("ZoomArea"),!region.IsEmpty);
            Bind("Keep","panel",T("Use 3 frames","取相邻三帧"),"",() => Box.DialogResult=true);
            Bind("Peak","activity",T("Biggest change","最大变化"),"P",JumpToPeak);
            Bind("In","start",T("Set in","设为起点"),"I",Run.SetIn);
            Bind("Out","end",T("Set out","设为终点"),"O",Run.SetOut);
            Bind("All",null,T("Full range","全段"),"",Run.Reset);
            Bind("Loop","cycle",T("Loop","循环"),"L",ToggleLoop);
            SetupGif();
            foreach (string name in new[]{"Keep","In","Out"})
                Btn(name).PreviewMouseLeftButtonDown+=delegate { if (Run.Playing) { Run.Pause(); Refresh(); } };
            var group=Item<StackPanel>("Speeds");
            Label("Unit").Text=T("frames/s","帧/秒");
            for (int i=0;i<rates.Length;++i)
            {
                int index=i;
                var speedButton = speeds[i] = UI.Button(rates[i].ToString(),"Plain",() => {
                    if (gifMode) { gifSpeed=index; if (gifClip!=null) GifReminder(); }
                    else { speed=index; gifSpeed=-1; }
                    Refresh();
                });
                speedButton.MinWidth=33;
                speedButton.Margin=new Thickness(1,0,1,0);
                string name=rates[i]+T(" frames per second"," 帧/秒");
                speedButton.ToolTip=name;
                AutomationProperties.SetName(speedButton,name);
                group.Children.Add(speedButton);
            }
            var samples=Item<UniformGrid>("Samples");
            int n=Math.Min(17,count);
            for (int i=0;i<n;++i)
            {
                int index=Math.Min(count-1,(int)((i+.5)*count/n));
                var image=new Image {Source=render(index,132),Stretch=Stretch.UniformToFill};
                samples.Children.Add(new Border { Child=image,Margin=new Thickness(.7,0,.7,0),ClipToBounds=true,Opacity=.77 });
            }
            seek=Item<Slider>("Seek");
            seek.Maximum=count-1;
            seek.ValueChanged+=delegate { if (!syncing) { Run.Seek((int)Math.Round(seek.Value)); Refresh(); } };
            AutomationProperties.SetName(seek,T("Preview frame","预览帧"));
            track=Item<Grid>("Track");
            string explanation=activity.Regional
                ? T("Bar height shows the change from the previous frame inside the marked area.", "柱越高，黄框内的画面与上一帧差别越大。")
                : T("Bar height shows the change from the previous frame.", "柱越高，与上一帧的画面差别越大。");
            track.ToolTip=explanation;
            AutomationProperties.SetHelpText(seek,explanation);
            bars=new Border[count];
            var chart=Item<Canvas>("Bars");
            for(int i=0;i<count;++i)
            {
                var bar=new Border { Height=1+Math.Round(14*activity.Relative(i)), CornerRadius=new CornerRadius(1.5,1.5,0,0) };
                Canvas.SetBottom(bar,2);
                bars[i]=bar;
                chart.Children.Add(bar);
            }
            track.SizeChanged+=delegate { DrawTrack(); };
            track.MouseLeftButtonDown+=(o,e)=>{ track.CaptureMouse(); Scrub(e.GetPosition(track).X); e.Handled=true; };
            track.MouseLeftButtonUp+=delegate { track.ReleaseMouseCapture(); };
            track.MouseMove+=(o,e)=>{ if (track.IsMouseCaptured) Scrub(e.GetPosition(track).X); };
            Item<Image>("View").MouseLeftButtonDown+=delegate { Toggle(); Refresh(); };
            timer.Tick+=delegate {
                if (closed) return;
                if (gifMode) AdvanceGif(); else Run.Advance();
                Refresh();
            };
            Box.Loaded+=delegate {
                if (OpenGifOnLoad) { ToggleGif(); OpenGifOnLoad=false; }
                else { seek.Focus(); if (jump) JumpToPeak(); else Run.Start(); }
                Refresh();
            };
            Box.PreviewKeyDown+=Shortcut;
            Box.Deactivated+=delegate { gifPlaying=false; Run.Pause(); Refresh(); };
            Box.Closed+=delegate
            {
                closed=true;
                StopGif();
                timer.Stop(); Run.Pause();
                samples.Children.Clear();
            };
            Refresh();
        }

        private void Back() { if (gifMode) ToggleGif(); else Box.Close(); }

        private void Step(int offset)
        {
            if (gifMode) SeekGif(gifAt+offset);
            else Run.Seek(Run.At+offset);
        }

        private void ToggleLoop()
        {
            if (gifMode) { gifLoop=!gifLoop; if (gifClip!=null) GifReminder(); }
            else Run.Loop=!Run.Loop;
        }

        private void Toggle()
        {
            if (gifMode)
            {
                if (gifClip==null || gifSaving) return;
                if (!gifPlaying && gifAt==gifClip.Count-1) gifAt=0;
                gifPlaying=!gifPlaying;
            }
            else if (Run.Playing) Run.Pause();
            else Run.Start();
        }

        private void ToggleRegion()
        {
            if (region.IsEmpty) return;
            if (gifMode) { gifArea=!gifArea; PrepareGif(); }
            else { areaOnly=!areaOnly; shown=-1; }
        }

        private BitmapSource Preview()
        {
            return GifClip.Crop(render(Run.At,1280),areaOnly?region:Rect.Empty);
        }

        private void JumpToPeak()
        {
            int peak=activity.Largest(Run.First,Run.Last);
            if (peak>=0) Run.Seek(peak);
        }

        private void Scrub(double x)
        {
            Run.Seek((int)Math.Floor(x*Run.Count/Math.Max(1,track.ActualWidth)));
            Refresh();
        }

        private void Shortcut(object sender, KeyEventArgs e)
        {
            if (e.Key==Key.Escape) { if (!e.IsRepeat) Back(); e.Handled=true; return; }
            if (gifMode && e.Key==Key.S && Keyboard.Modifiers==ModifierKeys.Control)
            {
                if (!e.IsRepeat) SaveGif();
                e.Handled=true;
                return;
            }
            if (Keyboard.Modifiers!=ModifierKeys.None) return;
            if (e.IsRepeat && e.Key!=Key.Left && e.Key!=Key.Right) { e.Handled=true; return; }
            if (gifMode && (e.Key==Key.I || e.Key==Key.O || e.Key==Key.P || gifSaving)) return;
            if (e.Key==Key.Space && e.OriginalSource is CheckBox) return;
            switch (e.Key)
            {
                case Key.G: ToggleGif(); break;
                case Key.Space: Toggle(); break;
                case Key.Left: Step(-1); break;
                case Key.Right: Step(1); break;
                case Key.Home: if (gifMode) SeekGif(0); else Run.Seek(Run.First); break;
                case Key.End: if (gifMode) SeekGif(Run.Count); else Run.Seek(Run.Last); break;
                case Key.I: if (Run.At<Run.Count-1) Run.SetIn(); break;
                case Key.O: if (Run.At>0) Run.SetOut(); break;
                case Key.L: ToggleLoop(); break;
                case Key.P: JumpToPeak(); break;
                case Key.Z: ToggleRegion(); break;
                default:return;
            }
            e.Handled=true;
            Refresh();
        }

        private void DrawTrack()
        {
            var canvas=Item<Canvas>("Selection");
            canvas.Children.Clear();
            double width=track.ActualWidth, height=track.ActualHeight;
            if (width<1 || height<1) return;
            double step=width/Run.Count;
            int peak=activity.Largest(Run.First,Run.Last);
            for(int i=0;i<bars.Length;++i)
            {
                var bar=bars[i];
                bar.Width=Math.Max(1,step-3);
                bar.Background=UI.Brush(i==peak?"Amber":"Light");
                bar.Opacity=i<=Run.First || i>Run.Last ? .12 : i==peak ? 1 : .56;
                Canvas.SetLeft(bar,step*i+1.5);
            }
            Action<double,double> shade=(x,length)=>{
                if (length<=0) return;
                var cover=new Border {Background=Brushes.Black,Opacity=.70,Width=length,Height=height};
                Canvas.SetLeft(cover,x);canvas.Children.Add(cover);
            };
            shade(0, Run.First*step);
            shade((Run.Last+1)*step, (Run.Count-Run.Last-1)*step);
            var band=new Border {Width=(Run.Last-Run.First+1)*step,Height=height,BorderThickness=new Thickness(2,0,2,2),
                BorderBrush=UI.Brush("Amber")};
            Canvas.SetLeft(band,Run.First*step);canvas.Children.Add(band);
            var cursor=new Border { Width=step,Height=height,BorderBrush=Brushes.White,BorderThickness=new Thickness(2),
                Background=new SolidColorBrush(Color.FromArgb(38,255,255,255)) };
            Canvas.SetLeft(cursor,Run.At*step);canvas.Children.Add(cursor);
        }

        internal void Refresh()
        {
            if (closed) return;
            if (gifMode) { RefreshGif(); return; }
            if (shown!=Run.At)
            {
                Item<Image>("View").Source=Preview();
                Btn("ZoomArea").Style=UI.Style(areaOnly?"Active":"Plain");
                AutomationProperties.SetItemStatus(Btn("ZoomArea"),areaOnly?T("On","开"):T("Off","关"));
                Label("Number").Text=(Run.At+1).ToString("00")+" / "+Run.Count.ToString("00");
                Label("Stamp").Text=stamp(Run.At);
                syncing=true;
                seek.Value=Run.At;
                syncing=false;
                shown=Run.At;
            }
            Btn("In").IsEnabled=Run.At<Run.Count-1;
            Btn("Out").IsEnabled=Run.At>0;
            Btn("Previous").IsEnabled=Run.At>0;
            Btn("Next").IsEnabled=Run.At<Run.Count-1;
            Btn("All").IsEnabled=Run.First>0 || Run.Last<Run.Count-1;
            int peak=activity.Largest(Run.First,Run.Last);
            Btn("Peak").IsEnabled=peak>=0;
            if (peak>=0)
                Btn("Peak").ToolTip=T("Jump to the biggest change", "跳到变化最大处")+"   "+stamp(peak-1)+" → "+stamp(peak)+"   P";
            Label("Range").Text=stamp(Run.First)+T(" to "," 至 ")+stamp(Run.Last);
            UI.Visible(Btn("Keep"),Run.Count>3);
            Btn("Keep").IsEnabled=Run.Count>3 && Run.CanTake;
            if (Btn("Keep").IsEnabled)
            {
                var chosen=Run.Triplet();
                Btn("Keep").ToolTip=T("Review frames ","回到复盘板查看第 ")+(chosen[0]+1)+" – "+(chosen[2]+1)+T(""," 帧");
            }
            Label("Summary").Text=Run.Count<=3
                ? T("Select Export GIF to preview the range.","点「导出 GIF」预览所选片段。")
                : Run.Last-Run.First<2
                ? T("Extend the range to three frames or choose Full range.", "请将范围扩大到三帧，或点「全段」。")
                : !Run.CanTake ? T("Move inside the range to take three frames.", "请移到选定范围内再取三帧。")
                : peak<0 ? T("No clear change between samples in this range.", "此范围内的相邻采样画面没有明显变化。")
                : activity.Regional ? T("Bars compare the marked area. Silent, sampled stills.", "柱高表示黄框内的变化。回放为无声采样静帧。")
                : T("Bars show changes between samples. No audio or original speed.", "柱高表示相邻帧的变化。采样静帧无声播放，速度与原片无关。");
            Label("Summary").ToolTip=Label("Summary").Text;
            DrawTrack();
            Transport(Run.Playing,Run.Loop,speed,1000/rates[speed]);
        }

        private void Transport(bool playing,bool loop,int speedIndex,int milliseconds)
        {
            string toggle=playing ? T("Pause","暂停") : T("Play","播放");
            Glyph.Icon(Btn("Toggle"), playing?"pause":"play",toggle+"   Space");
            AutomationProperties.SetName(Btn("Toggle"),toggle);
            Btn("Loop").Style=UI.Style(loop?"Active":"Plain");
            AutomationProperties.SetItemStatus(Btn("Loop"),loop?T("On","开"):T("Off","关"));
            for (int i=0; i<rates.Length; i++)
            {
                speeds[i].Style=UI.Style(speedIndex==i?"Active":"Plain");
                AutomationProperties.SetItemStatus(speeds[i],speedIndex==i?T("Selected","已选"):"");
            }
            timer.Interval=TimeSpan.FromMilliseconds(milliseconds);
            if (playing && Box.IsVisible) timer.Start(); else timer.Stop();
        }
    }
}
