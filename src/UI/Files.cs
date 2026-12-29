using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void PickWindow()
        {
            if (dialog || capture != null) return;
            var panel = new DialogBody();
            var pick = Dialog(T("Choose a window", "选择窗口"), panel, 625);
            panel.Children.Add(Body(T(
                "Choose a window you are allowed to capture. Its last 12 seconds stay in RAM at up to 4 stills per second. No audio. Keep the source visible and use windowed or borderless mode.",
                "只选择允许采样的窗口。最近 12 秒只保留在内存里，每秒最多 4 张，不录音。请保持来源窗口可见，游戏可使用窗口或无边框模式。")));
            panel.Children.Add(Body(T(
                "This replaces the current board and reply. Capture ends on freeze or after 10 minutes. A freeze does not pause the source.",
                "开始后会替换当前复盘板和回答。按定格键或满 10 分钟后停止采样。定格不会暂停游戏。")));
            var list = new ListBox { Height = 188, Margin = new Thickness(0,10,0,10), Padding = new Thickness(4),
                FontSize = 14, BorderBrush = UI.Brush("Edge") };
            AutomationProperties.SetName(list, T("Visible windows", "可见窗口"));
            list.ItemsSource = WindowChoice.Visible();
            panel.Children.Add(list);
            panel.Children.Add(Body(CanFreeze() ?
                T("Freeze from another app with ", "可以在其他应用中按此键定格  ") + prefs.Chord(1) :
                T("No freeze shortcut. Switch back here to freeze.", "定格快捷键不可用，请切回本窗口点定格。")));
            var row = panel.Actions;
            var start = UI.Button(T("Start buffering", "开始采样"), "Primary", () => pick.DialogResult = true);
            start.IsEnabled = false;
            list.SelectionChanged += delegate { start.IsEnabled = list.SelectedItem != null; };
            row.Children.Add(UI.Button(T("Refresh", "刷新"), "Plain", () => list.ItemsSource = WindowChoice.Visible()));
            row.Children.Add(Cancel(pick));
            row.Children.Add(start);
            if (!Modal(pick)) return;
            var choice = list.SelectedItem as WindowChoice;
            if (choice == null || done) return;
            Clear();
            HideBar();
            capture = new WindowCapture(choice.Hwnd, choice.Pid);
            capture.Start();
            ReplayLabels();
            CaptureUi();
            HelpText();
            if (CanFreeze()) Main.WindowState = WindowState.Minimized;
        }

        private bool CanFreeze() { return shortcuts != null && shortcuts.Has(1); }

        private void CaptureUi()
        {
            if (capture == null) return;
            int count = capture.Count;
            if (capture.Done)
            {
                Freeze(false);
                return;
            }
            Label("SceneInfo").Text = UI.Time(capture.Age) + "   ·   " + count + T(" stills", " 帧");
            Btn("Record").Content = CanFreeze() ? T("Freeze  ", "定格  ") + prefs.Chord(1) : T("Freeze", "定格");
            Main.Title = T("CueReplay · Buffering ", "听招 CueReplay · 采样中 ") + UI.Time(capture.Age);
            if (count == 0 && capture.Age > 2500)
                Label("EmptyTitle").Text = T("No recent frames. Is the window visible?", "没有新画面，来源窗口是否可见？");
            else Label("EmptyTitle").Text = CanFreeze()
                ? T("To freeze, press ", "定格请按 ") + prefs.Chord(1)
                : T("Click Freeze to review", "点击定格开始回看");
        }

        private void Freeze(bool show)
        {
            if (capture == null) return;
            var frozen = capture.Freeze();
            string error = capture.Error;
            StopCapture();
            Replace(frozen, false);
            if (frozen.Empty || error != null)
            {
                captureError = T("No recent capture or unsupported window. Try a visible window or import images.",
                    "无有效采样或来源不受支持。请保持窗口可见，或改用导入截图。");
                if (error != null) captureError += "  " + error;
                HelpText();
                if (frozen.Empty) Label("EmptyText").Text = captureError;
            }
            else if (!show) Message(T("Recording ended. Review the last frames.", "采样已结束，可查看最后的画面。"), 10000);
            if (show) ShowMain();
        }

        private void StopCapture()
        {
            if (capture != null) { capture.Dispose(); capture = null; }
            Main.Title = T("CueReplay  ·  Voice & replay for Skydive", "听招 CueReplay  ·  Skydive 朗读与复盘");
        }

        private void Import()
        {
            if (dialog || capture != null) return;
            var picker = new OpenFileDialog { Title = T("Open one MP4 or 1–12 images in filename order", "选择一段 MP4 或 1–12 张按文件名排序的截图"),
                Filter = "MP4, PNG, JPEG|*.mp4;*.png;*.jpg;*.jpeg|MP4|*.mp4|PNG, JPEG|*.png;*.jpg;*.jpeg", Multiselect = true,
                CheckFileExists = true, AddExtension = false, RestoreDirectory = true };
            dialog = true;
            try
            {
                if (picker.ShowDialog(Main) != true) return;
                if (picker.FileNames.Any(p => string.Equals(Path.GetExtension(p), ".mp4", StringComparison.OrdinalIgnoreCase)))
                {
                    if (picker.FileNames.Length != 1) Message(T("Choose one video on its own.", "请只选择一段视频。"));
                    else
                    {
                        dialog = false;
                        OpenClip(picker.FileName);
                    }
                    return;
                }
                if (picker.FileNames.Length > 12)
                {
                    Message(T("Choose at most 12 screenshots.", "最多可导入 12 张截图。"));
                    return;
                }
                MouseBusy(() =>
                {
                    var frames = picker.FileNames.OrderBy(p => Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)
                        .Select((p, i) => Frame.Import(p, i)).ToArray();
                    Replace(new Board(frames, frames.Length - 1, true), false);
                });
                Message(T("Loaded in filename order. The source files have not changed.",
                    "截图按文件名排序，未更改原始文件。"));
            }
            catch (Exception) { Message(T("Could not read the images. Use a PNG or JPEG up to 32 MiB and 32 MP.",
                "无法读取图片，请使用不超过 32 MiB、3200 万像素的 PNG 或 JPEG。"), 10000); }
            finally { dialog = false; }
        }

        private static void MouseBusy(Action work)
        {
            try { System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait; work(); }
            finally { System.Windows.Input.Mouse.OverrideCursor = null; }
        }

        // Render the chosen masked frames and reply with no original file metadata.
        private static FormattedText CardText(string value, Typeface type, double size, Brush brush)
        {
            return new FormattedText(value, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, type, size, brush, 1);
        }

        private BitmapSource Card(bool includeReply = false)
        {
            const int width = 1800;
            int count = board.Picks.Length;
            int cell = (width - 48) / count;
            int imageHeight = 322;
            foreach (int pick in board.Picks)
            {
                var frame = board.Frames[pick];
                int fit = (int)Math.Round((cell - 12.0) * frame.Height / frame.Width);
                imageHeight = Math.Max(imageHeight, Math.Min(1024, fit));
            }
            int height = imageHeight + 290;
            var pane = new DrawingVisual();
            var type = new Typeface((FontFamily)Application.Current.FindResource("Face"), FontStyles.Normal,
                FontWeights.SemiBold, FontStretches.Normal);
            var clockFace = new Typeface((FontFamily)Application.Current.FindResource("Numbers"), FontStyles.Normal,
                FontWeights.Normal, FontStretches.Normal);
            var ink = UI.Brush("Light");
            var amber = UI.Brush("Amber");
            bool reply = includeReply && !string.IsNullOrWhiteSpace(answer.Text);
            using (var dc = pane.RenderOpen())
            {
                dc.DrawRectangle(UI.Brush("Slate"), null, new Rect(0, 0, width, height));
                for (int i = 0; i < count; i++)
                {
                    var frame = board.Frames[board.Picks[i]];
                    var image = cover.Render(frame, 1280);
                    int left = 30 + cell * i;
                    dc.DrawRoundedRectangle(amber, null, new Rect(left, 25, 40, 38), 8, 8);
                    var chip = CardText(((char)('A'+i)).ToString(), type, 24, UI.Brush("OnAmber"));
                    dc.DrawText(chip, new Point(left + 20 - chip.Width/2, 43 - chip.Height/2));
                    dc.DrawText(CardText(board.Stamp(board.Picks[i]), clockFace, 26, ink), new Point(left+57, 28));
                    var rect = Redaction.ContentRect(cell - 12, imageHeight, image.PixelWidth, image.PixelHeight);
                    rect.Offset(left, 88);
                    dc.DrawRectangle(UI.Brush("Stage"), null, new Rect(left, 88, cell-12, imageHeight));
                    dc.DrawImage(image, rect);
                }
                string lineText = reply ? Reader.Plain(answer.Text) : Prompts.Topic(goal, prefs.Chinese);
                var message = CardText(lineText, type, 34, Brushes.White);
                message.MaxTextWidth = width - 60;
                message.Trimming = TextTrimming.CharacterEllipsis;
                foreach (int size in new[] { 29, 25, 21, 18 })
                    if (message.Height > 106) message.SetFontSize(size);
                message.MaxTextHeight = 106;
                dc.DrawText(message, new Point(30, height-178));
                dc.DrawImage(UI.Logo(), new Rect(30, height-57, 32, 32));
                string brand = "CueReplay" + (sample ? T("   ·   Practice flight", "   ·   飞行示例") : "");
                dc.DrawText(CardText(brand, type, 22, ink), new Point(74, height-57));
                var kind = CardText(reply ? T("Reply", "回答") : T("Question", "提问"), type, 22, amber);
                dc.DrawText(kind, new Point(width-30-kind.Width, height-57));
            }
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(pane);
            bitmap.Freeze();
            return bitmap;
        }

        private void SaveCard()
        {
            if (dialog || board.Empty) return;
            bool hasReply = Reader.Plain(answer.Text).Length > 0;
            var preview = Card(false);
            var panel = new DialogBody();
            var check = Dialog(T("Check the card before saving", "保存前请检查图片"), panel, 795);
            var cardImage = new Image { Source = preview, MaxHeight = 430, Margin = new Thickness(0,6,0,8), Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(cardImage, BitmapScalingMode.HighQuality);
            panel.Children.Add(cardImage);
            if (hasReply)
            {
                var include = Toggle(T("Show my reply instead of the question", "在图中附上回答，替换原问题"), false);
                include.Click += delegate
                {
                    preview = Card(include.IsChecked == true);
                    cardImage.Source = preview;
                };
                panel.Children.Add(include);
            }
            panel.Children.Add(Body(T("The PNG contains only this preview. Check the text and every frame for private details.",
                "PNG 只包含当前预览内容。请检查文字和每一帧有没有隐私信息。")));
            var row = panel.Actions;
            row.Children.Add(Cancel(check));
            row.Children.Add(UI.Button(T("Save PNG…", "保存 PNG…"), "Primary", () => check.DialogResult = true));
            if (!Modal(check)) return;
            var original = board;
            dialog = true;
            try
            {
                if (PngFile.Save(Main, preview, () => !done && board == original))
                    Message(T("Saved the review card.", "已保存复盘图片。"));
            }
            catch (Exception) { Message(T("Could not save the PNG. Choose a writable folder.", "PNG 保存失败，请换一个可写目录。")); }
            finally { dialog = false; }
        }
    }

    internal static class PngFile
    {
        internal static bool Save(Window owner, BitmapSource preview, Func<bool> current)
        {
            var picker = new SaveFileDialog { Filter = "PNG|*.png", FileName = "CueReplay-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png", OverwritePrompt = true, RestoreDirectory = true };
            if (picker.ShowDialog(owner) != true || !current()) return false;
            if (!string.Equals(Path.GetExtension(picker.FileName), ".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            using (var buffer = new MemoryStream())
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(preview));
                encoder.Save(buffer);
                File.WriteAllBytes(picker.FileName, buffer.ToArray());
            }
            return true;
        }
    }
}
