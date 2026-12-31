using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private CancellationTokenSource intake;
        private int[] initialPicks;
        private int initialSelection;
        private Border dropHint;

        private bool CanImportMaterial
        {
            get { return !done && !dialog && !focus && capture == null && intake == null; }
        }

        private void InitializeIntake()
        {
            Main.AllowDrop = true;
            Main.PreviewDragEnter += DragMaterial;
            Main.PreviewDragOver += DragMaterial;
            Main.PreviewDragLeave += delegate { HideDrop(); };
            Main.PreviewDrop += DropMaterial;
            Main.AddHandler(Keyboard.PreviewKeyDownEvent, new KeyEventHandler(IntakeKey), true);
            Main.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) { if (!e.Cancel) CancelIntake(); };
        }

        private void CancelIntake()
        {
            HideDrop();
            if (intake != null) { intake.Cancel(); intake = null; }
        }

        private void ResetIntake(Board fresh)
        {
            CancelIntake();
            initialPicks = (int[])fresh.Picks.Clone();
            initialSelection = fresh.Selected;
        }

        private bool OriginalSelection
        {
            get
            {
                return !masking && !finding && cover.Count == 0 && region.IsEmpty &&
                    options == null && !CanRestorePicks && board.Selected == initialSelection &&
                    initialPicks != null && board.Picks.SequenceEqual(initialPicks);
            }
        }

        private bool NeedsReplaceConfirmation
        {
            get
            {
                if (steps.Count > 0 || steps.Dirty(cover) || capture != null || intake != null || (!board.Empty && !sample)) return true;
                if (!OriginalSelection) return true;
                return answer.Text.Length > 0 && (!sample || answer.Text != Cue(prefs.Chinese));
            }
        }

        private bool CanAppendPictures(int count)
        {
            // Rebuilding a masked board from its originals could reveal covered content.
            return CanImportMaterial && board.Imported && !board.Empty && !sample && !board.Video &&
                count > 0 && count <= IntakeFiles.Limit - board.Frames.Length &&
                answer.Text.Length == 0 && OriginalSelection;
        }

        private enum Change { Cancel, Replace, Append }

        private bool ConfirmBoardChange(string heading, string action)
        {
            return ConfirmChange(heading, action, 0) == Change.Replace;
        }

        private Change ConfirmChange(string heading, string action, int incoming)
        {
            if (done || dialog) return Change.Cancel;
            if (!NeedsReplaceConfirmation) return Change.Replace;
            var original = board;
            bool append = CanAppendPictures(incoming);
            var panel = new DialogBody();
            var box = Dialog(append ? T("Add pictures to this replay?", "把图片加到当前复盘？") : heading, panel, 514);
            if (steps.Dirty(cover))
                panel.Children.Add(Body(T("Replacing the board also clears your unsaved step guide.",
                    "替换或清空复盘板也会移除尚未保存的步骤单。")));
            if (append)
            {
                string count = (board.Frames.Length + incoming).ToString();
                panel.Children.Add(Body(T("Add to end keeps the original order and gives you " + count + " pictures to review.",
                    "选择「追加到末尾」会保留已有图片的顺序，共 " + count + " 张。")));
            }
            panel.Children.Add(Body(capture != null
                ? T("This stops capture and discards the buffered frames and reply.", "将停止采样，丢弃缓存画面和当前回答。")
                : append ? T("Replace removes the current pictures. Your files stay unchanged.",
                    "选择「替换」会移除当前图片，原文件不会改动。")
                : T("This removes the current frames, masks and reply. Original files stay unchanged.",
                    "当前画面、遮挡和回答会被移除。原文件不会改动。")));
            Change choice = Change.Cancel;
            panel.Actions.Children.Add(Cancel(box));
            panel.Actions.Children.Add(UI.Button(action, append ? "Control" : "Primary", () =>
            {
                choice = Change.Replace;
                box.DialogResult = true;
            }));
            if (append)
            {
                var add = UI.Button(T("Add to end", "追加到末尾"), "Primary", () =>
                {
                    choice = Change.Append;
                    box.DialogResult = true;
                });
                add.Margin = new Thickness(9, 0, 0, 0);
                panel.Actions.Children.Add(add);
            }
            return Modal(box) && !done && board == original ? choice : Change.Cancel;
        }

        private void IntakeKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && intake != null)
            {
                e.Handled = true;
                CancelIntake();
                Message(T("Picture import cancelled.", "已取消导入图片。"));
                return;
            }
            if (e.Handled || e.Key != Key.V || Keyboard.Modifiers != ModifierKeys.Control || !CanImportMaterial ||
                answer.IsKeyboardFocusWithin || e.OriginalSource is TextBoxBase || Keyboard.FocusedElement is TextBoxBase) return;
            e.Handled = true;
            if (!e.IsRepeat) PasteMaterial();
        }

        private void PasteMaterial()
        {
            if (!CanImportMaterial) return;
            var original = board;
            IntakeFiles request;
            IntakeIssue issue;
            try { issue = IntakeFiles.FromData(Clipboard.GetDataObject(), out request); }
            catch (Exception)
            {
                Message(T("Cannot read the clipboard. Copy the picture again, or drop a file.",
                    "读取剪贴板失败，请重新复制图片，或拖入本机文件。"));
                return;
            }
            if (original != board || !CanImportMaterial) return;
            if (issue == IntakeIssue.None) StartIntake(request);
            else IntakeError(issue);
        }

        private bool CanDrop(DragEventArgs e)
        {
            // Do not advertise Move to a drag source, even if the whole window allows drops.
            e.Handled = true;
            e.Effects = DragDropEffects.None;
            try
            {
                if (!IntakeFiles.Supported(e.Data))
                {
                    e.Handled = !answer.IsMouseOver;
                    return false;
                }
                return CanImportMaterial && (e.AllowedEffects & DragDropEffects.Copy) != 0;
            }
            catch (Exception) { return false; }
        }

        private void DragMaterial(object sender, DragEventArgs e)
        {
            if (!CanDrop(e)) { HideDrop(); return; }
            e.Effects = DragDropEffects.Copy;
            ShowDrop();
        }

        private void ShowDrop()
        {
            if (dropHint != null) return;
            HidePreview();
            var intro = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var title = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            title.Children.Add(new System.Windows.Shapes.Path { Data = Glyph.Path("export"), Width = 19, Height = 20,
                Stretch = Stretch.Uniform, StrokeThickness = 1.8, Stroke = UI.Brush("Accent"),
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round, Margin = new Thickness(0,1,10,0), VerticalAlignment = VerticalAlignment.Center });
            title.Children.Add(new TextBlock { Text = T("Drop to review", "松开鼠标，开始复盘"),
                FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = UI.Brush("Harbor") });
            intro.Children.Add(title);
            intro.Children.Add(new TextBlock { Text = T("One MP4, up to 12 PNG or JPEG images, or a CueReplay guide", "一段 MP4、最多 12 张 PNG 或 JPEG，或一份听招步骤单"),
                Margin = new Thickness(0, 5, 0, 0), Foreground = UI.Brush("Muted"), TextAlignment = TextAlignment.Center });
            var backdrop = UI.Brush("Chrome").Clone();
            backdrop.Opacity = .935;
            dropHint = new Border { Background = backdrop,
                BorderThickness = new Thickness(2), BorderBrush = UI.Brush("AccentBorder"), CornerRadius = new CornerRadius(11),
                IsHitTestVisible = false, Child = intro };
            Find<Grid>("ImageArea").Children.Add(dropHint);
        }

        private void HideDrop()
        {
            if (dropHint == null) return;
            Find<Grid>("ImageArea").Children.Remove(dropHint);
            dropHint = null;
        }

        private void DropMaterial(object sender, DragEventArgs e)
        {
            HideDrop();
            if (!CanDrop(e)) return;
            var original = board;
            IntakeFiles request;
            IntakeIssue issue;
            try { issue = IntakeFiles.FromData(e.Data, out request); }
            catch (Exception) { IntakeError(IntakeIssue.Unsupported); return; }
            if (issue != IntakeIssue.None) { IntakeError(issue); return; }
            e.Effects = DragDropEffects.Copy;
            // Return the copy effect to Explorer before showing any modal confirmation.
            Main.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (original == board && CanImportMaterial) StartIntake(request);
            }));
        }

        private void IntakeError(IntakeIssue issue)
        {
            string feedback;
            switch (issue)
            {
                case IntakeIssue.TooMany: feedback = T("Choose up to 12 pictures at a time.", "一次最多可选 12 张图片。"); break;
                case IntakeIssue.VideoAlone: feedback = T("Open one MP4 on its own.", "请单独导入一段 MP4。"); break;
                case IntakeIssue.GuideAlone: feedback = T("Open one step guide at a time.", "请单独导入一份听招步骤单。"); break;
                case IntakeIssue.GuideFormat: feedback = T("Use an original CueReplay step guide (.html) up to 56 MiB.",
                    "请选择听招直接导出的步骤单网页（.html），最大 56 MiB。"); break;
                case IntakeIssue.LocalOnly: feedback = T("File unavailable. Copy it to a local folder first.", "无法访问文件，请先将它复制到本机普通文件夹。"); break;
                case IntakeIssue.Size: feedback = T("Check the PNG or JPEG. Limits are 32 MiB, 32 MP and 12,000 px per side.",
                    "请检查 PNG 或 JPEG。最大 32 MiB、3200 万像素，单边不超过 12000 像素。"); break;
                case IntakeIssue.Clipboard: feedback = T("Copy a screenshot or local files. Paste text in the reply box.",
                    "请先复制截图或本机文件。粘贴文字请点回答框。"); break;
                default: feedback = T("Open one local MP4, up to 12 PNG or JPEG images, or one CueReplay guide.", "请打开一段本机 MP4、最多 12 张 PNG 或 JPEG，或一份听招步骤单。"); break;
            }
            Message(feedback, 10000);
        }

        private async void StartIntake(IntakeFiles request)
        {
            if (!CanImportMaterial) return;
            if (request.Video)
            {
                try { IntakeFiles.RequireLocal(request.Paths[0]); }
                catch (Exception) { IntakeError(IntakeIssue.LocalOnly); return; }
                OpenClip(request.Paths[0]);
                return;
            }
            await ReadPictures(request);
        }

        private async Task ReadPictures(IntakeFiles request)
        {
            var original = board;
            Frame[] frames;
            GuideInput guide=null;
            using (var job = new CancellationTokenSource())
            {
                intake = job;
                Message(request.Guide ? T("Opening step guide. Esc cancels.","正在读取步骤单，按 Esc 取消。") :
                    T("Opening pictures locally. Esc cancels.", "正在本机读取图片，按 Esc 取消。"));
                try
                {
                    // Always return control to the input handler, even if a small picture decodes immediately.
                    await Task.Yield();
                    if (request.Guide)
                    {
                        guide=await Task.Run(() => GuideInput.Read(request.Paths[0],job.Token),job.Token);
                        frames=guide.Frames;
                    }
                    else frames = await Task.Run(() => request.ReadPictures(job.Token), job.Token);
                    if (job.IsCancellationRequested) return;
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex)
                {
                    if (!job.IsCancellationRequested)
                        IntakeError(ex is IOException && !(ex is InvalidDataException) ? IntakeIssue.LocalOnly :
                            request.Guide ? IntakeIssue.GuideFormat : IntakeIssue.Size);
                    return;
                }
                finally { if (intake == job) intake = null; }
            }
            if (done || board != original) return;
            if (!CanImportMaterial)
            {
                Message(T("Board unchanged. Close the current view and try again.", "复盘板未变。请退出当前视图再试。"));
                return;
            }
            popupUntil = 0;
            Status();
            var choice = ConfirmChange(T("Replace this replay?", "替换当前复盘？"), T("Replace", "替换"), guide==null ? frames.Length : 0);
            if (guide!=null)
            {
                if (ApplyGuide(original,guide,choice)) ShowSteps(0);
                return;
            }
            if (!ApplyPictures(original, frames, choice)) return;
            Message(board.Frames.Length == 1
                ? T("Paste or drop another picture to compare.", "再粘贴或拖入一张图片，就能对比两张图。")
                : request.Count > 1 ? T("Pictures added in numeric filename order.", "本次图片已按文件名中的数字顺序导入。")
                : T("Picture added. Select Compare to check the difference.", "已追加图片。点「对比」查看变化。"));
        }

        private bool ApplyGuide(Board original,GuideInput guide,Change choice)
        {
            if (choice!=Change.Replace || !ApplyPictures(original,guide.Frames,choice)) return false;
            steps=guide.Steps;
            steps.Saved(cover);
            RefreshMarks();
            return true;
        }

        private bool ApplyPictures(Board original, Frame[] frames, Change choice)
        {
            if (choice == Change.Cancel || !CanImportMaterial || board != original) return false;
            if (choice == Change.Append)
            {
                if (!CanAppendPictures(frames.Length)) return false;
                int count = board.Frames.Length;
                var used=new System.Collections.Generic.HashSet<string>(Enumerable.Range(0,count).Select(board.Stamp));
                int label=count;
                frames = board.Frames.Concat(frames.Select((frame,i) => {
                    var addition=frame.WithOrdinal(count+i);
                    do { label++; } while (!used.Add("#"+label));
                    return label==count+i+1 ? addition : addition.WithStamp("#"+label);
                })).ToArray();
            }
            Replace(new Board(frames, frames.Length - 1, true), false, choice == Change.Append);
            return true;
        }
    }
}
