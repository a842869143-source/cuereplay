using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private sealed class DialogBody : StackPanel
        {
            public readonly StackPanel Actions = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right };
        }

        private Window Dialog(string heading, DialogBody panel, int width)
        {
            // Keep the heading and actions reachable even at low resolution or high DPI.
            var page = new DockPanel { Background = UI.Brush("Paper") };
            var title = new TextBlock { Text = heading, Style = UI.Style("Title"),
                Margin = new Thickness(24,19,24,12), TextWrapping = TextWrapping.Wrap };
            var footer = new Border { Padding = new Thickness(24,13,24,14), BorderThickness = new Thickness(0,1,0,0),
                BorderBrush = UI.Brush("Rule"), Background = UI.Brush("Chrome"), Child = panel.Actions };
            DockPanel.SetDock(title,Dock.Top);
            DockPanel.SetDock(footer,Dock.Bottom);
            page.Children.Add(title);
            page.Children.Add(footer);
            panel.Margin = new Thickness(24,0,24,17);
            page.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            var box = new Window { Title = "CueReplay", ResizeMode = ResizeMode.NoResize, Content = page,
                ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Width = width, MaxHeight = Math.Max(320, Math.Min(824, SystemParameters.WorkArea.Height - 16)),
                SizeToContent = SizeToContent.Height };
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) box.Owner = Main;
            box.SourceInitialized += delegate { Appearance.Caption(box, prefs.LightTheme); };
            UI.Fit(box);
            return box;
        }

        private static TextBlock Body(string text)
        {
            return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, LineHeight = 20,
                Margin = new Thickness(0,3,0,4), Foreground = UI.Brush("Muted"), FontSize = 13.5 };
        }

        private static TextBlock Section(string text)
        {
            return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0,13,0,3), Foreground = UI.Brush("Harbor"), FontSize = 15 };
        }

        private Button Cancel(Window box)
        {
            var b = UI.Button(T("Cancel", "取消"), "Control", () => box.DialogResult = false);
            b.Margin = new Thickness(5,0,9,0);
            b.IsCancel = true;
            return b;
        }

        private bool Modal(Window box)
        {
            if (dialog) return false;
#if CUEREPLAY_TEST
            if (inspectDialog != null) { inspectDialog(box); return false; }
#endif
            dialog = true;
            activeDialog = box;
            try { return box.ShowDialog() == true; }
            finally { activeDialog = null; dialog = false; }
        }


        private static CheckBox Toggle(string text, bool value)
        {
            return new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0,5,0,5), FontSize = 14 };
        }

        private static ComboBox Menu(StackPanel panel, string name, string[] values, int selected)
        {
            var box = new ComboBox { ItemsSource = values, SelectedIndex = Math.Max(0, selected),
                Margin = new Thickness(0,4,0,6), Padding = new Thickness(8,5,8,5) };
            AutomationProperties.SetName(box, name);
            panel.Children.Add(box);
            return box;
        }

        private void ShowSettings()
        {
            var panel = new DialogBody();
            var box = Dialog(T("Voice and reminders", "朗读与提醒"), panel, 598);
            panel.Children.Add(Section(T("Windows voice", "Windows 系统语音")));
            var voices = new[] { T("Automatic · Chinese or English", "自动选择中文或英文") }
                .Concat(reader.Voices.Select(v => v.Name + "  (" + v.Culture.Name + ")")).ToArray();
            var voice = Menu(panel, T("Windows voice", "Windows 系统语音"), voices, reader.Voices.FindIndex(v => v.Name == prefs.Voice) + 1);
            if (reader.Voices.Count == 0)
                panel.Children.Add(Body(T("No compatible voices. Install a Windows desktop speech voice first.",
                    "没有兼容的语音。请先安装 Windows 桌面语音。")));
            var rate = new Slider { Minimum = -4, Maximum = 5, Value = prefs.Rate, IsSnapToTickEnabled = true,
                TickFrequency = 1, SmallChange = 1, LargeChange = 1, IsMoveToPointEnabled = true };
            AutomationProperties.SetName(rate, T("Speaking rate", "朗读速度"));
            var speed = Body("");
            speed.MinWidth = 124;
            speed.VerticalAlignment = VerticalAlignment.Center;
            Action rateText = () => speed.Text = T("Speaking rate   ", "朗读速度   ") + ((int)rate.Value).ToString("+0;-0;0");
            rateText();
            rate.ValueChanged += delegate { rateText(); };
            var line = new DockPanel { Margin = new Thickness(0,2,0,3) };
            AttachPreview(box,line,voice,rate);
            line.Children.Add(speed);
            rate.VerticalAlignment=VerticalAlignment.Center;
            line.Children.Add(rate);
            panel.Children.Add(line);
            panel.Children.Add(Section(T("Remind me to check Skydive", "提醒我检查 Skydive")));
            var reminder = Menu(panel, T("Reminder interval", "提醒间隔"), Preferences.Intervals.Select(x => UI.Time(x*1000)).ToArray(),
                Array.IndexOf(Preferences.Intervals, prefs.Seconds));
            var watch = Toggle(T("Check Windows mic sessions for Skydive.exe", "检测 Windows 中 Skydive.exe 的用麦会话"), prefs.Monitor);
            var guard = Toggle(T("Wait for mic release before reading a reply", "朗读前先等待麦克风释放"), prefs.Wait);
            watch.Click += delegate { guard.IsEnabled = watch.IsChecked == true; };
            guard.IsEnabled = prefs.Monitor;
            panel.Children.Add(watch);
            panel.Children.Add(guard);
            panel.Children.Add(Body(T("An active stream starts repeated reminders. A manual reminder rings once. CueReplay reads no audio, cannot stop Skydive and does not measure your allowance.",
                "检测到用麦后会定时提醒。手动倒计时只提醒一次。此工具不读取音频，不会停止 Skydive，也不统计额度。")));
            panel.Children.Add(Section(T("Global shortcuts", "全局快捷键")));
            var keys = Menu(panel, T("Global shortcuts", "全局快捷键"), Preferences.Keys.Select(k => k == 0 ? T("Off", "关闭") :
                "Ctrl + Alt + F" + k + "   /   F" + (k+1) + "   /   F" + (k+2)).ToArray(),
                Array.IndexOf(Preferences.Keys,prefs.Hotkey));
            panel.Children.Add(Body(T("Show the voice bar, freeze or show the board, replay or stop speech.",
                "依次为打开并聚焦悬浮条、定格或打开复盘板、重播或停止朗读。")));
            if (shortcuts != null && prefs.Hotkey != 0)
            {
                var missing = Enumerable.Range(0,3).Where(i => !shortcuts.Has(i)).Select(i => prefs.Chord(i));
                if (missing.Any()) panel.Children.Add(Body(T("Unavailable · ", "不可用  ") + string.Join(", ", missing)));
            }
            panel.Children.Add(Body(T("Only preferences are stored on this PC. Saving resets timers.",
                "只在这台电脑上保存偏好设置，保存会重置提醒计时。")));
            var row = panel.Actions;
            row.Children.Add(Cancel(box));
            row.Children.Add(UI.Button(T("Save settings", "保存设置"), "Primary", () => box.DialogResult = true));
            if (!Modal(box)) return;
            StopVoice();
            EndAlert();
            prefs.Voice = voice.SelectedIndex > 0 ? reader.Voices[voice.SelectedIndex-1].Name : "";
            prefs.Rate = (int)rate.Value;
            prefs.Seconds = Preferences.Intervals[reminder.SelectedIndex];
            prefs.Monitor = watch.IsChecked == true;
            prefs.Wait = guard.IsChecked == true;
            prefs.Hotkey = Preferences.Keys[keys.SelectedIndex];
            Configure();
            if (!prefs.Save()) Message(T("Preferences apply to this run only.", "设置只在本次运行中生效。"));
        }

        private bool PreviewBlocked()
        {
            return done || reader.Speaking || timing.Waiting || timing.NeedHold(prefs.Monitor);
        }

        private void AttachPreview(Window box, DockPanel host, ComboBox voice, Slider rate)
        {
            Reader sampleVoice = null;
            bool closed=false, failed=false;
            var preview=new Button { Style=UI.Style("Soft"), Margin=new Thickness(14,0,0,0) };
            DockPanel.SetDock(preview,Dock.Right);
            host.Children.Add(preview);
            Func<string> name=()=>voice.SelectedIndex>0 ? reader.Voices[voice.SelectedIndex-1].Name : "";
            Action update=()=>{
                if (closed) return;
                bool blocked=PreviewBlocked();
                if (blocked && sampleVoice!=null && sampleVoice.Speaking) sampleVoice.Stop();
                bool playing=sampleVoice!=null && sampleVoice.Speaking;
                string label=playing ? T("Stop preview","停止试听") : failed ? T("Try again","重试试听") : T("Preview","试听");
                preview.Content=label;
                Glyph.Set(preview,playing?"stop":"play");
                AutomationProperties.SetName(preview,label);
                preview.IsEnabled=!blocked && reader.Voices.Count>0;
                ToolTipService.SetShowOnDisabled(preview,true);
                preview.ToolTip=reader.Voices.Count==0 ? T("No Windows voice available.","没有可用的 Windows 语音。")
                    : blocked ? T("Wait for speech to finish and the microphone to be free.","请等待朗读结束并确认麦克风已释放。")
                    : failed ? T("Check your output device and installed voice.","请检查输出设备和已安装的语音。")
                    : reader.PreviewLine(name(),prefs.Chinese);
            };
            Action stop=()=>{
                if (sampleVoice!=null) sampleVoice.Stop();
                failed=false;
                update();
            };
            preview.Click+=delegate
            {
                if (closed || PreviewBlocked()) { update(); return; }
                if (sampleVoice!=null && sampleVoice.Speaking) { stop(); return; }
                try
                {
                    failed=false;
                    if (sampleVoice==null)
                    {
                        sampleVoice=new Reader();
                        sampleVoice.Finished+=ok=>box.Dispatcher.BeginInvoke(new Action(()=>{
                            if (closed || sampleVoice.Speaking) return;
                            failed=!ok;
                            update();
                        }));
                    }
                    string chosen=name();
                    sampleVoice.Say(reader.PreviewLine(chosen,prefs.Chinese),chosen,(int)rate.Value);
                }
                catch (Exception) { failed=true; }
                update();
            };
            voice.SelectionChanged+=delegate { stop(); };
            rate.ValueChanged+=delegate { stop(); };
            box.Deactivated+=delegate { stop(); };
            bool last=PreviewBlocked();
            EventHandler tick=delegate
            {
                bool now=PreviewBlocked();
                if (now!=last) { last=now; update(); }
            };
            timer.Tick+=tick;
            box.Closed+=delegate
            {
                closed=true;
                timer.Tick-=tick;
                if (sampleVoice!=null) sampleVoice.Dispose();
            };
            update();
        }
    }
}
