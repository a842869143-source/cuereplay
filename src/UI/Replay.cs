using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private WindowCapture capture;
        private Board board;
        private bool sample, masking, focus, wasMax, latinQuestion;
        private bool finding;
        private Rect region = Rect.Empty;
        private int[] savedPicks;
        private int savedSelection;
        private int[][] options;
        private int optionIndex;
        private int expanded = -1;
        private readonly Redaction cover = new Redaction();
        private Shot[] shots = new Shot[0];
        private string captureError = "";

        private void SetupReplay()
        {
            On("LoadDemo", Demo); On("Import", Import); On("Blank", Clear);
            On("Record", () => { if (capture == null) PickWindow(); else Freeze(true); });
            On("Back", () => Step(-1)); On("Next", () => Step(1));
            On("Return", ReturnToEdit);
            On("Focus", () => Present(-1));
            On("Edit", () => { finding = false; masking = !masking; RefreshMarks(); });
            On("FindArea", ToggleArea);
            On("Alternative", NextArea);
            On("Undo", () => { cover.Undo(); PaintFrames(); });
            On("Card", SaveCard);
            var rail = Find<Border>("Rail");
            rail.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                rail.Focus();
                rail.CaptureMouse();
                Seek(e.GetPosition(rail).X);
            };
            rail.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (rail.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed) Seek(e.GetPosition(rail).X);
            };
            rail.MouseLeftButtonUp += delegate { rail.ReleaseMouseCapture(); };
            rail.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.Key == Key.Left || e.Key == Key.Right)
                {
                    Step(e.Key == Key.Left ? -1 : 1);
                    e.Handled = true;
                }
                if (e.Key >= Key.A && e.Key <= Key.C)
                {
                    Select(e.Key - Key.A);
                    e.Handled = true;
                }
            };
            rail.GotKeyboardFocus += delegate { rail.BorderBrush = UI.Brush("Amber"); rail.BorderThickness = new Thickness(2); };
            rail.LostKeyboardFocus += delegate { rail.BorderThickness = new Thickness(0); };
            rail.SizeChanged += delegate { Markers(); };
        }

        private void SizeStudio()
        {
            double h = Find<Grid>("Root").ActualHeight;
            FitContents(h);
        }

        private void FitContents(double h)
        {
            bool tight = h > 0 && h < 610;
            bool mini = h > 0 && h < 535;
            Find<Grid>("Root").RowDefinitions[0].Height = new GridLength(tight ? 50 : 58);
            Label("SceneTitle").FontSize = tight ? 21 : 24;
            Find<DockPanel>("Headline").Margin = new Thickness(0, tight ? 9 : 18, 0, tight ? 8 : 14);
            Find<UniformGrid>("Strip").Height = tight ? 28 : 44;
            Find<DockPanel>("Tools").Margin = new Thickness(0, tight ? 2 : 6, 0, tight ? 5 : 13);
            Find<DockPanel>("ModePanel").Margin = new Thickness(0, tight ? 6 : 15, 0, tight ? 7 : 12);
            Find<DockPanel>("Foot").Margin = new Thickness(0, 0, 0, tight ? 5 : 11);
            Find<Grid>("Film").Margin = new Thickness(0, tight ? 6 : 13, 0, 1);
            answer.Height = tight ? 48 : 62;
            if (mini)
            {
                Find<DockPanel>("Headline").Margin = new Thickness(0,7,0,6);
                Find<UniformGrid>("Strip").Height = 23;
                Find<DockPanel>("Tools").Margin = new Thickness(0,2,0,3);
                Find<DockPanel>("ModePanel").Margin = new Thickness(0,5,0,6);
            }
        }

        private static string Cue(bool zh)
        {
            return zh ? "B 图右侧已经封住了。门环变黄时，跟着白箭头往左靠。"
                      : "In B the right side is closing. Drift left when the gate turns amber.";
        }

        private void Demo()
        {
            if (capture != null) return;
            Replace(Practice.Create(), true);
            answer.Text = Cue(prefs.Chinese);
        }

        private void Clear()
        {
            StopCapture();
            Replace(new Board(new Frame[0], 0, false), false);
        }

        private void NextArea()
        {
            if (options == null || options.Length == 0) return;
            optionIndex = (optionIndex+1) % options.Length;
            options[optionIndex].CopyTo(board.Picks,0);
            board.Selected = 1;
            for (int i = 0; i < shots.Length; i++) PaintFrame(i);
            RefreshMarks();
            Message(T("Another visual change in the same area. Check frame B.", "已切换到同一区域的另一处变化，请查看 B 图。"));
        }

        private void ToggleArea()
        {
            masking = false;
            if (savedPicks == null)
            {
                finding = !finding;
                RefreshMarks();
                return;
            }
            region = Rect.Empty;
            options = null;
            savedPicks.CopyTo(board.Picks, 0);
            savedPicks = null;
            board.Selected = savedSelection;
            for (int i = 0; i < shots.Length; i++) PaintFrame(i);
            RefreshMarks();
            Message(T("Restored your previous frames.", "已恢复框选前的画面。"));
        }

        private void UseBox(Rect rect)
        {
            if (finding)
            {
                finding = false;
                try
                {
                    MouseBusy(() => options = Board.Alternatives(board.Frames.Select(f => cover.Signature(f, rect)).ToArray()));
                    optionIndex = 0;
                    savedPicks = (int[])board.Picks.Clone();
                    savedSelection = board.Selected;
                    region = rect;
                    options[0].CopyTo(board.Picks,0);
                    board.Selected = 1;
                    for (int i = 0; i < shots.Length; i++) PaintFrame(i);
                    Message(T("Picked frames by changes in the outlined area. Check them on the strip.",
                        "已按黄框中的变化重新选帧，仍可拖动时间条微调。"));
                }
                catch (Exception) { Message(T("Could not compare this area.", "无法比较这个区域。")); }
                RefreshMarks();
            }
            else if (masking)
            {
                if (cover.Add(rect)) PaintFrames();
                else Message(T("Mask limit reached. Undo one to continue.", "遮挡数量已达上限，请撤销后再添加。"));
            }
        }

        private void Replace(Board fresh, bool demo)
        {
            if (focus) ReturnToEdit();
            ClearAnswer();
            cover.Reset();
            savedPicks = null;
            options = null;
            finding = false;
            region = Rect.Empty;
            masking = false;
            expanded = -1;
            captureError = "";
            popupUntil = 0;
            board = fresh;
            sample = demo;
            var area = Find<UniformGrid>("Shots");
            area.Children.Clear();
            shots = new Shot[board.Picks.Length];
            for (int i = 0; i < shots.Length; i++)
            {
                var shot = new Shot(i);
                shot.Select += Select;
                shot.Enlarge += index => { Present(expanded == index ? -1 : index); };
                shot.BoxDrawn += UseBox;
                shots[i] = shot;
                area.Children.Add(shot);
            }
            PaintFrames();
            ReplayLabels();
            ModeLabels();
            HelpText();
        }

        private void PaintFrames()
        {
            var strip = Find<UniformGrid>("Strip");
            strip.Children.Clear();
            int count = Math.Min(board.Frames.Length, 22);
            for (int i = 0; i < count; i++)
            {
                int n = Math.Min(board.Frames.Length - 1, (int)((i + .5) * board.Frames.Length / count));
                var tile = new Image { Source = cover.Render(board.Frames[n], 112), Stretch = Stretch.UniformToFill };
                strip.Children.Add(new Border { Child = tile, ClipToBounds = true, Opacity = .73,
                    Margin = new Thickness(.75, 0, .75, 0) });
            }
            for (int i = 0; i < board.Picks.Length; i++) PaintFrame(i);
            RefreshMarks();
        }

        private void PaintFrame(int i)
        {
            int index = board.Picks[i];
            shots[i].Load(cover.Render(board.Frames[index], 1280), board.Stamp(index));
        }

        private void Select(int index)
        {
            if (index < 0 || index >= board.Picks.Length || focus) return;
            board.Selected = index;
            RefreshMarks();
        }

        private void Step(int delta)
        {
            if (!board.Empty) MoveTo(board.Picks[board.Selected] + delta);
        }

        private void Seek(double x)
        {
            if (board.Empty) return;
            double width = Math.Max(1, Find<Border>("Rail").ActualWidth);
            MoveTo((int)Math.Floor(board.Frames.Length * x / width));
        }

        private void MoveTo(int index)
        {
            if (board.Empty) return;
            int was = board.Picks[board.Selected];
            board.Move(index);
            if (was != board.Picks[board.Selected]) PaintFrame(board.Selected);
            RefreshMarks();
        }

        private void RefreshMarks()
        {
            if (board == null) return;
            bool any = !board.Empty;
            UI.Visible(Find<Grid>("Film"), !focus && board.Frames.Length > 3);
            UI.Visible(Find<DockPanel>("Tools"), any && !focus);
            UI.Visible(Btn("FindArea"), board.Frames.Length > 3);
            UI.Visible(Btn("Alternative"), options != null && options.Length > 1 && !masking);
            if (options != null)
                Btn("Alternative").Content = T("Next change  ", "换一个  ") + (optionIndex+1) + "/" + options.Length;
            Btn("FindArea").Content = finding ? T("Cancel search", "取消框选") : savedPicks == null
                ? T("Find a change", "框选找变化") : T("Undo search", "恢复原选帧");
            Btn("FindArea").Style = UI.Style(finding ? "Primary" : "Plain");
            Btn("FindArea").ToolTip = T("Drag around a small area to pick frames by changes there. This does not hide anything.",
                "圈出一块想看的区域，按这里的变化重新选帧。黄框不会遮挡内容。");
            Btn("Undo").Content = T("Undo mask", "撤销遮挡");
            UI.Visible(Btn("Undo"), cover.Count > 0);
            Btn("Edit").Content = masking ? T("Done masking", "完成遮挡") : T("Mask", "遮挡");
            Btn("Edit").Style = UI.Style(masking ? "Primary" : "Plain");
            string verb = focus ? "" : finding ? T("Draw box", "框选") : masking ? T("Mask", "遮挡") :
                board.Frames.Length > 3 ? T("Selected", "已选") : "";
            for (int i = 0; i < shots.Length; ++i)
            {
                bool chosen = !focus && i == board.Selected;
                shots[i].SetState(chosen, masking, chosen ? verb : "", finding, focus || masking ? Rect.Empty : region);
                UI.Visible(shots[i], expanded < 0 || expanded == i);
                shots[i].ToolTip = finding ? Btn("FindArea").ToolTip : masking ? T("Drag to cover an area", "拖动框选遮挡区域") :
                    T("Double-click to zoom", "双击放大或还原");
            }
            if (any)
            {
                var at = board.Selected;
                var i = board.Picks[at];
                Btn("Back").IsEnabled = i > (at == 0 ? 0 : board.Picks[at-1] + 1);
                Btn("Next").IsEnabled = i < (at == shots.Length-1 ? board.Frames.Length-1 : board.Picks[at+1]-1);
                var tip = Label("Tip");
                tip.Text = masking ? T("Drag a box on any image. It covers that area in every frame.", "拖动框选一个区域，同一位置会在全部画面中遮住。") :
                    board.Frames.Length > 3 ?
                    T("Select A, B or C, then scrub the strip. Double-click to zoom.", "点 A、B 或 C，再拖动时间条换帧。双击画面放大。") :
                    T("Double-click to zoom. Mask private details before asking.", "双击画面放大。提问前可遮挡隐私。");
                if (!board.Imported && ((!board.Video && board.End - board.Frames.Last().Ms > 2000) ||
                     board.Frames.Last().Signature.Max() < 12))
                    tip.Text = T("Last frame is stale or dark. Check the source before asking.", "最后画面已过期或过暗，请先检查来源。");
                if (finding) tip.Text = T("Drag around the area to compare. This is not a mask.", "拖动圈出要比较的区域。黄框不会遮挡内容。");
                tip.ToolTip = tip.Text;
                Find<Border>("Rail").ToolTip = board.Stamp(i);
            }
            Markers();
        }

        private void Markers()
        {
            var canvas = Find<Canvas>("Markers");
            canvas.Children.Clear();
            if (board == null || board.Empty || focus) return;
            double width = canvas.ActualWidth;
            if (width < 4) return;
            for (int i = 0; i < shots.Length; ++i)
            {
                bool selected = i == board.Selected;
                var flag = new Border { Background = selected ? UI.Brush("Amber") : Brushes.White,
                    Width = 21, Height = 20, CornerRadius = new CornerRadius(3), Child = new TextBlock {
                        Text = ((char)('A'+i)).ToString(), HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold,
                        FontSize = 13, Foreground = UI.Brush("Harbor") } };
                var stem = new Border { Width = selected ? 3 : 2, Height = canvas.ActualHeight, Background = flag.Background };
                double x = width * (board.Picks[i] + .5) / board.Frames.Length;
                Canvas.SetLeft(stem, x - 1);
                Canvas.SetLeft(flag, Math.Max(0, Math.Min(width - flag.Width, x - flag.Width / 2)));
                canvas.Children.Add(stem); canvas.Children.Add(flag);
            }
        }

        private void ReplayLabels()
        {
            bool busy = capture != null;
            bool any = !board.Empty;
            Label("SceneTitle").Text = busy ? T("Buffering", "正在采样") : focus ? T("Review", "复盘") :
                any ? T("What did I miss?", "刚才错过了什么？") : T("Voice bar", "悬浮朗读条");
            UI.Visible(Find<Border>("SceneTag"), any || busy);
            Label("SceneInfo").Text = sample ? T("Practice", "示例") : board.Video ? "MP4" : board.Imported ?
                T("Images", "截图") : board.Frames.Length + T(" stills", " 帧");
            Btn("Record").Content = busy ? T("Freeze now", "定格") : T("Choose window", "选取窗口");
            Btn("Record").Style = UI.Style(busy ? "Stop" : "Primary");
            Btn("Import").Content = T("MP4 or images", "视频或截图");
            Btn("Blank").Content = busy ? T("Discard", "放弃采样") : T("Clear", "清空");
            Btn("Return").Content = T("Back to editing", "返回编辑");
            Btn("Focus").Content = T("Clean view", "专注复盘");
            Btn("Card").Content = T("Save PNG", "保存图片");
            Btn("LoadDemo").Content = T("Try the example", "载入示例");
            Btn("Back").ToolTip = T("Previous frame", "上一帧");
            Btn("Next").ToolTip = T("Next frame", "下一帧");
            AutomationProperties.SetName(Btn("Back"), (string)Btn("Back").ToolTip);
            AutomationProperties.SetName(Btn("Next"), (string)Btn("Next").ToolTip);
            AutomationProperties.SetName(Find<Border>("Rail"), T("Select a frame with left and right", "左右键选择画面"));
            foreach (var key in new[] { "Record", "Blank" }) UI.Visible(Btn(key), !focus);
            UI.Visible(Btn("Import"), !focus && !busy);
            UI.Visible(Btn("Return"), focus);
            UI.Visible(Find<DockPanel>("ModePanel"), any && !focus);
            UI.Visible(Label("Brief"), any && focus && expanded < 0);
            UI.Visible(Label("AnswerLabel"), focus);
            Label("Brief").Text = focus ? Prompts.Question(goal, board.Picks.Length, prefs.Chinese, latinQuestion) : "";
            UI.Visible(Find<Border>("EmptyState"), !any);
            UI.Visible(Find<UniformGrid>("Shots"), any);
            UI.Visible(Btn("LoadDemo"), !busy);
            UI.Visible(Btn("OpenBar"), !busy);
            Find<DockPanel>("AnswerLine").Margin = new Thickness(0, focus || !any ? 14 : 0, 0, 7);
            if (!any)
            {
                Label("EmptyTitle").Text = busy ? T("Return to the selected window", "切回选中的窗口") :
                    T("Get one line of advice", "让一句回答留在手边");
                Label("EmptyText").Text = busy ? T("Only the most recent 12 seconds stay in memory. Capture ends after 10 minutes.",
                    "只在内存里滚动保留最近 12 秒。10 分钟后停止采样。") :
                    T("Open the floating bar for a spoken reply. To review a moment, choose a window, MP4 or screenshots.",
                      "打开悬浮朗读条，听一句回答。想复盘时，可以选取窗口、MP4 或截图。");
            }
            RefreshMarks();
        }

        private void Present(int which)
        {
            if (board.Empty) return;
            Unpin();
            if (!focus) wasMax = Main.WindowState == WindowState.Maximized;
            masking = finding = false;
            expanded = which;
            focus = true;
            HideBar();
            Main.WindowState = WindowState.Maximized;
            ReplayLabels();
            HelpText();
        }

        private void ReturnToEdit()
        {
            if (focus && !wasMax) Main.WindowState = WindowState.Normal;
            latinQuestion = false;
            masking = finding = focus = false;
            expanded = -1;
            ReplayLabels();
            HelpText();
        }

        private void HelpText()
        {
            normal = focus ? T("Open Skydive, ask about the images, then select Stop there. Esc returns to editing.",
                "请自行打开 Skydive，询问画面，结束后在其中点停止。Esc 返回编辑。") :
                sample ? T("Practice reply below the replay. Try Read aloud or copy a question for Skydive.",
                    "这是预写的示例回答。可以先试朗读，也可以复制问题给 Skydive。") :
                T("Enter reads the answer. Open Settings to set up a voice shortcut.", "Enter 朗读回答。在设置中可配置朗读快捷键。");
            if (capture != null) normal = T("Only your chosen window is buffered. No audio is captured.", "仅采样你选择的窗口，不录音。");
            if (captureError != "") normal = captureError;
            Status();
        }

        private bool Copy(string text)
        {
            try { Clipboard.SetText(text); return true; }
            catch (Exception) { Message(T("Clipboard busy. Try again.", "剪贴板正忙，请重试。")); return false; }
        }

        private void Ask(bool basicLatin)
        {
            if (board.Empty || !Copy(Prompts.Question(goal, board.Picks.Length, prefs.Chinese, basicLatin))) return;
            latinQuestion = basicLatin;
            if (sample && answer.Text == Cue(prefs.Chinese)) ClearAnswer();
            Present(-1);
            Message(T("Question copied. Open Skydive yourself and paste. Check every visible display first.",
                "问题已复制。先检查所有屏幕上可见的内容，再自行打开 Skydive 粘贴。"), 16000);
        }
    }
}
