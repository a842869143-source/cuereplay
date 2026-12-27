using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void ToggleTimer()
        {
            timing.ToggleTimer(Now, prefs.Seconds);
            EndAlert();
            Message(timing.Armed ? T("Reminder set. CueReplay cannot stop Skydive.", "已设置提醒，需在 Skydive 里手动停止。")
                                 : T("Manual reminder canceled.", "手动提醒已取消。"));
            SignalUi();
        }

        private void Pulse()
        {
            if (done) return;
            long now = Now;
            if (caption != null && now >= expires) Unpin();
            var warning = timing.Tick(now, prefs.Seconds);
            if (warning != Alert.None) Remind(warning);
            CheckHeldReply();
            if (popupUntil != 0 && now >= popupUntil) { popupUntil = 0; Status(); }
            SignalUi();
            CaptureUi();
        }

        private void CheckHeldReply()
        {
            if (timing.Waiting)
            {
                if (timing.ReleaseIfReady(Now)) Play();
                else if (!timing.Waiting)
                {
                    VoiceUi();
                    Message(T("Auto-play expired. Press Read to try again.", "等待已过期，点朗读可重试。"));
                }
            }
        }

        private void SignalUi()
        {
            string label;
            bool active = timing.State == Mic.Active;
            switch (timing.State)
            {
                case Mic.Active:
                    label = T("Mic in use ", "正在用麦 ") + UI.Time(timing.Elapsed(Now));
                    break;
                case Mic.NotRunning: label = T("Skydive not seen", "未检测到 Skydive"); break;
                case Mic.NoStream: label = T("No mic signal", "未见用麦信号"); break;
                case Mic.Disabled: label = T("Mic check off", "用麦检测已关"); break;
                default: label = T("Mic unknown", "用麦状态未知"); break;
            }
            Label("MicLabel").Text = label;
            Label("BarMic").Text = label;
            Label("BarMic").Foreground = UI.Brush(active ? "Accent" : "Dim");
            var badge = Find<Border>("Badge");
            badge.Background = Brushes.Transparent;
            badge.ToolTip = T("Windows capture streams owned by Skydive.exe. No audio is read. Silence, mute and billing cannot be verified.",
                "按 Skydive.exe 进程查询 Windows 麦克风会话，不读音频。无法确认静音、是否在听或实际用量。");
            Label("MicLabel").Foreground = UI.Brush(active ? "Accent" : "Dim");
            Btn("Timer").Style = UI.Style(timing.Armed ? "Active" : "Nav");
            Find<System.Windows.Shapes.Ellipse>("Signal").Fill = UI.Brush(active ? "DangerText" : "Dim");
            Btn("Timer").Content = timing.Armed
                ? T("Cancel ", "取消 ") + UI.Time(timing.Remaining(Now) + 999)
                : T("Remind in ", "提醒 ") + UI.Time(prefs.Seconds * 1000L);
        }

        private void Remind(Alert reason)
        {
            EndAlert();
            var card = new Border { Background = UI.Brush("Chrome"), Padding = new Thickness(20,18,20,16),
                CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), BorderBrush = UI.Brush("Edge") };
            var panel = new StackPanel();
            var heading = new TextBlock { Foreground = UI.Brush("Accent"), FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            heading.Text = reason == Alert.Mic ? T("Skydive mic still active", "Skydive 仍在使用麦克风")
                                               : T("Finished with Skydive?", "Skydive 用完了吗？");
            panel.Children.Add(heading);
            panel.Children.Add(new TextBlock { Text = T("Select Stop or mute in Skydive if you're done. Dismissing this reminder leaves Skydive alone.",
                "如果已完成，请在 Skydive 中点停止或静音。关闭这条提醒不会停止 Skydive。"),
                Foreground = UI.Brush("Muted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,15) });
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            actions.Children.Add(UI.Button(T("Dismiss reminder", "关闭提醒"), "Primary", EndAlert));
            var later = UI.Button(T("Remind again", "稍后提醒"), "Plain", () =>
            {
                EndAlert();
                if (!timing.Armed) timing.ToggleTimer(Now, prefs.Seconds);
                SignalUi();
            });
            later.Foreground = UI.Brush("Harbor");
            later.Margin = new Thickness(8,0,0,0);
            actions.Children.Add(later);
            panel.Children.Add(actions);
            card.Child = panel;
            var work = SystemParameters.WorkArea;
            double width = Math.Min(390, work.Width-32);
            card.Measure(new Size(width, work.Height));
            alert = new Window { Width = width, Topmost = true, ShowActivated = false, ShowInTaskbar = false,
                WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Background = Brushes.Transparent,
                AllowsTransparency = true, SizeToContent = SizeToContent.Height, Content = card,
                Title = "CueReplay", Left = work.Right - width - 18,
                Top = Math.Max(work.Top, work.Bottom - card.DesiredSize.Height - 18) };
            alert.Show();
        }

        private void EndAlert()
        {
            if (alert != null) { alert.Close(); alert = null; }
        }
    }
}
