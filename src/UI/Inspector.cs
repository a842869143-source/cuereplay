using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private FrameInspector CreateInspector(bool read)
        {
            // Take a snapshot of precisely the selected, masked views. Do not let
            // zoom, crop, or the OCR worker reach the unmasked originals.
            var images = board.Picks.Select(i => cover.Render(board.Frames[i], 1280)).ToArray();
            var stamps = board.Picks.Select(i => board.Stamp(i)).ToArray();
            var inspector = new FrameInspector(images, stamps, board.Selected, read, prefs, sample, marked: region);
            inspector.Surface.Masks = cover.Areas;
            inspector.Export = ShowPairExport;
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) inspector.Box.Owner = Main;
            return inspector;
        }

        private void Inspect(bool read, bool difference = false)
        {
            if (dialog || board.Empty || capture != null || focus) return;
            HidePreview();
            var source = board;
            using (var inspector = CreateInspector(read))
            {
                if (difference && !read && board.Picks.Length > 1) inspector.Surface.SetDifference();
                if (Modal(inspector.Box)) ApplyText(inspector, source);
            }
        }

        private void ApplyText(FrameInspector inspector, Board source)
        {
            if (done || source != board || string.IsNullOrEmpty(inspector.Reply)) return;
            ClearAnswer();
            answer.Text = inspector.Reply;
            if (inspector.Speak) Speak();
            else
            {
                answer.Focus();
                answer.CaretIndex = answer.Text.Length;
                Message(T("Text added. Press Enter to listen.", "已替换回答，按 Enter 朗读。"));
            }
        }
    }

    internal sealed class FrameInspector : IDisposable
    {
        internal readonly Window Box = UI.Load<Window>("Inspector.xaml");
        internal readonly ReviewSurface Surface = new ReviewSurface();
        internal string Reply { get; private set; }
        internal bool Speak { get; private set; }

        private readonly BitmapSource[] frames;
        private readonly string[] stamps;
        private readonly Preferences prefs;
        private readonly TextBox result;
        private readonly ComboBox languages;
        private readonly Slider threshold;
        private readonly bool sample;
        private readonly Rect mark;
        private readonly int[,] pairs = { {0,1}, {1,2}, {0,2} };
        private readonly Button[] levels = new Button[3];
        private Button[] sources;
        private readonly string[] availableTags;
        private string[] tags;
        internal Task CurrentRead { get; private set; }
        private int pair, frame;
        private bool reading, closed, copied;
        private CancellationTokenSource pending;
        internal Func<BitmapSource, Int32Rect, string, CancellationToken, Task<string>> Recognize = FrameText.Read;
        internal Action<string> CopyText = Clipboard.SetText;
        internal Action<BitmapSource, Window> Export;

        private T Find<T>(string key) where T : class { return (T)Box.FindName(key); }
        private Button Btn(string key) { return Find<Button>(key); }
        private TextBlock Label(string key) { return Find<TextBlock>(key); }
        private string T(string en, string zh) { return prefs.Text(en, zh); }
        private static string Name(int i) { return ((char)('A'+i)).ToString(); }
        private string Stamp(int i) { return Name(i) + "  " + stamps[i]; }

        internal FrameInspector(BitmapSource[] images, string[] times, int selected, bool read, Preferences settings, bool practice,
            string[] installed = null, Rect? marked = null)
        {
            prefs = settings;
            availableTags = installed;
            mark = marked ?? Rect.Empty;
            frames = images;
            stamps = times;
            sample = practice;
            frame = selected;
            pair = frame == 2 ? 1 : 0;
            result = Find<TextBox>("Result");
            languages = Find<ComboBox>("Language");
            threshold = Find<Slider>("Threshold");
            Box.Icon = UI.Logo();
            Box.SourceInitialized += delegate { Appearance.Caption(Box, prefs.LightTheme); };
            Box.Closed += delegate { Dispose(); };
            Box.Loaded += delegate { Surface.Focus(); };
            Box.PreviewKeyDown += Shortcut;
            UI.Fit(Box);
            Find<Grid>("CanvasHost").Children.Add(Surface);
            Surface.Changed += Refresh;
            Surface.Selecting += CancelRead;
            Surface.Selected += Read;
            ActionButton("CompareTab", T("Compare", "对比"), "split", () => Mode(false));
            ActionButton("ReadTab", T("Read text", "框选读字"), "text", () => Mode(true));
            ActionButton("Back", T("Back", "返回"), "back", Box.Close);
            ActionButton("Export", T("Mark & export", "标注与导出"), "export", ExportPair);
            Btn("Export").ToolTip = T("Review, annotate or save this view  ·  Ctrl+S", "检查、标注或保存当前视野  ·  Ctrl+S");
            ActionButton("Copy", "", "copy", CopyPassage);
            Btn("Copy").ToolTip = T("Copy the selection or all text, including line breaks  ·  Ctrl+Shift+C",
                "复制选中文字，未选中时复制全部，保留换行  ·  Ctrl+Shift+C");
            Btn("Back").ToolTip = T("Close without changing the reply  ·  Esc", "返回并保留原回答  ·  Esc");
            ActionButton("Split", T("Split", "分屏"), "split", () => Surface.SetBlend(false));
            ActionButton("Blend", T("Blend", "叠影"), "blend", () => Surface.SetBlend(true));
            ActionButton("Difference", T("Difference", "差异"), "diff", Surface.SetDifference);
            Label("ThresholdLabel").Text = T("Threshold", "阈值");
            string hint = T("Lower the threshold to highlight smaller changes in amber. Only overlapping pixels are compared.",
                "向左降低阈值，显示更细微的变化。琥珀色标出差异，只比较重叠区域。");
            Btn("Difference").ToolTip = threshold.ToolTip = hint;
            AutomationProperties.SetName(threshold, T("Difference threshold (%)", "差异阈值（%）"));
            AutomationProperties.SetHelpText(threshold, hint);
            threshold.ValueChanged += delegate { Surface.SetThreshold((int)Math.Round(threshold.Value)); };
            Glyph.Icon(Btn("Reset"), "undo", T("Reset view, divider and threshold  ·  0", "还原视野、分界线和阈值  ·  0"));
            Btn("Reset").Click += delegate { Surface.Reset(); };
            Label("ZoomLabel").Text = T("Zoom", "缩放");
            ActionButton("Marked", "", "scan", () =>
            {
                Surface.FocusRegion(mark);
                if (reading) Read(mark);
            });
            var levelRow = Find<StackPanel>("Levels");
            for (int i=0; i<3; ++i)
            {
                int level = 1 << i;
                var b = UI.Button(level + "×", "Plain", () => Surface.Magnify(level));
                b.MinWidth = 39;
                AutomationProperties.SetName(b, T("Zoom ", "缩放 ") + level + "×");
                levelRow.Children.Add(b);
                levels[i] = b;
            }
            Label("LanguageLabel").Text = T("Text language", "画面文字语言");
            AutomationProperties.SetName(languages, Label("LanguageLabel").Text);
            AutomationProperties.SetName(result, T("Check recognized text", "校对识别文字"));
            Label("Placeholder").Text = T("Select text on the frame, then check it here.", "在画面上框选文字，识别后可以在这里修改。");
            ActionButton("Full", T("Read whole frame", "识别整张画面"), "scan", () => Read(new Rect(0,0,1,1)));
            ActionButton("Use", T("Replace reply", "替换回答"), null, () => Accept(false));
            ActionButton("Say", T("Replace & speak", "替换并朗读"), "say", () => Accept(true));
            Btn("Say").ToolTip = T("Replace the reply and use the current voice settings  ·  Ctrl+Enter",
                "替换回答，沿用当前的朗读和等待设置  ·  Ctrl+Enter");
            result.TextChanged += delegate { TextEdited(); };
            result.SelectionChanged += delegate { TextEdited(); };
            Find<Grid>("Work").SizeChanged += delegate { Refresh(); };
            Mode(read || images.Length < 2);
        }

        private void ActionButton(string name, string text, string icon, Action call)
        {
            var button = Btn(name);
            button.Content = text;
            Glyph.Set(button, icon);
            button.Click += delegate { call(); };
        }

        private void Mark(Button button, bool active)
        {
            button.Style = UI.Style(active ? "SelectedMode" : "Plain");
            AutomationProperties.SetItemStatus(button, active ? T("Selected", "已选") : "");
        }

        private void Mode(bool read)
        {
            bool initial = sources == null;
            if (!initial && reading == read) return;
            // Carry the view between tools. Only change the chosen frame or
            // pair if it would otherwise be unrelated to what was on screen.
            if (!initial && pairs[pair,0] != frame && pairs[pair,1] != frame)
            {
                if (read) frame = pairs[pair,1];
                else pair = frame == 2 ? 1 : 0;
            }
            reading = read;
            UI.Visible(Btn("CompareTab"), frames.Length > 1);
            UI.Visible(Btn("Export"), !read);
            UI.Visible(Btn("Copy"), read);
            UI.Visible(Find<Border>("Effects"), !read);
            UI.Visible(Find<Border>("Tray"), read);
            Mark(Btn("CompareTab"), !read);
            Mark(Btn("ReadTab"), read);
            Box.Title = "CueReplay  ·  " + Btn(read ? "ReadTab" : "CompareTab").Content;
            if (read && tags == null)
            {
                tags = availableTags ?? FrameText.Languages();
                foreach (var tag in tags) languages.Items.Add(LanguageLabel(tag));
                if (tags.Length == 0)
                {
                    languages.Items.Add(T("No OCR language", "无识别语言"));
                    Label("Placeholder").Text = T("You can type a line here.", "仍可在这里手动输入文字。");
                }
                languages.SelectedIndex = Math.Max(0,FrameText.DefaultLanguage(tags, prefs.Chinese && !sample));
                languages.IsEnabled = Btn("Full").IsEnabled = tags.Length != 0;
                languages.SelectionChanged += delegate
                {
                    if (!reading) return;
                    var previous = Surface.Selection;
                    if (previous.IsEmpty || CurrentRead == null) CancelRead(); else Read(previous);
                };
            }
            Btn("Marked").Content = read ? T("Read box", "识别黄框") : T("Fit box", "定位黄框");
            UI.Visible(Btn("Marked"), !mark.IsEmpty && (!read || tags.Length != 0));
            UI.Visible(Label("ZoomLabel"), Btn("Marked").Visibility == Visibility.Collapsed);
            var row = Find<StackPanel>("Sources");
            row.Children.Clear();
            sources = new Button[read ? frames.Length : frames.Length == 2 ? 1 : 3];
            for (int i=0; i<sources.Length; ++i)
            {
                int index = i;
                string label = read ? Name(i) : Name(pairs[i,0]) + " / " + Name(pairs[i,1]);
                var button = UI.Button(label, "Plain", () => Switch(index));
                button.ToolTip = read ? Stamp(i) : Stamp(pairs[i,0]) + "   /   " + Stamp(pairs[i,1]);
                button.MinWidth = read ? 44 : 60;
                button.Margin = new Thickness(1,0,1,0);
                AutomationProperties.SetName(button, (string)button.ToolTip);
                row.Children.Add(button);
                sources[i] = button;
            }
            Switch(read ? frame : pair, true, initial);
        }

        internal static string LanguageLabel(string tag)
        {
            if (tag.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase)) return "简体中文";
            if (tag.StartsWith("zh-Hant", StringComparison.OrdinalIgnoreCase)) return "繁體中文";
            if (tag == "en-US") return "English (US)";
            if (tag == "en-GB") return "English (UK)";
            try
            {
                string name = System.Globalization.CultureInfo.GetCultureInfo(tag).NativeName;
                return name.Length <= 17 ? name : tag;
            }
            catch (ArgumentException) { return tag; }
        }

        private void Switch(int index, bool force = false, bool initial = false)
        {
            if (!force && index == (reading ? frame : pair)) return;
            ResetRead();
            if (reading) frame = index; else pair = index;
            for (int i=0; i<sources.Length; ++i) Mark(sources[i], i == index);
            int a = reading ? frame : pairs[pair,0], b = reading ? -1 : pairs[pair,1];
            Surface.Show(frames[a], Stamp(a), b < 0 ? null : frames[b], b < 0 ? null : Stamp(b), !initial);
            if (!mark.IsEmpty)
            {
                if (initial) Surface.FocusRegion(mark);
                if (reading) Surface.SelectRegion(mark);
            }
            AutomationProperties.SetName(Surface, Box.Title + "  " + sources[index].ToolTip);
        }

        private void Refresh()
        {
            bool diff = Surface.Difference;
            bool narrow = Find<Grid>("Work").ActualWidth < 950;
            Mark(Btn("Split"), !Surface.Blend && !diff);
            Mark(Btn("Blend"), Surface.Blend);
            Mark(Btn("Difference"), diff);
            UI.Visible(Find<Grid>("ThresholdPanel"), diff);
            UI.Visible(Label("Amount"), !diff);
            threshold.Value = Surface.Threshold;
            Label("ThresholdValue").Text = Surface.Threshold + "%";
            Glyph.Set(Btn("Split"), narrow ? null : "split");
            Glyph.Set(Btn("Blend"), narrow ? null : "blend");
            Glyph.Set(Btn("Difference"), narrow ? null : "diff");
            for (int i=0; i<3; ++i) Mark(levels[i], Surface.Zoom == (1 << i));
            var amount = Label("Amount");
            int percent = (int)Math.Round(Surface.Fraction*100);
            amount.Text = reading ? Stamp(frame) : Name(pairs[pair,0]) + " " + percent + "%";
            amount.Margin = new Thickness(reading ? 0 : 14, 0, 0, 0);
            var tip = Label("Tip");
            bool aspect = Surface.DifferentShape;
            tip.Text = diff ? DifferenceHint(narrow) :
                Surface.Zoom > 1 ? T("Right-drag to pan · Shift + arrows", "按住右键拖动平移 · Shift + 方向键") :
                reading ? T("Drag around text · Scroll to zoom", "拖动框选文字，滚轮放大") :
                aspect ? T("Different aspect ratios · centered", "画幅比例不同，已居中对齐") :
                Surface.Blend ? T("Drag to blend · Use ← or → for fine control", "拖动调整叠影，← → 微调") :
                T("Drag the divider · Use ← or → for fine control", "拖动分界线，← → 微调");
            tip.ToolTip = (diff ? DifferenceHint(false) + "  ·  " + threshold.ToolTip : tip.Text) +
                T("  ·  Scroll to zoom, right-drag to pan, 0 to reset",
                "  ·  滚轮缩放，按住右键拖动平移，0 还原");
            AutomationProperties.SetHelpText(Surface, (string)tip.ToolTip);
            AutomationProperties.SetItemStatus(Surface, (diff ? Label("ThresholdLabel").Text + " " +
                Label("ThresholdValue").Text : amount.Text) + "  " + Surface.Zoom + "×");
        }

        private string DifferenceHint(bool narrow)
        {
            if (Surface.DifferentShape)
                return narrow ? T("Overlap only", "仅重叠区") : T("Different shapes · overlap only", "画幅不同，仅比较重叠区域");
            if (!Surface.HasChanges)
                return narrow ? T("None above", "未超阈值") : T("No changes above this threshold", "没有超过阈值的变化");
            if (Surface.Zoom > 1) return T("Drag to pan", "拖动画面平移");
            return narrow ? T("Lower for more", "越低越灵敏") :
                T("Amber marks changes · lower for more", "琥珀色标出变化，阈值越低越灵敏");
        }

        private void Shortcut(object sender, KeyEventArgs e)
        {
            if (languages.IsDropDownOpen) return;
            if (e.Key == Key.Escape) { e.Handled = true; if (!e.IsRepeat) Box.Close(); return; }
            if (!reading && e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                if (!e.IsRepeat) ExportPair();
                return;
            }
            if (reading && e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                e.Handled = true;
                if (!e.IsRepeat) CopyPassage();
                return;
            }
            if (reading && e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control && !e.IsRepeat)
            {
                e.Handled = true;
                Accept(true);
                return;
            }
            if (result.IsKeyboardFocusWithin || languages.IsKeyboardFocusWithin) return;
            var modifiers = Keyboard.Modifiers;
            if (modifiers == ModifierKeys.None || modifiers == ModifierKeys.Shift)
                e.Handled = Surface.Navigate(e.Key, modifiers == ModifierKeys.Shift);
        }

        private void ExportPair()
        {
            if (reading || closed || Export == null) return;
            string mode = Surface.Difference
                ? (Surface.DifferentShape ? T("Overlap · threshold", "重叠区 · 阈值") : T("Difference · threshold", "差异 · 阈值"))
                : (string)Btn(Surface.Blend ? "Blend" : "Split").Content;
            Export(Surface.Comparison(mode), Box);
            if (!closed) Surface.Focus();
        }

        private void CopyPassage()
        {
            if (closed || !reading || !Btn("Copy").IsEnabled) return;
            bool selected = result.SelectionLength > 0;
            copied = true;
            try
            {
                CopyText(selected ? result.SelectedText : result.Text);
                Label("Status").Text = selected ? T("Selection copied.", "已复制选中文字。") : T("All text copied.", "已复制全部文字。");
            }
            catch (Exception)
            {
                Label("Status").Text = T("Could not copy. Check the clipboard and retry.", "复制失败，请检查剪贴板后重试。");
            }
        }

        private void TextEdited()
        {
            if (copied)
            {
                copied = false;
                Label("Status").Text = T("Select a passage to copy or use it as a reply.", "选中一段文字，可以只复制或使用这一段。");
            }
            Count();
        }

        private void CancelRead()
        {
            if (pending != null)
            {
                var old = pending;
                pending = null;
                old.Cancel();
            }
            CurrentRead = null;
            copied = false;
            result.IsReadOnly = false;
            if (reading)
            {
                bool available = tags.Length != 0;
                Label("Status").Text = available ? T("Windows OCR · Check the text before listening.", "Windows 本机识别，请校对后再朗读。")
                    : T("No OCR language. Add one in Windows language settings, then reopen this view.", "没有可用的识别语言。请在 Windows 语言设置中添加文字识别功能，再重新打开。");
                Btn("Full").IsEnabled = available;
            }
            Count();
        }

        private void ResetRead()
        {
            CancelRead();
            result.IsUndoEnabled = false;
            result.Clear();
            result.IsUndoEnabled = true;
            Count();
        }

        internal void Read(Rect area)
        {
            CurrentRead = RecognizeRegion(area);
        }

        private async Task RecognizeRegion(Rect area)
        {
            CancelRead();
            if (!reading || closed || languages.SelectedIndex < 0 || tags.Length == 0) return;
            var image = frames[frame];
            var region = FrameText.Bounds(area, image.PixelWidth, image.PixelHeight);
            var status = Label("Status");
            if (region.IsEmpty)
            {
                Surface.SelectRegion(Rect.Empty);
                status.Text = result.Text.Length>0 ? T("Text kept. Draw a larger box.", "已保留文字，请重新框选更大区域。") :
                    T("Draw a larger box around the words.", "选区太小，请重新框住文字。");
                return;
            }
            ResetRead();
            Surface.SelectRegion(area);
            var tag = tags[languages.SelectedIndex];
            status.Text = T("Reading locally…", "正在本机识别…");
            result.IsReadOnly = true;
            Btn("Full").IsEnabled = false;
            using (var request = new CancellationTokenSource(TimeSpan.FromSeconds(15)))
            {
                pending = request;
                try
                {
                    string value = await Task.Run(() => Recognize(image, region, tag, request.Token));
                    // A later drag, another language, another frame and a closed
                    // window all invalidate this result, even when the OS finished.
                    if (pending != request || closed) return;
                    request.Token.ThrowIfCancellationRequested();
                    result.IsUndoEnabled = false;
                    result.Text = value;
                    result.IsUndoEnabled = true;
                    status.Text = value.Length == 0
                        ? T("No text found. Check the language or draw a tighter box.", "没有识别到文字。请检查语言，或缩小选区再试。")
                        : T("Check the text. Select part of it to use only that passage.", "请校对文字。选中一段，可只替换和朗读这一段。");
                }
                catch (Exception)
                {
                    if (pending == request && !closed)
                        status.Text = T("Windows could not read this area. Check the language or try a smaller box.",
                            "Windows 未能识别，请检查语言或尝试更小的选区。");
                }
                finally
                {
                    if (pending == request && !closed)
                    {
                        pending = null;
                        result.IsReadOnly = false;
                        Btn("Full").IsEnabled = true;
                        Count();
                    }
                }
            }
        }

        private string Passage()
        {
            return (result.SelectionLength > 0 ? result.SelectedText : result.Text).Trim();
        }

        private void Count()
        {
            string text = Passage();
            bool valid = text.Length <= Reader.Limit && Reader.Plain(text).Length > 0;
            Btn("Copy").IsEnabled = !closed && pending == null && text.Length > 0;
            Btn("Copy").Content = result.SelectionLength > 0 ? T("Copy selection", "复制选中") : T("Copy all", "复制全部");
            Btn("Use").IsEnabled = Btn("Say").IsEnabled = pending == null && valid;
            UI.Visible(Label("Placeholder"), result.Text.Length == 0);
            var count = Label("Count");
            count.Text = (result.SelectionLength > 0 ? T("Selected ", "已选 ") : "") + text.Length + " / " + Reader.Limit;
            count.Foreground = UI.Brush(text.Length > Reader.Limit ? "DangerText" : "Dim");
            count.ToolTip = T("Select up to 240 characters to replace the reply. Copying keeps the full text.",
                "替换回答时最多使用 240 字，复制不受此限制。");
        }

        private void Accept(bool speak)
        {
            if (closed || !reading || !Btn("Use").IsEnabled) return;
            Reply = Reader.Plain(Passage());
            Speak = speak;
            Box.DialogResult = true;
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            ResetRead();
        }
    }
}
