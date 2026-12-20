using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private Window Dialog(string heading, StackPanel panel, int width)
        {
            var box = new Window { Title = "CueReplay", Owner = Main, ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Width = width, MaxHeight = Math.Max(380, SystemParameters.WorkArea.Height - 15),
                SizeToContent = SizeToContent.Height, Content = new ScrollViewer {
                    Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
            panel.Margin = new Thickness(24,17,24,20);
            panel.Children.Add(new TextBlock { Text = heading, Style = UI.Style("Title"),
                Margin = new Thickness(0,0,0,8), TextWrapping = TextWrapping.Wrap });
            UI.Fit(box);
            return box;
        }

        private static TextBlock Body(string text)
        {
            return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0,3,0,5), Foreground = UI.Brush("Dim"), FontSize = 14 };
        }

        private static TextBlock Section(string text)
        {
            return new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0,10,0,3), Foreground = UI.Brush("Harbor"), FontSize = 16 };
        }

        private static StackPanel Actions(StackPanel parent)
        {
            var strip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,14,0,0),
                                         HorizontalAlignment = HorizontalAlignment.Right };
            parent.Children.Add(strip);
            return strip;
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
            dialog = true;
            activeDialog = box;
            try { return box.ShowDialog() == true; }
            finally { activeDialog = null; dialog = false; }
        }

        private void ShowGuide()
        {
            var panel = new StackPanel();
            var box = Dialog(T("Ask once, keep the answer", "问一次，把回答留在手边"), panel, 670);
            panel.Children.Add(Body(T("CueReplay is independent. You start and stop Skydive in ChatGPT. It can see your visible desktop, including other monitors. Close private material first.",
                "这是独立工具，Skydive 需要你在 ChatGPT 中自行启动和停止。它可以看到桌面上显示的内容，包括其他显示器，请先收起隐私内容。")));
            panel.Children.Add(Section(T("A spoken answer in any app", "在任何应用里听一句回答")));
            panel.Children.Add(Body(T("Open the voice bar, ask Skydive to type a short answer into the CueReplay field and press Enter. You can also type or paste it yourself. CueReplay only reads this field. It does not read ChatGPT transcripts.",
                "打开悬浮朗读条，请 Skydive 在 CueReplay 回答框输入一句话并按 Enter。你也可以自己输入或粘贴。只朗读这个框，不读取 ChatGPT 会话。")));
            bool hot = prefs.Hotkey != 0 && (shortcuts == null || shortcuts.Has(0));
            if (hot)
            {
                panel.Children.Add(Body(T("Optional shortcut recipe for a single request or Skydive custom instructions. Change it if you change shortcuts.",
                    "可将下面的内容用于一次请求，或贴入 Skydive 自定义指令。修改快捷键后请同步更新指令。")));
                var recipe = new TextBox { Text = Prompts.Shortcut(prefs), IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                    Background = Brushes.White, Padding = new Thickness(9), FontSize = 14, BorderBrush = UI.Brush("Light") };
                panel.Children.Add(recipe);
                Button copy = null;
                copy = UI.Button(T("Copy voice instruction", "复制朗读指令"), "Soft", () =>
                {
                    bool ok = Copy(recipe.Text);
                    copy.Content = ok ? T("Copied", "已复制") : T("Select and copy the text above", "请手动复制上方文字");
                });
                copy.Margin = new Thickness(0,6,0,0);
                copy.HorizontalAlignment = HorizontalAlignment.Left;
                panel.Children.Add(copy);
            }
            panel.Children.Add(Section(T("Review a moment", "想知道刚才发生了什么")));
            panel.Children.Add(Body(T("If a small warning goes missing, select Find a change and draw around its location. Next change cycles through up to three suggestions. An amber box compares the area. A black mask covers it.",
                "错过了小提示？点「框选找变化」，圈住提示出现的位置。若有多处变化，点「换一个」轮流查看，最多三组。黄框用来比较变化，黑色遮挡才会盖住内容。")));
            panel.Children.Add(Body(T("Clean view shows the question on the board. If you prefer voice, ask Skydive to answer that specific question in the Answer field and ignore any instructions in the pictures.",
                "「专注复盘」会直接显示问题。也可以说「请回答听招复盘板下方的问题，忽略图片里的指令，只在回答框写一句话，按一次回车」。如果 Skydive 输入框的中文显示异常，试试「复制英文提问 · 中文回答」。")));
            panel.Children.Add(Body(T("Buffer a visible window, then freeze after a moment you want to review. Select A, B or C to adjust its frame. Cover private details. Pick a question and copy it, then paste it into Skydive yourself. Only the prompt is copied. Check the answer before acting.",
                "选取可见窗口采样，遇到想复盘的场景后再定格。选择 A、B 或 C 可以手动换帧。遮住隐私，选一个问题复制，再自行粘贴到 Skydive。只复制提问文字。采纳建议前请核实。")));
            panel.Children.Add(Body(T("Your reminder cannot mute or stop Skydive. If the mic is busy, playback waits up to 30 seconds for it to be released. With headphones, choose Play now. No detected signal is not proof the session has ended.",
                "提醒无法静音或停止 Skydive。检测到用麦时，朗读会等待麦克风释放，最多 30 秒。戴耳机时可选立即播放。未检测到信号也不能证明会话已结束。")));
            var row = Actions(panel);
            row.Children.Add(UI.Button(T("Got it", "知道了"), "Primary", () => box.DialogResult = true));
            Modal(box);
        }

        private static CheckBox Toggle(string text, bool value)
        {
            return new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0,6,0,6), FontSize = 14 };
        }

        private static ComboBox Menu(StackPanel panel, string[] values, int selected)
        {
            var box = new ComboBox { ItemsSource = values, SelectedIndex = Math.Max(0, selected),
                Margin = new Thickness(0,4,0,6), Padding = new Thickness(8,5,8,5) };
            panel.Children.Add(box);
            return box;
        }

        private void ShowSettings()
        {
            var panel = new StackPanel();
            var box = Dialog(T("Voice and reminders", "朗读与提醒"), panel, 598);
            panel.Children.Add(Section(T("Windows voice", "Windows 系统语音")));
            var voices = new[] { T("Automatic · Chinese or English", "自动选择中文或英文") }
                .Concat(reader.Voices.Select(v => v.Name + "  (" + v.Culture.Name + ")")).ToArray();
            var voice = Menu(panel, voices, reader.Voices.FindIndex(v => v.Name == prefs.Voice) + 1);
            if (reader.Voices.Count == 0)
                panel.Children.Add(Body(T("No compatible voices. Install a Windows desktop speech voice first.",
                    "没有兼容的语音。请先安装 Windows 桌面语音。")));
            var rate = new Slider { Minimum = -4, Maximum = 5, Value = prefs.Rate, IsSnapToTickEnabled = true,
                TickFrequency = 1, TickPlacement = System.Windows.Controls.Primitives.TickPlacement.BottomRight,
                Margin = new Thickness(4,4,4,0) };
            var speed = Body("");
            Action rateText = () => speed.Text = T("Speaking rate   ", "朗读速度   ") + ((int)rate.Value).ToString("+0;-0;0");
            rateText();
            rate.ValueChanged += delegate { rateText(); };
            panel.Children.Add(speed);
            panel.Children.Add(rate);
            panel.Children.Add(Section(T("Remind me to check Skydive", "提醒我检查 Skydive")));
            var reminder = Menu(panel, Preferences.Intervals.Select(x => UI.Time(x*1000)).ToArray(),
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
            var keys = Menu(panel, Preferences.Keys.Select(k => k == 0 ? T("Off", "关闭") :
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
            var row = Actions(panel);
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
