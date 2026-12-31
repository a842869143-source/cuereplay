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
        private sealed class PreviousPicks
        {
            internal int[] Frames;
            internal int Selection,Index;
            internal Rect Area;
            internal int[][] Alternatives;
            internal Rect[] Masks;
        }
        private readonly List<PreviousPicks> previousPicks=new List<PreviousPicks>();
        private bool CanRestorePicks { get { return previousPicks.Count>0; } }
        private int[][] options;
        private int optionIndex;
        private int expanded = -1;
        private int previewIndex = -1;
        private readonly Redaction cover = new Redaction();
        private Shot[] shots = new Shot[0];
        private string captureError = "";

        private void SetupReplay()
        {
            On("LoadDemo", LoadExample); On("Import", Import); On("Blank", ClearWithCheck);
            On("Record", () => { if (capture == null) PickWindow(); else Freeze(true); });
            On("Back", () => Step(-1)); On("Next", () => Step(1));
            On("Return", ReturnToEdit);
            On("Focus", () => Present(-1));
            On("Edit", () => { finding = false; masking = !masking; RefreshMarks(); });
            On("FindArea", ToggleArea);
            On("NewBox", BeginFind);
            On("Alternative", NextArea);
            On("Undo", () => { cover.Undo(); PaintFrames(); });
            On("Card", SaveCard);
            On("Compare", () => Inspect(false));
            On("Extract", () => Inspect(true));
            var rail = Find<Border>("Rail");
            rail.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                HidePreview();
                rail.Focus();
                rail.CaptureMouse();
                Seek(e.GetPosition(rail).X);
            };
            rail.MouseMove += delegate(object o, MouseEventArgs e)
            {
                double x = e.GetPosition(rail).X;
                if (rail.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed) Seek(x);
                else if (e.LeftButton == MouseButtonState.Released) PreviewAt(x);
            };
            rail.MouseLeave += delegate { HidePreview(); };
            rail.MouseLeftButtonUp += delegate { rail.ReleaseMouseCapture(); };
            rail.KeyDown += ScrubKey;
            Main.Deactivated += delegate { HidePreview(); };
            rail.GotKeyboardFocus += delegate { rail.BorderBrush = UI.Brush("Amber"); rail.BorderThickness = new Thickness(2); };
            rail.LostKeyboardFocus += delegate { rail.BorderThickness = new Thickness(0); };
            rail.SizeChanged += delegate { HidePreview(); Markers(); };
            Find<Grid>("ImageArea").SizeChanged += delegate { FitGallery(); };
            Find<Canvas>("Ruler").SizeChanged += delegate { Ticks(); };
        }

        private void SizeStudio()
        {
            var root = Find<Grid>("Root");
            FitContents(root.ActualHeight, root.ActualWidth);
        }

        // The footage keeps the flexible row. Compact the workbench before shrinking images.
        private void FitContents(double h, double w = 0)
        {
            bool tight = h > 0 && h < 635;
            bool mini = h > 0 && h < 555;
            bool narrow = w > 0 && w < 990;
            double gutter = narrow ? 18 : 27;
            var root = Find<Grid>("Root");
            root.RowDefinitions[0].Height = new GridLength(mini ? 43 : tight ? 48 : 56);
            Find<Grid>("Studio").Margin = Find<StackPanel>("Desk").Margin = Find<DockPanel>("Header").Margin = new Thickness(gutter,0,gutter,0);
            Label("SceneTitle").FontSize = tight ? 19 : 22;
            bool shortHeader = w > 0 && w < 904;
            Find<DockPanel>("CommandLabel").Width = shortHeader ? 0 : narrow ? 125 : w < 1080 ? 151 : 183;
            UI.Visible(Find<Border>("ShortcutChip"), !narrow);
            UI.Visible(Find<DockPanel>("CommandLabel"), !shortHeader);
            Btn("Commands").Padding = new Thickness(shortHeader ? 6 : 11,3,shortHeader ? 0 : 11,3);
            Find<DockPanel>("Headline").Margin = new Thickness(0, mini ? 5 : tight ? 9 : 15, 0, mini ? 5 : tight ? 9 : 13);
            Find<UniformGrid>("Strip").Height = mini ? 27 : tight ? 34 : 46;
            Find<Canvas>("Ruler").Height = mini ? 0 : 25;
            Find<DockPanel>("Tools").Margin = new Thickness(0, tight ? 3 : 8, 0, mini ? 4 : tight ? 6 : 11);
            Find<DockPanel>("ModePanel").Margin = new Thickness(0, mini ? 5 : tight ? 8 : 16, 0, mini ? 5 : tight ? 7 : 13);
            Find<DockPanel>("Foot").Margin = new Thickness(0, 0, 0, tight ? 4 : 11);
            Find<Grid>("Film").Margin = new Thickness(0, mini ? 6 : tight ? 4 : 11, 0, 0);
            Find<Viewbox>("EmptyArt").Height = tight ? 33 : 52;
            UI.Visible(Label("ModesLabel"), !narrow);
            foreach (var m in modes)
                if (m != null) m.Padding = new Thickness(narrow ? 7 : 12,4,narrow ? 7 : 12,4);
            answer.Height = tight ? 48 : 58;
            Btn("Read").Margin = new Thickness(tight ? 5 : 8);
            Label("Brief").FontSize = mini ? 13 : 15;
            Label("Brief").LineHeight = mini ? 18 : 23;
            if (board != null) { FitTools(w); FitGallery(); }
        }

        private void FitGallery()
        {
            if (board == null || board.Empty || board.Picks.Length == 0) return;
            var stage = Find<Grid>("ImageArea");
            var gallery = Find<UniformGrid>("Shots");
            if (stage.ActualWidth < 10) return;
            double pane = (stage.ActualWidth + 12)/(expanded < 0 ? board.Picks.Length : 1) - 15;
            double height = 0;
            for (int i=0; i<shots.Length; ++i)
                if (expanded < 0 || i == expanded) height = Math.Max(height, shots[i].FittedHeight(pane));
            gallery.MaxHeight = height < 1 ? double.PositiveInfinity : Math.Ceiling(height + 37);
            // A single image or zoom should not stretch its header across empty black space.
            bool solo = expanded >= 0 || shots.Length == 1;
            gallery.MaxWidth = solo && height > 0 && stage.ActualHeight > 37
                ? Math.Max(220, Math.Ceiling(pane * (stage.ActualHeight - 37)/height) + 15)
                : double.PositiveInfinity;
            gallery.HorizontalAlignment = solo ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            gallery.VerticalAlignment = VerticalAlignment.Center;
        }

        private void FitTools(double w)
        {
            bool crowded = (w > 0 && w < 1020) || CanRestorePicks || cover.Count > 0;
            bool tiny = w > 0 && w < 920;
            foreach (var name in new[] { "FindArea", "Edit", "Card", "Focus", "Alternative", "Undo" })
                Btn(name).Padding = new Thickness(crowded ? 7 : 10,4,crowded ? 7 : 10,4);
            bool hint = !crowded || board.Frames.Length <= 3;
            bool shortIntake = w > 0 && w < 1010 && !board.Empty;
            string[] names = {"Import","Paste"};
            string[] labels = {T("Open","打开"),T("Paste","粘贴")};
            for (int k=0; k<names.Length; k++)
            {
                Btn(names[k]).Content = shortIntake ? null : labels[k];
                AutomationProperties.SetName(Btn(names[k]),labels[k]);
            }
            if (crowded && cover.Count>0)
                Glyph.Icon(Btn("Undo"),"undo",T("Undo mask","撤销遮挡"));
            else
            {
                Btn("Undo").ClearValue(AutomationProperties.NameProperty);
                Btn("Undo").Content = T("Undo mask","撤销遮挡");
            }
            if (!board.Empty)
            {
                var scene = Label("SceneInfo");
                string summary = board.Frames.Length + T(board.Frames.Length == 1 ? " frame" : " frames", " 帧");
                string context = masking ? T("Drag to mask all frames", "拖动框选，遮挡全部画面") :
                    !focus && (finding || !region.IsEmpty) ? T("Amber box compares only", "黄框只比较变化，不会遮挡") :
                    StaleFrame() ? T("Check the last frame", "请检查末帧是否有效") : "";
                string concise = w > 0 && w < 960 && !focus
                    ? board.Frames.Length + T(board.Frames.Length == 1 ? " frame" : " frames", " 帧") : summary;
                scene.Text = context == "" ? concise : context;
                UI.Visible(Label("SceneTitle"), !tiny || context == "" || focus);
                scene.ToolTip = context == "" ? summary : Label("Tip").Text;
                scene.Foreground = UI.Brush(context == "" ? "Dim" : "Accent");
            }
            UI.Visible(Label("Tip"), hint);
            UI.Visible(Find<Border>("HintDivider"), hint);
            if (tiny && !focus)
                Glyph.Icon(Btn("Focus"), "expand", T("Clean view", "专注复盘"));
            else
            {
                Btn("Focus").Content = T("Clean view", "专注复盘");
                Btn("Focus").ClearValue(AutomationProperties.NameProperty);
                Btn("Focus").ClearValue(ToolTipService.ToolTipProperty);
            }
        }

        private bool StaleFrame()
        {
            if (board.Imported || board.Empty) return false;
            var last = board.Frames.Last();
            return (!board.Video && board.End - last.Ms > 2000) || last.Signature.Max() < 12;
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

        private void SavePicks()
        {
            // Only indices and normalized rectangles. Restoring old picks can
            // never roll back privacy masks or restore a former source.
            if (previousPicks.Count>=12) previousPicks.RemoveAt(0);
            previousPicks.Add(new PreviousPicks { Frames=(int[])board.Picks.Clone(), Selection=board.Selected,
                Area=region, Alternatives=options, Index=optionIndex, Masks=cover.Areas });
        }

        private void BeginFind()
        {
            masking=false;
            finding=!finding;
            RefreshMarks();
        }

        private void ToggleArea()
        {
            if (!CanRestorePicks || finding)
            {
                BeginFind();
                return;
            }
            masking = false;
            var saved=previousPicks[previousPicks.Count-1];
            previousPicks.RemoveAt(previousPicks.Count-1);
            region=saved.Area;
            options=saved.Masks.SequenceEqual(cover.Areas) ? saved.Alternatives : null;
            optionIndex=saved.Index;
            saved.Frames.CopyTo(board.Picks,0);
            board.Selected=saved.Selection;
            for (int i = 0; i < shots.Length; i++) PaintFrame(i);
            RefreshMarks();
            Message(T("Restored your previous frames.", "已恢复之前选定的画面。"));
        }

        private void UseBox(Rect rect)
        {
            if (finding)
            {
                finding = false;
                try
                {
                    int[][] choices=null;
                    MouseBusy(() => choices=Board.Alternatives(board.Frames.Select(f => cover.Signature(f,rect)).ToArray()));
                    SavePicks();
                    options=choices;
                    optionIndex = 0;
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

        private void Replace(Board fresh, bool demo, bool append=false)
        {
            if (!append) steps.Clear();
            ResetIntake(fresh);
            if (focus) ReturnToEdit();
            ClearAnswer();
            cover.Reset();
            previousPicks.Clear();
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
                shot.Bookmark += Bookmark;
                shot.KeyDown += ScrubKey;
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
            HidePreview();
            var strip = Find<UniformGrid>("Strip");
            strip.Children.Clear();
            int count = Math.Min(board.Frames.Length, 22);
            for (int i = 0; i < count; i++)
            {
                int n = Math.Min(board.Frames.Length - 1, (int)((i + .5) * board.Frames.Length / count));
                var tile = new Image { Source = cover.Render(board.Frames[n], 112), Stretch = Stretch.UniformToFill };
                strip.Children.Add(new Border { Child = tile, ClipToBounds = true, Opacity = .82,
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

        // Bookmarks and OCR hits refer to a source index, independent of A/B/C.
        // Prefer the active slot if it can reach the index without crossing a neighbour.
        private void RevealFrame(int index)
        {
            if (board == null || index < 0 || index >= board.Frames.Length || focus) return;
            HidePreview();
            finding = masking = false;
            int slot = Array.IndexOf(board.Picks,index);
            if (slot < 0)
            {
                int gap = ~Array.BinarySearch(board.Picks,index);
                int left = Math.Max(0,gap-1), right = Math.Min(gap,board.Picks.Length-1);
                slot = board.Selected == left || board.Selected == right ? board.Selected :
                    Math.Abs(board.Picks[left]-index) <= Math.Abs(board.Picks[right]-index) ? left : right;
                SavePicks();
                options = null;
                optionIndex = 0;
                board.Picks[slot] = index;
                PaintFrame(slot);
            }
            Select(slot);
        }

        private void Step(int delta)
        {
            if (!board.Empty) MoveTo(board.Picks[board.Selected] + delta);
        }

        private void ScrubKey(object sender, KeyEventArgs e)
        {
            if (focus || e.Handled || Keyboard.Modifiers != ModifierKeys.None) return;
            if (e.Key == Key.Space && sender == Find<Border>("Rail"))
            {
                e.Handled = true;
                if (!e.IsRepeat) PlayFrames();
                return;
            }
            if (e.Key == Key.M && CanImportMaterial && !board.Empty)
            {
                e.Handled = true;
                if (!e.IsRepeat) Bookmark(sender is Shot ? Array.IndexOf(shots,(Shot)sender) : board.Selected);
                return;
            }
            if (e.Key == Key.Left || e.Key == Key.Right)
            {
                if (sender is Shot) Select(Array.IndexOf(shots, (Shot)sender));
                Step(e.Key == Key.Left ? -1 : 1);
            }
            else if (e.Key >= Key.A && e.Key <= Key.C)
            {
                Select(e.Key - Key.A);
                if (sender is Shot && !board.Empty) shots[board.Selected].Focus();
            }
            else return;
            HidePreview();
            e.Handled = true;
        }

        private int FrameAt(double x)
        {
            double width = Math.Max(1, Find<Border>("Rail").ActualWidth);
            int index = (int)Math.Floor(board.Frames.Length * x / width);
            return Math.Max(0, Math.Min(board.Frames.Length - 1, index));
        }

        private void Seek(double x)
        {
            if (!board.Empty) MoveTo(FrameAt(x));
        }

        private void HidePreview()
        {
            if (previewIndex < 0) return;
            previewIndex = -1;
            Find<Image>("PreviewFrame").Source = null;
            UI.Visible(Find<Border>("Preview"), false);
            UI.Visible(Find<Canvas>("PointerLine"), false);
        }

        private void PreviewAt(double x)
        {
            if (board.Empty || board.Frames.Length <= 3 || focus) return;
            var rail = Find<Border>("Rail");
            if (rail.ActualWidth < 200) return;
            int index = FrameAt(x);
            if (previewIndex == index) return;
            var card = Find<Border>("Preview");
            // Use the same redacted bitmap path as the board. Do not move a pick on hover.
            Find<Image>("PreviewFrame").Source = cover.Render(board.Frames[index], 368);
            Label("PreviewTime").Text = board.Stamp(index);
            previewIndex = index;
            UI.Visible(card,true);
            card.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            double center = rail.ActualWidth * (index + .5) / board.Frames.Length;
            double width = card.DesiredSize.Width;
            Canvas.SetLeft(card, 4 + Math.Max(0,Math.Min(rail.ActualWidth-width,center-width/2)));
            Canvas.SetBottom(card, Find<Border>("Track").ActualHeight + 5);
            var needle = Find<Border>("Needle");
            needle.Height = rail.ActualHeight;
            Canvas.SetLeft(needle,center-1);
            UI.Visible(Find<Canvas>("PointerLine"),true);
        }

        private void MoveTo(int index)
        {
            if (board.Empty) return;
            int was = board.Picks[board.Selected];
            board.Move(index);
            if (was == board.Picks[board.Selected]) return;
            PaintFrame(board.Selected);
            RefreshMarks();
        }

        private void RefreshMarks()
        {
            if (board == null) return;
            bool any = !board.Empty;
            UI.Visible(Find<Grid>("Film"), !focus && board.Frames.Length > 3);
            UI.Visible(Find<StackPanel>("Transport"), !focus && board.Frames.Length > 3);
            UI.Visible(Find<DockPanel>("Tools"), any && !focus);
            RefreshSteps();
            UI.Visible(Btn("Gif"), !focus && board.Frames.Length>=2);
            Glyph.Set(Btn("Gif"),"animation");
            Btn("Gif").ToolTip = T("Export an animated GIF   Ctrl+G", "导出 GIF 动图   Ctrl+G");
            AutomationProperties.SetName(Btn("Gif"),T("Export animated GIF","导出 GIF 动图"));
            AutomationProperties.SetAcceleratorKey(Btn("Gif"),"Ctrl+G");
            UI.Visible(Btn("FindArea"), board.Frames.Length > 3);
            UI.Visible(Btn("Alternative"), options != null && options.Length > 1 && !masking && !finding);
            UI.Visible(Btn("NewBox"),board.Frames.Length>3 && CanRestorePicks && !finding && !masking);
            Glyph.Icon(Btn("NewBox"),"scan",T("Find a change in a new area   Ctrl+F","重新框选找变化   Ctrl+F"));
            if (options != null)
                Btn("Alternative").Content = T("Next change  ", "换一个  ") + (optionIndex+1) + "/" + options.Length;
            Btn("FindArea").Content = finding ? T("Cancel search", "取消框选") : !CanRestorePicks
                ? T("Find a change", "框选找变化") : T("Undo picks", "恢复原选帧");
            Btn("FindArea").Style = UI.Style(finding ? "Active" : "Plain");
            Glyph.Set(Btn("FindArea"), CanRestorePicks && !finding ? "undo" : "scan");
            Btn("FindArea").ToolTip = finding
                ? T("Cancel drawing and keep your current frames. You can also press Esc.", "取消框选，保留当前画面。也可按 Esc。")
                : CanRestorePicks
                ? T("Return to your previous picks and restore the selected frame. Masks stay in place.",
                    "恢复操作前的选帧和选中位置，保留黑色遮挡。")
                : T("Drag around a small area to compare changes. An amber box leaves all details visible.",
                    "圈出一块想看的区域，按这里的变化重新选帧。黄框不会遮挡内容。");
            Btn("Undo").Content = T("Undo mask", "撤销遮挡");
            UI.Visible(Btn("Undo"), cover.Count > 0);
            Btn("Edit").Content = masking ? T("Done masking", "完成遮挡") : T("Mask", "遮挡");
            Btn("Edit").Style = UI.Style(masking ? "Active" : "Plain");
            string verb = focus ? "" : finding ? T("Draw box", "框选") : masking ? T("Mask", "遮挡") :
                board.Frames.Length > 3 ? T("Selected", "已选") : "";
            for (int i = 0; i < shots.Length; ++i)
            {
                bool chosen = !focus && i == board.Selected;
                shots[i].SetState(chosen, masking, chosen ? verb : "", finding, focus || masking || finding ? Rect.Empty : region);
                shots[i].SetBookmark(steps.Find(board.Picks[i]),!focus && !finding && !masking,prefs.Chinese);
                UI.Visible(shots[i], expanded < 0 || expanded == i);
                shots[i].ToolTip = finding ? T("Drag around the area to compare.", "拖动圈出要比较的区域。") : masking ? T("Drag to cover an area", "拖动框选遮挡区域") :
                    T("Double-click to zoom", "双击放大或还原");
            }
            if (any)
            {
                var at = board.Selected;
                var i = board.Picks[at];
                Label("FrameCount").Text = (i + 1).ToString("00") + " / " + board.Frames.Length.ToString("00");
                Label("FrameCount").ToolTip = board.Stamp(i);
                Btn("Back").IsEnabled = i > (at == 0 ? 0 : board.Picks[at-1] + 1);
                Btn("Next").IsEnabled = i < (at == shots.Length-1 ? board.Frames.Length-1 : board.Picks[at+1]-1);
                var tip = Label("Tip");
                tip.Text = masking ? T("Drag a box on any image. It covers that area in every frame.", "拖动框选一个区域，同一位置会在全部画面中遮住。") :
                    board.Frames.Length > 3 ?
                    T("Select a frame and scrub. Double-click to zoom.", "选中画面后拖动时间轴，双击放大。") :
                    T("Double-click to zoom. Mask private details before asking.", "双击画面放大。提问前可遮挡隐私。");
                if (StaleFrame())
                    tip.Text = T("Last frame is stale or dark. Check the source before asking.", "最后画面已过期或过暗，请先检查来源。");
                if (finding) tip.Text = T("Drag around a change on any frame.", "在任意画面拖动，圈出想比较的区域。");
                else if (!region.IsEmpty && !masking) tip.Text = T("An amber outline compares frames without hiding details.",
                    "黄框只用来比较变化，隐私内容请用黑色遮挡。");
                tip.ToolTip = tip.Text;
                FitTools(Find<Grid>("Root").ActualWidth);
                AutomationProperties.SetItemStatus(Find<Border>("Rail"), board.Stamp(i));
            }
            FitGallery();
            Markers();
        }

        private void Ticks()
        {
            var ruler = Find<Canvas>("Ruler");
            ruler.Children.Clear();
            if (board == null || board.Frames.Length <= 3 || focus || ruler.ActualWidth < 10 || ruler.Height == 0) return;
            int count = board.Frames.Length;
            double width = ruler.ActualWidth;
            // The rail seeks by frame index. Mark observed sample times, not an assumed frame rate.
            int maxDivisions = Math.Min(count - 1, Math.Max(2, Math.Min(8, (int)(width / 148))));
            int divisions = maxDivisions;
            for (int d=maxDivisions; d>=Math.Max(3, maxDivisions-2); --d)
                if ((count-1)%d == 0) { divisions = d; break; }
            for (int j = 0; j < count; j++)
            {
                var tick = new Border { Width = 1, Height = 4, Background = UI.Brush("Edge") };
                Canvas.SetLeft(tick, 4 + (width-8)*(j+.5)/count);
                Canvas.SetBottom(tick, 1);
                ruler.Children.Add(tick);
            }
            for (int j = 0; j <= divisions; j++)
            {
                int n = (int)Math.Round(j*(count-1.0)/divisions);
                double x = 4 + (width-8)*(n+.5)/count;
                var tick = new Border { Width = 1, Height = 7, Background = UI.Brush("Dim") };
                Canvas.SetLeft(tick,x);
                Canvas.SetBottom(tick,1);
                ruler.Children.Add(tick);
                var title = new TextBlock { Text = board.Stamp(n), FontSize = 11.5, Foreground = UI.Brush("Dim"),
                    FontFamily = (FontFamily)Application.Current.FindResource("Numbers") };
                title.Measure(new Size(double.PositiveInfinity, 20));
                Canvas.SetLeft(title, Math.Max(0, Math.Min(width-title.DesiredSize.Width, x-title.DesiredSize.Width/2)));
                Canvas.SetTop(title,0);
                ruler.Children.Add(title);
            }
        }

        private void Markers()
        {
            var canvas = Find<Canvas>("Markers");
            canvas.Children.Clear();
            if (board == null || board.Empty || focus || board.Frames.Length <= 3) return;
            double width = canvas.ActualWidth;
            if (width < 4) return;
            const double size = 20;
            double last = -size;
            for (int i = 0; i < shots.Length; ++i)
            {
                bool selected = i == board.Selected;
                var flag = new Border { Background = selected ? UI.Brush("Amber") : UI.Brush("Light"),
                    Width = size, Height = size, CornerRadius = new CornerRadius(4), Child = new TextBlock {
                        Text = ((char)('A'+i)).ToString(), HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold,
                        FontSize = 12, Foreground = UI.Brush("Slate") } };
                var stem = new Border { Width = selected ? 3 : 2, Height = canvas.ActualHeight, Background = flag.Background };
                double x = width * (board.Picks[i] + .5) / board.Frames.Length;
                Canvas.SetLeft(stem, x - stem.Width/2);
                if (selected)
                {
                    double span = Math.Min(width, Math.Max(9, width / board.Frames.Length));
                    var band = new Border { Width = span, Height = canvas.ActualHeight,
                        Background = new SolidColorBrush(Color.FromArgb(28, 255, 202, 118)),
                        BorderBrush = UI.Brush("Amber"), BorderThickness = new Thickness(1, 0, 1, 2) };
                    Canvas.SetLeft(band, Math.Max(0,Math.Min(width-span, x-span/2)));
                    canvas.Children.Add(band);
                }
                double rightmost = width - (shots.Length-i)*(size+2);
                double left = Math.Max(0, Math.Min(rightmost, Math.Max(last + size + 2,x-size/2)));
                Canvas.SetLeft(flag,left);
                last = left;
                canvas.Children.Add(stem); canvas.Children.Add(flag);
            }
            StepMarkers(canvas,width);
        }

        private void ReplayLabels()
        {
            bool busy = capture != null;
            bool any = !board.Empty;
            UI.Visible(Label("SceneTitle"), true);
            Label("SceneTitle").Text = busy ? T("Buffering", "正在采样") : focus ? T("Clean view", "专注复盘") :
                !any ? T("New replay", "新建复盘") : sample ? T("Practice flight", "飞行示例") :
                board.Video ? T("Video replay","视频复盘") : board.Frames[0].OriginalStamp!=null ? T("Step guide","步骤单复盘") :
                board.Imported ? T("Screenshots","截图复盘") :
                T("Window replay","窗口复盘");
            UI.Visible(Find<Border>("SceneTag"), any || busy);
            if (busy)
            {
                Label("SceneInfo").Text = "";
                Label("SceneInfo").ToolTip = null;
                Label("SceneInfo").Foreground = UI.Brush("Dim");
            }
            Btn("Compare").Content = T("Compare", "对比");
            Btn("Compare").ToolTip = T("Split, blend or highlight differences   Ctrl+D", "分屏、叠影或高亮差异   Ctrl+D");
            Btn("Extract").Content = T("Read text", "框选读字");
            Btn("WordSearch").Content = T("Find text", "逐帧搜字");
            Btn("WordSearch").ToolTip = T("Find text across frames   Ctrl+Shift+F", "搜索各帧出现过的文字   Ctrl+Shift+F");
            Glyph.Set(Btn("WordSearch"),"wordSearch");
            Btn("Extract").ToolTip = T("Select, check and hear text with Windows OCR", "用 Windows 识别画面文字，校对后朗读");
            Glyph.Set(Btn("Compare"), "split");
            Glyph.Set(Btn("Extract"), "text");
            UI.Visible(Find<Border>("InspectActions"), any && !focus && !busy);
            UI.Visible(Btn("Compare"), board.Picks.Length >= 2);
            UI.Visible(Find<Border>("InspectLine"), board.Picks.Length >= 2);
            Btn("Record").Content = busy ? T("Freeze now", "定格") : T("Choose window", "选取窗口");
            Glyph.Set(Btn("Record"), busy ? "stop" : "record");
            Btn("Record").Style = UI.Style(busy ? "Stop" : any ? "Plain" : "Primary");
            Btn("Import").Content = T("Open", "打开");
            Btn("Import").ToolTip = T("Open one MP4 or up to 12 screenshots   Ctrl+O", "打开一段 MP4 或 1–12 张截图   Ctrl+O");
            Btn("Paste").Content = T("Paste", "粘贴");
            Btn("Paste").ToolTip = T("Paste a screenshot or local files   Ctrl+V", "粘贴截图或本地文件   Ctrl+V");
            Glyph.Icon(Btn("Blank"), "clear", busy ? T("Discard the buffer", "放弃采样") : T("Clear board and reply", "清空复盘板和回答"));
            Btn("Return").Content = T("Back to editing", "返回编辑");
            Btn("Focus").Content = T("Clean view", "专注复盘");
            Btn("Card").Content = T("Mark & export", "标注与导出");
            Btn("Card").ToolTip = T("Annotate, copy or save a PNG   Ctrl+S", "给复盘图或单帧加标注、复制或保存 PNG   Ctrl+S");
            Btn("LoadDemo").Content = T("Try the example", "载入示例");
            Glyph.Icon(Btn("Back"), "left", T("Previous frame", "上一帧"));
            Glyph.Icon(Btn("Next"), "right", T("Next frame", "下一帧"));
            Glyph.Icon(Btn("PlayFrames"), "play", T("Play sampled frames   Space on timeline", "回放采样画面   时间轴上按空格"));
            AutomationProperties.SetName(Btn("Back"), (string)Btn("Back").ToolTip);
            AutomationProperties.SetName(Btn("Next"), (string)Btn("Next").ToolTip);
            AutomationProperties.SetName(Find<Border>("Rail"), T("Select a frame with left and right", "左右键选择画面"));
            UI.Visible(Btn("Record"), !focus);
            UI.Visible(Btn("Blank"), !focus && (any || busy));
            UI.Visible(Btn("Import"), !focus && !busy);
            UI.Visible(Btn("Paste"), !focus && !busy);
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
                    T("Drop a replay here", "把复盘素材拖到这里");
                Label("EmptyText").Text = busy ? T("Only the most recent 12 seconds stay in memory. Capture ends after 10 minutes.",
                    "只在内存里滚动保留最近 12 秒。10 分钟后停止采样。") :
                    T("One MP4, up to 12 PNG or JPEG images or a saved guide. Ctrl+V pastes a screenshot.",
                      "支持一段 MP4、最多 12 张 PNG 或 JPEG、听招步骤单。按 Ctrl+V 粘贴截图。");
            }
            RefreshMarks();
            Ticks();
        }

        private void Present(int which)
        {
            if (board.Empty) return;
            HidePreview();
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
                sample && answer.Text == Cue(prefs.Chinese) ? T("Sample reply. Drop an MP4 or screenshots here to review your own.",
                    "这是预写的示例回答。拖入 MP4 或截图，开始自己的复盘。") :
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
