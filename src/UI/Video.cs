using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private Board Decode(string path, long? endAt, bool overview)
        {
            Board result = null;
            bool error = false;
            var panel = new DialogBody();
            var progress = Dialog(T("Reading local video", "正在读取本机视频"), panel, 492);
            var cancel = new CancellationTokenSource();
            var token = cancel.Token;
            panel.Children.Add(Body(T("Extracting stills with Windows. Nothing is uploaded.",
                "正在使用 Windows 提取静帧，不会上传。")));
            panel.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 4, Margin = new Thickness(0,12,0,0),
                Foreground = UI.Brush("AccentBorder"), Background = UI.Brush("Raised"), BorderThickness = new Thickness(0) });
            panel.Actions.Children.Add(Cancel(progress));
            progress.Closed += delegate { cancel.Cancel(); };
            progress.ContentRendered += async delegate
            {
                try
                {
                    var decoded = await Task.Run(() => Clip.Open(path, endAt, overview, token), token);
                    if (progress.IsVisible) result = decoded;
                }
                catch (OperationCanceledException) { }
                catch (Exception) { error = true; }
                finally
                {
                    if (progress.IsVisible) progress.Close();
                    cancel.Dispose();
                }
            };
            Modal(progress);
            if (error)
                Message(T("Try H.264 MP4 up to 5 minutes and 1 GiB, or open screenshots. Requires Windows media components.",
                    "请用 5 分钟、1 GiB 以内的 H.264 MP4，或改用截图。需 Windows 媒体组件。"),14000);
            return result;
        }

        private void OpenClip(string path)
        {
            var original = board;
            Board overview = Decode(path, null, true);
            if (overview == null || board != original || !CanImportMaterial) return;
            if (overview.End > Ring.Duration)
            {
                var panel = new DialogBody();
                var picker = Dialog(T("Which part should we review?", "想复盘哪一段？"), panel, 820);
                panel.Children.Add(Body(T("Choose a moment to center a 12-second sample. Or spread 48 frames over the entire clip.",
                    "点击概览图或拖动滑块，截取该时刻前后共 12 秒。也可以在整段视频里均匀取 48 帧。")));
                var grid = new UniformGrid { Columns = 5, Rows = 2, Margin = new Thickness(0,12,0,7) };
                panel.Children.Add(grid);
                var time = new TextBlock { FontSize = 17, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
                var slider = new Slider { Minimum = 6000, Maximum = overview.End-6000, Value = overview.End-6000,
                    Margin = new Thickness(0,12,0,6), SmallChange = 250, LargeChange = 2000 };
                AutomationProperties.SetName(slider, T("Center of the 12-second sample", "12 秒片段的中心时刻"));
                foreach (Frame frame in overview.Frames)
                {
                    Frame still = frame;
                    var button = UI.Button("", "Soft", () => slider.Value = still.Ms);
                    button.Padding = new Thickness(3);
                    button.Margin = new Thickness(2);
                    var label = new StackPanel();
                    label.Children.Add(new Image { Source = frame.View(230), Width = 130, Height = 73, Stretch = Stretch.Uniform });
                    label.Children.Add(new TextBlock { Text = UI.Time(frame.Ms), HorizontalAlignment = HorizontalAlignment.Center });
                    button.Content = label;
                    AutomationProperties.SetName(button, UI.Time(still.Ms));
                    grid.Children.Add(button);
                }
                Action refresh = () =>
                {
                    time.Text = UI.Time((long)slider.Value-6000) + "   –   " + UI.Time((long)slider.Value+6000);
                    foreach (Button b in grid.Children)
                    {
                        int index = grid.Children.IndexOf(b);
                        bool within = Math.Abs(overview.Frames[index].Ms-slider.Value)<=6000;
                        b.Opacity = within ? 1 : .7;
                        b.Style = UI.Style(within ? "Active" : "Soft");
                        b.BorderBrush = UI.Brush(within ? "AccentBorder" : "Rule");
                    }
                };
                slider.ValueChanged += delegate { refresh(); };
                refresh();
                panel.Children.Add(slider);
                panel.Children.Add(time);
                var actions = panel.Actions;
                bool all = false;
                actions.Children.Add(Cancel(picker));
                var full = UI.Button(T("Entire clip", "整段视频"), "Control",
                    () => { all = true; picker.DialogResult = true; });
                full.Margin = new Thickness(0,0,9,0);
                actions.Children.Add(full);
                actions.Children.Add(UI.Button(T("Use these 12 seconds", "选取这 12 秒"), "Primary",
                    () => picker.DialogResult = true));
                if (!Modal(picker) || board != original || !CanImportMaterial) return;
                overview = Decode(path, all ? (long?)null : (long)slider.Value+6000, false);
                if (overview == null || board != original || !CanImportMaterial) return;
            }
            if (!ConfirmBoardChange(T("Replace this replay with the video?", "用这段视频替换当前复盘？"),
                                    T("Replace", "替换"))) return;
            Replace(overview, false);
            Message(T("MP4 sampled locally. Times are requested positions in the clip.",
                "已在本机采样。时间标记对应视频中的请求位置。"));
        }
    }
}
