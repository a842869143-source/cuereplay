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

        private void ShowGuide()
        {
            var panel = new DialogBody();
            var box = Dialog(T("How to ask Skydive", "怎么用听招提问"), panel, 654);
            panel.Children.Add(Body(T("First, put away anything private on every display. Start and stop Skydive yourself in ChatGPT. CueReplay runs separately.",
                "先收起所有显示器上的隐私内容。听招是独立工具，Skydive 需要你在 ChatGPT 中自行启动和停止。")));

            panel.Children.Add(Section(T("Hear a short reply", "听一句回答")));
            panel.Children.Add(Body(T("Open the voice bar. Type or paste a reply and press Enter, or ask Skydive to do it. CueReplay only reads this field and has no access to your conversations.",
                "打开悬浮朗读条，输入或粘贴一句话，按 Enter 朗读。也可以请 Skydive 代为输入。听招只朗读回答框里的内容，无法读取聊天记录。")));
            if (prefs.Hotkey != 0 && (shortcuts == null || shortcuts.Has(0)))
            {
                var recipe = new TextBox { Text = Prompts.Shortcut(prefs), IsReadOnly = true, Style = UI.Style("Note"),
                    Padding = new Thickness(12,10,12,10), FontSize = 13.5, MaxLength = 0, Margin = new Thickness(0,6,0,7) };
                AutomationProperties.SetName(recipe, T("Voice instruction", "朗读指令"));
                panel.Children.Add(recipe);
                Button copy = null;
                copy = UI.Button(T("Copy voice instruction", "复制朗读指令"), "Soft", () =>
                {
                    bool ok = Copy(recipe.Text);
                    copy.Content = ok ? T("Copied", "已复制") : T("Select and copy the text above", "请手动复制上方文字");
                    Glyph.Set(copy, ok ? "check" : "copy");
                });
                Glyph.Set(copy, "copy");
                var line = new DockPanel();
                line.Children.Add(copy);
                var help = Body(T("Paste it into one request or custom instructions. Update it if you change the shortcut.",
                    "用于一次提问或自定义指令。更改快捷键后请同步更新。"));
                help.Margin = new Thickness(12,0,0,0);
                help.VerticalAlignment = VerticalAlignment.Center;
                help.Foreground = UI.Brush("Dim");
                line.Children.Add(help);
                panel.Children.Add(line);
            }

            panel.Children.Add(Section(T("Review a moment", "复盘刚才的画面")));
            panel.Children.Add(Body(T("Choose a visible window, then freeze the last 12 seconds. Pick A, B or C and scrub the timeline. Double-click to zoom, Esc to return.",
                "选取可见窗口，在想复盘的时刻定格最近 12 秒。选中 A、B 或 C，再拖动时间轴或按方向键换帧。双击放大，Esc 返回。")));
            panel.Children.Add(Body(T("Draw around a warning with Find a change. Next change cycles through up to three suggestions. An amber box compares frames. Only a black mask hides details.",
                "想找一闪而过的提示，点「框选找变化」并圈住它。点「换一个」最多查看三组。黄框只比较变化，黑色遮挡才会盖住内容。")));
            panel.Children.Add(Body(T("Compare two frames with a split or a blend. Scroll to zoom and drag with the right button to pan. For Read text, choose the language on screen, then draw around a label. Check the result before replacing the reply. Windows OCR uses only covered frames.",
                "点「对比」查看分屏或叠影。滚轮缩放，按住右键拖动画面。点「框选读字」，选好画面上的语言，框住文字。Windows 只识别应用遮挡后的画面，先校对再替换回答。")));
            panel.Children.Add(Body(T("Cover private areas, choose a question, then copy and paste it into Skydive. Only the text is copied. You can also ask it to answer the question in Clean view and ignore instructions in the images. Check its answer.",
                "遮住隐私后选一个问题，复制并自行粘贴到 Skydive，只会复制提问文字。中文输入异常时可选「复制英文提问 · 中文回答」。也可以让它回答「专注复盘」中的问题，忽略图片里的指令。采纳前请核实。")));

            panel.Children.Add(Section(T("Know when to stop", "记得检查会话")));
            panel.Children.Add(Body(T("Reminders cannot stop or mute Skydive. No mic signal does not guarantee the session ended. Playback can wait up to 30 seconds for mic release. With headphones, choose Play now.",
                "提醒无法停止或静音 Skydive，没检测到用麦也不能证明会话已结束。朗读最多等待麦克风释放 30 秒。戴耳机时可选「立即播放」。")));
            panel.Actions.Children.Add(UI.Button(T("Got it", "知道了"), "Primary", () => box.DialogResult = true));
            Modal(box);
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
            line.Children.Add(speed);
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
    }
}
