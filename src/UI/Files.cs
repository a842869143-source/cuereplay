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
            if (steps.Dirty(cover))
                panel.Children.Add(Body(T("Starting capture clears your unsaved step guide.",
                    "开始采样会清空尚未保存的步骤单。")));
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
            if (!CanImportMaterial) return;
            var original = board;
            var picker = new OpenFileDialog { Title = T("Open an MP4, 1–12 pictures or a CueReplay guide", "选择一段 MP4、1–12 张图片或一份听招步骤单"),
                Filter = T("Supported files","支持的文件")+"|*.mp4;*.png;*.jpg;*.jpeg;*.html|MP4|*.mp4|PNG, JPEG|*.png;*.jpg;*.jpeg|"+
                    T("CueReplay step guide","听招步骤单")+"|*.html", Multiselect = true,
                CheckFileExists = true, AddExtension = false, RestoreDirectory = true };
            string[] paths;
            dialog = true;
            try
            {
                if (picker.ShowDialog(Main) != true) return;
                paths = picker.FileNames;
            }
            catch (Exception)
            {
                Message(T("Could not open the file picker. Try dragging a local file.",
                    "无法打开文件选择器，请试着拖入本机文件。"));
                return;
            }
            finally { dialog = false; }
            if (board != original || !CanImportMaterial) return;
            IntakeFiles request;
            IntakeIssue issue = IntakeFiles.Plan(paths, out request);
            if (issue == IntakeIssue.None) StartIntake(request);
            else IntakeError(issue);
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


    }

    internal static class PngFile
    {
        internal static bool Save(Window owner, BitmapSource preview, Func<bool> current)
        {
            var picker = new SaveFileDialog { Filter = "PNG|*.png", FileName = "CueReplay-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".png", OverwritePrompt = false, RestoreDirectory = true };
            if (picker.ShowDialog(owner) != true || !current()) return false;
            if (!string.Equals(Path.GetExtension(picker.FileName), ".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            byte[] bytes = MarkupWindow.Encode(preview);
            if (!current()) return false;
            WriteNew(picker.FileName, bytes);
            return true;
        }

        internal sealed class NameTaken : IOException { }

        internal static void WriteNew(string path, byte[] bytes,
            System.Threading.CancellationToken cancellation = default(System.Threading.CancellationToken))
        {
            WriteNew(path,stream=>stream.Write(bytes,0,bytes.Length),cancellation);
        }

        internal static void WriteNew(string path, Action<Stream> write, System.Threading.CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            // Sources intentionally have no recorded paths. Never overwrite an
            // existing file, including one chosen earlier as a source image.
            if (File.Exists(path)) throw new NameTaken();
            var temp = Path.Combine(Path.GetDirectoryName(path),".cuereplay-"+Guid.NewGuid().ToString("N")+".tmp");
            bool ours = false;
            try
            {
                using (var file = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    ours = true;
                    cancellation.ThrowIfCancellationRequested();
                    write(file);
                    file.Flush(true);
                }
                cancellation.ThrowIfCancellationRequested();
                File.Move(temp,path);
                ours = false;
            }
            catch (IOException)
            {
                if (File.Exists(path)) throw new NameTaken();
                throw;
            }
            finally
            {
                if (ours)
                {
                    try { File.Delete(temp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
