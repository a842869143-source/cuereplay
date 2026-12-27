using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private Window caption;
        private long expires;
        internal const long CaptionDuration = 30000;
        internal const int PassiveStyle = 0x08000000 | 0x20 | 0x80; // NOACTIVATE, TRANSPARENT, TOOLWINDOW

        private Window CreateCaption(string text)
        {
            var target = new Window
            {
                WindowStyle = WindowStyle.None, ShowActivated = false, ShowInTaskbar = false,
                AllowsTransparency = true, ResizeMode = ResizeMode.NoResize, Topmost = true,
                Background = Brushes.Transparent, Focusable = false, IsHitTestVisible = false,
                SizeToContent = SizeToContent.WidthAndHeight,
                MaxWidth = Math.Min(SystemParameters.WorkArea.Width - 32, 760),
                Title = "CueReplay"
            };
            var row = new DockPanel();
            var mark = new Image { Source = UI.Logo(), Width = 32, Height = 32, Margin = new Thickness(0,0,13,0) };
            row.Children.Add(mark);
            row.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, FontSize = 19,
                Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            target.Content = new Border { Padding = new Thickness(17,12,17,12), CornerRadius = new CornerRadius(13),
                Background = new SolidColorBrush(Color.FromArgb(248,21,24,29)), Child = row,
                BorderBrush = new SolidColorBrush(Color.FromRgb(83,88,96)), BorderThickness = new Thickness(1) };
            // AllowsTransparency provides WS_EX_LAYERED. Set styles only on this new window.
            var handle = new WindowInteropHelper(target).EnsureHandle();
            int styles = GetWindowLongW(handle, -20);
            SetWindowLongW(handle, -20, styles | PassiveStyle);
            if ((GetWindowLongW(handle, -20) & PassiveStyle) != PassiveStyle)
            {
                target.Close();
                throw new Win32Exception();
            }
            return target;
        }

        private void TogglePin()
        {
            if (caption != null) { Unpin(); return; }
            string text = Reader.Plain(answer.Text);
            if (text.Length == 0) return;
            try
            {
                caption = CreateCaption(text);
                var work = SystemParameters.WorkArea;
                ((FrameworkElement)caption.Content).Measure(new Size(caption.MaxWidth, work.Height));
                double width = ((FrameworkElement)caption.Content).DesiredSize.Width;
                caption.Left = work.Left + (work.Width - width) / 2;
                caption.Top = work.Top + 16;
                caption.Show();
                expires = Now + CaptionDuration;
                HideBar();
                PinUi();
                Message(T("Pinned for 30 s. Clicks pass through. Stop Skydive separately.",
                    "已置顶 30 秒。鼠标可以穿透提示，请自行停止 Skydive。"));
            }
            catch (Exception) { Unpin(); Message(T("Could not pin the reply.", "无法置顶。")); }
        }

        private void Unpin()
        {
            if (caption != null)
            {
                caption.Close();
                caption = null;
                PinUi();
            }
        }

        private void PinUi()
        {
            Btn("Pin").Content = Btn("BarPin").Content = caption == null ?
                T("Pin 30 s", "置顶 30 秒") : T("Unpin", "取消置顶");
            Btn("Pin").IsEnabled = Btn("BarPin").IsEnabled = !string.IsNullOrWhiteSpace(answer.Text);
        }

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern int GetWindowLongW(IntPtr handle, int index);
        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern int SetWindowLongW(IntPtr handle, int index, int value);
    }
}
