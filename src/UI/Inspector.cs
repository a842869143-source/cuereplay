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
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) inspector.Box.Owner = Main;
            return inspector;
        }

        private void Inspect(bool read)
        {
            if (dialog || board.Empty || capture != null || focus) return;
            HidePreview();
            var source = board;
            using (var inspector = CreateInspector(read))
            {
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
        private readonly bool sample;
        private readonly Rect mark;
        private readonly int[,] pairs = { {0,1}, {1,2}, {0,2} };
        private readonly Button[] levels = new Button[3];
        private Button[] sources;
        private readonly string[] availableTags;
        private string[] tags;
        internal Task CurrentRead { get; private set; }
        private int pair, frame;
        private bool reading, closed;
        private CancellationTokenSource pending;
        internal Func<BitmapSource, Int32Rect, string, CancellationToken, Task<string>> Recognize = FrameText.Read;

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
            Box.Icon = UI.Logo();
            Box.SourceInitialized += delegate { Appearance.Caption(Box, prefs.LightTheme); };
            Box.Closed += delegate { Dispose(); };
            Box.Loaded += delegate { Surface.Focus(); };
            Box.PreviewKeyDown += Shortcut;
            UI.Fit(Box);
            Find<Grid>("CanvasHost").Children.Add(Surface);
            Surface.Changed += Refresh;
            Surface.Selecting += ResetRead;
            Surface.Selected += Read;
            ActionButton("CompareTab", T("Compare", "对比"), "split", () => Mode(false));
            ActionButton("ReadTab", T("Read text", "框选读字"), "text", () => Mode(true));
            ActionButton("Back", T("Back", "返回"), "back", Box.Close);
            ActionButton("Export", T("Save PNG", "保存对比图"), "export", () => Preview(true));
            ActionButton("Cancel", T("Back to compare", "返回对比"), "back", () => Preview(false));
            ActionButton("Save", T("Save PNG…", "保存 PNG…"), "export", Save);
            Label("PreviewTitle").Text = T("Check the comparison", "检查对比图");
            Btn("Back").ToolTip = T("Close without changing the reply  ·  Esc", "返回并保留原回答  ·  Esc");
            ActionButton("Split", T("Split", "分屏"), "split", () => Surface.SetBlend(false));
            ActionButton("Blend", T("Blend", "叠影"), "blend", () => Surface.SetBlend(true));
            Glyph.Icon(Btn("Reset"), "undo", T("Reset zoom and divider  ·  0", "还原缩放和分界线  ·  0"));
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
            result.TextChanged += delegate { Count(); };
            result.SelectionChanged += delegate { Count(); };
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
            if (sources != null && reading == read) return;
            reading = read;
            UI.Visible(Btn("CompareTab"), frames.Length > 1);
            UI.Visible(Btn("Export"), !read);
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
                    if (previous.IsEmpty || CurrentRead == null) ResetRead(); else Read(previous);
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
            Switch(read ? frame : pair, true);
        }

        private static string LanguageLabel(string tag)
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

        private void Switch(int index, bool force = false)
        {
            if (!force && index == (reading ? frame : pair)) return;
            ResetRead();
            if (reading) frame = index; else pair = index;
            for (int i=0; i<sources.Length; ++i) Mark(sources[i], i == index);
            int a = reading ? frame : pairs[pair,0], b = reading ? -1 : pairs[pair,1];
            Surface.Show(frames[a], Stamp(a), b < 0 ? null : frames[b], b < 0 ? null : Stamp(b), !force);
            if (!mark.IsEmpty)
            {
                if (force) Surface.FocusRegion(mark);
                if (reading) Surface.SelectRegion(mark);
            }
            AutomationProperties.SetName(Surface, Box.Title + "  " + sources[index].ToolTip);
        }

        private void Refresh()
        {
            Mark(Btn("Split"), !Surface.Blend);
            Mark(Btn("Blend"), Surface.Blend);
            for (int i=0; i<3; ++i) Mark(levels[i], Surface.Zoom == (1 << i));
            var amount = Label("Amount");
            int percent = (int)Math.Round(Surface.Fraction*100);
            amount.Text = reading ? Stamp(frame) : Name(pairs[pair,0]) + " " + percent + "%";
            amount.Margin = new Thickness(reading ? 0 : 14, 0, 0, 0);
            var tip = Label("Tip");
            bool aspect = !reading && frames[pairs[pair,0]].PixelWidth * frames[pairs[pair,1]].PixelHeight !=
                                      frames[pairs[pair,0]].PixelHeight * frames[pairs[pair,1]].PixelWidth;
            tip.Text = Surface.Zoom > 1 ? T("Right-drag to pan · Shift + arrows", "按住右键拖动平移 · Shift + 方向键") :
                reading ? T("Drag around text · Scroll to zoom", "拖动框选文字，滚轮放大") :
                aspect ? T("Different aspect ratios · centered", "画幅比例不同，已居中对齐") :
                Surface.Blend ? T("Drag to blend · Use ← or → for fine control", "拖动调整叠影，← → 微调") :
                T("Drag the divider · Use ← or → for fine control", "拖动分界线，← → 微调");
            tip.ToolTip = tip.Text + T("  ·  Scroll to zoom, right-drag to pan, 0 to reset",
                "  ·  滚轮缩放，按住右键拖动平移，0 还原");
            AutomationProperties.SetHelpText(Surface, (string)tip.ToolTip);
            AutomationProperties.SetItemStatus(Surface, amount.Text + "  " + Surface.Zoom + "×");
        }

        private void Shortcut(object sender, KeyEventArgs e)
        {
            if (Find<DockPanel>("Preview").Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) { e.Handled = true; Preview(false); }
                return;
            }
            if (languages.IsDropDownOpen) return;
            if (e.Key == Key.Escape) { e.Handled = true; Box.Close(); return; }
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

        private void Preview(bool show)
        {
            var output = Find<Image>("Output");
            output.Source = show ? Surface.Comparison((string)Btn(Surface.Blend ? "Blend" : "Split").Content) : null;
            Label("PreviewHint").Text = T("Check both images for private details. Only this preview is saved.",
                "请检查两张画面中的隐私信息。只会保存当前预览图。");
            UI.Visible(Find<Grid>("Work"), !show);
            UI.Visible(Find<DockPanel>("Preview"), show);
            if (show) Btn("Cancel").Focus(); else Surface.Focus();
        }

        private void Save()
        {
            var image = Find<Image>("Output").Source as BitmapSource;
            if (closed || image == null) return;
            try
            {
                if (PngFile.Save(Box, image, () => !closed))
                    Label("PreviewHint").Text = T("Comparison saved.", "对比图已保存。");
            }
            catch (Exception)
            {
                Label("PreviewHint").Text = T("Could not save the PNG. Choose a writable folder.", "PNG 保存失败，请换一个可写目录。");
            }
        }

        private void ResetRead()
        {
            if (pending != null)
            {
                var old = pending;
                pending = null;
                old.Cancel();
            }
            CurrentRead = null;
            result.IsUndoEnabled = false;
            result.Clear();
            result.IsUndoEnabled = true;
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

        internal void Read(Rect area)
        {
            CurrentRead = RecognizeRegion(area);
        }

        private async Task RecognizeRegion(Rect area)
        {
            ResetRead();
            if (!reading || closed || languages.SelectedIndex < 0 || tags.Length == 0) return;
            var image = frames[frame];
            var region = FrameText.Bounds(area, image.PixelWidth, image.PixelHeight);
            var status = Label("Status");
            if (region.IsEmpty)
            {
                Surface.SelectRegion(Rect.Empty);
                status.Text = T("Draw a larger box around the words.", "选区太小，请重新框住文字。");
                return;
            }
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
            Btn("Use").IsEnabled = Btn("Say").IsEnabled = pending == null && valid;
            UI.Visible(Label("Placeholder"), result.Text.Length == 0);
            var count = Label("Count");
            count.Text = (result.SelectionLength > 0 ? T("Selected ", "已选 ") : "") + text.Length + " / " + Reader.Limit;
            count.Foreground = UI.Brush(text.Length > Reader.Limit ? "DangerText" : "Dim");
            count.ToolTip = T("For a long result, select up to 240 characters.", "结果较长时，可选取 240 字以内的一段。");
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
