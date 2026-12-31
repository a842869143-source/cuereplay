using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private WordSearch CreateWordSearch(string[] languages = null)
        {
            var source = board;
            var times = Enumerable.Range(0,source.Frames.Length).Select(source.Stamp).ToArray();
            return new WordSearch(prefs,times,source.Picks[source.Selected],region,sample,
                (n,w) => cover.Render(source.Frames[n],w),languages);
        }

        private void SearchWords()
        {
            if (!CanImportMaterial || board.Empty) return;
            HidePreview();
            var source = board;
            using (var search = CreateWordSearch())
            {
                if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) search.Box.Owner = Main;
                if (Modal(search.Box)) ApplyWordFrame(source,search.Accepted);
            }
        }

        private void ApplyWordFrame(Board source, int at)
        {
            if (done || board != source || at < 0 || at >= board.Frames.Length) return;
            RevealFrame(at);
            Message(T("Selected frame ", "已选中第 ") + (at+1) + T(" on the board.", " 帧。"));
        }
    }

    internal sealed class WordSearch : IDisposable
    {
        internal readonly Window Box = UI.Load<Window>("WordSearch.xaml");
        internal readonly WordIndex Index;
        internal int Accepted { get; private set; }
        internal Task Current { get; private set; }
        internal Func<BitmapSource,Int32Rect,string,CancellationToken,Task<string>> Recognize = FrameText.Read;
        internal Action<string> CopyText = Clipboard.SetText;

        private Func<int,int,BitmapSource> render;
        private readonly Preferences prefs;
        private readonly string[] stamps, tags;
        private readonly int start;
        private readonly Rect mark;
        private readonly TextBox query, result;
        private readonly ComboBox languages, scope;
        private readonly ListBox rows;
        private readonly Image preview;
        private readonly Border[] ticks;
        private readonly BitmapSource[] thumbs;
        private bool narrow;
        private CancellationTokenSource pending;
        private bool closed, syncing, composing, stopped;
        private int selected = -1, showing = -1;

        private TItem Item<TItem>(string name) where TItem:class { return (TItem)Box.FindName(name); }
        private Button Button(string name) { return Item<Button>(name); }
        private TextBlock Label(string name) { return Item<TextBlock>(name); }
        private string T(string en, string zh) { return prefs.Text(en,zh); }

        private void Bind(string name,string icon,string label,string key,Action action,bool compact = false)
        {
            var button = Button(name);
            if (compact) Glyph.Icon(button,icon,label);
            else
            {
                button.Content = label;
                Glyph.Set(button,icon);
                AutomationProperties.SetName(button,label);
            }
            button.ToolTip = key == null ? label : label + "   " + key;
            if (key != null) AutomationProperties.SetAcceleratorKey(button,key);
            button.Click += delegate { if (!closed) action(); };
        }

        internal WordSearch(Preferences settings,string[] times,int initial,Rect region,bool sample,
            Func<int,int,BitmapSource> masked,string[] installed = null)
        {
            Index = new WordIndex(times.Length);
            Accepted = -1;
            prefs = settings;
            stamps = times;
            start = initial;
            mark = region;
            render = masked;
            tags = installed ?? FrameText.Languages();
            query = Item<TextBox>("Query");
            result = Item<TextBox>("Result");
            languages = Item<ComboBox>("Language");
            scope = Item<ComboBox>("Scope");
            rows = Item<ListBox>("Rows");
            preview = Item<Image>("View");
            thumbs = new BitmapSource[times.Length];
            Label("Heading").Text = T("Search frame text","逐帧搜字");
            Box.Title = "CueReplay  ·  " + Label("Heading").Text;
            Box.Icon = UI.Logo();
            Box.SourceInitialized += delegate { Appearance.Caption(Box,prefs.LightTheme); };
            UI.Fit(Box);

            foreach (var tag in tags) languages.Items.Add(FrameInspector.LanguageLabel(tag));
            if (tags.Length == 0) languages.Items.Add(T("No OCR language","无识别语言"));
            languages.SelectedIndex = Math.Max(0,FrameText.DefaultLanguage(tags,prefs.Chinese && !sample));
            languages.IsEnabled = tags.Length > 0;
            scope.Items.Add(T("Whole frame","整张画面"));
            scope.Items.Add(T("Bottom third","底部三分之一"));
            if (!mark.IsEmpty) scope.Items.Add(T("Marked area","只查黄框"));
            scope.SelectedIndex = mark.IsEmpty ? 0 : 2;
            languages.SelectionChanged += delegate { Reset(); };
            scope.SelectionChanged += delegate { Reset(); };
            languages.ToolTip = T("Language of the text in the image","画面中的文字语言");
            scope.ToolTip = T("Area to read on every frame","每一帧要识别的范围");
            AutomationProperties.SetName(languages,(string)languages.ToolTip);
            AutomationProperties.SetName(scope,(string)scope.ToolTip);
            AutomationProperties.SetName(rows,T("Matching passages","匹配的文字"));
            AutomationProperties.SetName(result,T("Text in this frame","当前帧文字"));
            AutomationProperties.SetLiveSetting(Label("Status"),AutomationLiveSetting.Polite);
            Item<System.Windows.Shapes.Path>("Glass").Data = Glyph.Path("search");
            Label("Prompt").Text = T("Filter by text","输入关键词筛选");
            AutomationProperties.SetName(query,Label("Prompt").Text);
            AutomationProperties.SetAcceleratorKey(query,"Ctrl+F");
            query.ToolTip=T("Ctrl+F to filter, F3 for the next frame, Shift+F3 for the previous one.",
                "Ctrl+F 筛选，F3 查看下一个匹配帧，Shift+F3 查看上一个。");
            Item<Grid>("Scene").SizeChanged += delegate { Outline(); };
            Item<Grid>("Root").SizeChanged += delegate(object sender,SizeChangedEventArgs e)
            {
                Item<Grid>("TextArea").Height = e.NewSize.Height < 520 ? 64 : 92;
                Button("Back").Content = e.NewSize.Width < 840 ? null : T("Back","返回");
                Glyph.Set(Button("Back"),"back");
                languages.Width = e.NewSize.Width < 840 ? 145 : 165;
                scope.Width = e.NewSize.Width < 840 ? 145 : 165;
                bool slim=e.NewSize.Width < 930;
                if (narrow == slim) return;
                narrow=slim;
                foreach (ListBoxItem entry in rows.Items)
                    UI.Visible(((Grid)entry.Content).Children[2],!slim);
            };

            var strip = Item<UniformGrid>("Timeline");
            ticks = new Border[times.Length];
            for (int i=0;i<times.Length;++i)
            {
                int at = i;
                ticks[i] = new Border { Margin = new Thickness(1,0,1,0),VerticalAlignment=VerticalAlignment.Center };
                var cell = new Grid { Background=Brushes.Transparent, ToolTip=stamps[i] };
                cell.Children.Add(ticks[i]);
                cell.MouseLeftButtonDown += delegate { if (Index.Row(at)>=0) MoveTo(at); };
                strip.Children.Add(cell);
            }

            Bind("Back","back",T("Back","返回"),"Esc",Box.Close);
            Bind("Previous","left",T("Previous matching frame","上一个匹配帧"),"Shift+F3",()=>MoveTo(Index.Step(selected,-1)),true);
            Bind("Next","right",T("Next matching frame","下一个匹配帧"),"F3",()=>MoveTo(Index.Step(selected,1)),true);
            Bind("Keep","panel",T("Go to frame","定位到此帧"),"Enter",Accept);
            Bind("Copy","copy",T("Copy text","复制文字"),"Ctrl+Shift+C",Copy);
            Bind("Clear","close",T("Clear filter","清除筛选"),null,()=> { query.Clear(); query.Focus(); },true);
            Button("Scan").Click += delegate { ToggleScan(); };
            result.SelectionChanged += delegate
            {
                Button("Copy").Content = result.SelectionLength>0 ? T("Copy selection","复制选中") : T("Copy text","复制文字");
                AutomationProperties.SetName(Button("Copy"), (string)Button("Copy").Content);
            };
            rows.SizeChanged += delegate
            {
                if (rows.SelectedItem!=null) rows.ScrollIntoView(rows.SelectedItem);
            };
            rows.SelectionChanged += delegate
            {
                if (!syncing && rows.SelectedIndex >= 0) MoveTo(Index[rows.SelectedIndex].First);
            };
            query.TextChanged += delegate
            {
                if (closed) return;
                UI.Visible(Label("Prompt"),query.Text.Length==0);
                UI.Visible(Button("Clear"),query.Text.Length>0);
                Index.Filter(query.Text);
                rows.Items.Clear();
                for (int i=0;i<Index.Count;++i) rows.Items.Add(Entry(Index[i]));
                MoveTo(Index.Count == 0 ? -1 : Index[0].First);
            };
            TextCompositionManager.AddPreviewTextInputStartHandler(query, (o,e) => composing = e.TextComposition.CompositionText.Length > 0);
            query.PreviewTextInput += delegate { composing = false; };
            query.LostKeyboardFocus += delegate { composing = false; };
            Box.PreviewKeyDown += Press;
            Box.Loaded += delegate { query.Focus(); };
            Box.Closed += delegate { Dispose(); };
            Reset();
        }

        private Rect Region
        {
            get
            {
                if (scope.SelectedIndex == 2) return mark;
                if (scope.SelectedIndex == 1) return new Rect(0,2/3.0,1,1/3.0);
                return new Rect(0,0,1,1);
            }
        }

        private void ToggleScan()
        {
            if (closed || tags.Length == 0) return;
            if (pending != null) { stopped=true; pending.Cancel(); Refresh(); }
            else Current = Scan();
        }

        private void Reset()
        {
            if (closed) return;
            if (pending != null) pending.Cancel();
            stopped = false;
            Index.Clear();
            rows.Items.Clear();
            MoveTo(-1);
            Outline();
        }

        // At most one recognition is in flight. Render one masked source on
        // the UI thread, then pass only frozen pixels and the clip to Windows.
        private async Task Scan()
        {
            Reset();
            var area = Region;
            var tag = tags[languages.SelectedIndex];
            using (var scan = new CancellationTokenSource())
            {
                pending = scan;
                Refresh();
                try
                {
                    for (int i=0;i<stamps.Length;++i)
                    {
                        if (closed || scan.IsCancellationRequested) break;
                        string value = null;
                        try
                        {
                            var image = render(i,1280);
                            var bounds = FrameText.Bounds(area,image.PixelWidth,image.PixelHeight);
                            if (!bounds.IsEmpty)
                            {
                                using (var read=CancellationTokenSource.CreateLinkedTokenSource(scan.Token))
                                {
                                    read.CancelAfter(TimeSpan.FromSeconds(15));
                                    var recognize = Recognize;
                                    value = await Task.Run(() => recognize(image,bounds,tag,read.Token));
                                    read.Token.ThrowIfCancellationRequested();
                                }
                            }
                        }
                        catch (Exception) { value = null; }
                        if (closed || scan.IsCancellationRequested) break;
                        int previous = Index.Matches;
                        Index.Add(value);
                        if (Index.Matches != previous)
                        {
                            int row = Index.Count-1;
                            if (rows.Items.Count == row) rows.Items.Add(Entry(Index[row]));
                            else UpdateRange((ListBoxItem)rows.Items[row],Index[row]);
                            if (selected < 0) { MoveTo(i); continue; }
                        }
                        InvalidateProgress();
                    }
                }
                finally
                {
                    pending = null;
                    if (!closed) Refresh();
                }
            }
        }

        private ListBoxItem Entry(WordRun run)
        {
            var panel = new Grid();
            panel.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
            panel.ColumnDefinitions.Add(new ColumnDefinition());
            panel.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });
            panel.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });
            var time = new TextBlock { FontFamily=(FontFamily)Application.Current.FindResource("Numbers"),
                FontSize=12.5 };
            time.SetResourceReference(TextBlock.ForegroundProperty,"Dim");
            Grid.SetColumn(time,1);
            panel.Children.Add(time);
            var line = new TextBlock { FontSize=15, Margin=new Thickness(0,3,0,0), TextTrimming=TextTrimming.CharacterEllipsis };
            int pos = run.Offset(Index.Query);
            int after = pos + Index.Query.Length;
            if (pos>0) line.Inlines.Add(new Run(pos>6 ? "…" + run.Line.Substring(pos-5,5) : run.Line.Substring(0,pos)));
            if (Index.Query.Length>0) line.Inlines.Add(new Run(run.Line.Substring(pos,Index.Query.Length))
            {
                Background = UI.Brush("Amber"), Foreground = UI.Brush("OnAmber"), FontWeight = FontWeights.SemiBold
            });
            line.Inlines.Add(new Run(run.Line.Substring(after,Math.Min(run.Line.Length-after,100))));
            Grid.SetRow(line,1);
            Grid.SetColumn(line,1);
            panel.Children.Add(line);
            if (thumbs[run.First]==null) thumbs[run.First]=render(run.First,148);
            var thumb = new Border { Width=68,Height=42,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,1,12,1),
                Background=new ImageBrush(thumbs[run.First]) { Stretch=Stretch.UniformToFill } };
            UI.Visible(thumb,!narrow);
            Grid.SetRowSpan(thumb,2);
            panel.Children.Add(thumb);
            var entry = new ListBoxItem { Content=panel, Cursor=Cursors.Hand, Margin=new Thickness(0,1,4,2) };
            entry.MouseDoubleClick += delegate { if (rows.SelectedItem==entry) Accept(); };
            UpdateRange(entry,run);
            return entry;
        }

        private void UpdateRange(ListBoxItem item, WordRun run)
        {
            var time=(TextBlock)((Grid)item.Content).Children[0];
            time.Text=stamps[run.First] + (run.Last>run.First ? " – " + stamps[run.Last] : "");
            AutomationProperties.SetName(item,time.Text+" "+run.Line.Substring(0,Math.Min(160,run.Line.Length)));
        }

        private void MoveTo(int at)
        {
            if (closed) return;
            int row = Index.Row(at);
            selected = row < 0 ? -1 : at;
            syncing = true;
            try
            {
                rows.SelectedIndex = row;
                if (row >= 0) rows.ScrollIntoView(rows.SelectedItem);
            }
            finally { syncing = false; }
            int frame = row >= 0 ? selected : start;
            if (showing != frame)
            {
                showing = frame;
                preview.Source = render(frame,1280);
                Label("Number").Text = (frame+1).ToString("00")+" / "+stamps.Length.ToString("00");
                Label("Stamp").Text = stamps[frame];
                AutomationProperties.SetName(preview,T("Preview at ","预览 ")+stamps[frame]);
                Outline();
            }
            result.Text = row >= 0 ? Index[row].Text : "";
            result.Select(0,0);
            result.ScrollToHome();
            Refresh();
        }

        private void Outline()
        {
            var image = preview.Source as BitmapSource;
            var border = Item<Border>("Outline");
            UI.Visible(border,image != null && scope.SelectedIndex > 0);
            if (image == null || scope.SelectedIndex <= 0) return;
            var host=Item<Grid>("Scene");
            var content=Redaction.ContentRect(host.ActualWidth,host.ActualHeight,image.PixelWidth,image.PixelHeight);
            if (content.IsEmpty) return;
            var box=Region;
            Canvas.SetLeft(border,content.X+box.X*content.Width);
            Canvas.SetTop(border,content.Y+box.Y*content.Height);
            border.Width=box.Width*content.Width;
            border.Height=box.Height*content.Height;
        }

        private void InvalidateProgress()
        {
            Button("Next").IsEnabled = Button("Previous").IsEnabled = Index.Matches>1;
            Label("Count").Text = Index.Matches + T(Index.Matches == 1 ? " matching frame" : " matching frames"," 帧匹配") +
                (Index.Count<Index.Matches ? T(" in ","，合并为 ") + Index.Count + T(Index.Count==1 ? " group" : " groups"," 组") : "");
            for (int i=0;i<ticks.Length;++i)
            {
                bool matched=Index.Row(i)>=0, failed=Index.Failed(i);
                ticks[i].Height = i==selected ? 18 : matched ? 10 : failed ? 7 : 4;
                ticks[i].SetResourceReference(Border.BackgroundProperty,
                    i==selected ? "Accent" : matched ? "AccentBorder" : failed ? "DangerText" : i<Index.Done ? "Dim" : "Edge");
                var cell=(Grid)ticks[i].Parent;
                cell.Cursor = matched ? Cursors.Hand : Cursors.Arrow;
                cell.ToolTip = stamps[i] + "   " + (matched ? T("Preview match","预览匹配画面") :
                    failed ? T("Unreadable frame","无法读取此帧") :
                    i<Index.Done ? T("No match","无匹配文字") : T("Not scanned","未扫描"));
            }
            if (pending != null && !pending.IsCancellationRequested)
                Label("Status").Text=T("Reading on this PC  ","本机识别中  ") + Index.Done + " / " + stamps.Length;
        }

        private void Refresh()
        {
            var action = Button("Scan");
            bool available = tags.Length > 0;
            bool busy = pending != null;
            bool canceled = busy && pending.IsCancellationRequested;
            var label = busy ? T("Stop","停止") : Index.Done > 0 ? T("Scan again","重新扫描") :
                T("Scan ","扫描 ") + stamps.Length + T(stamps.Length==1 ? " frame" : " frames"," 帧");
            action.Content = label;
            action.IsEnabled = available && !canceled;
            AutomationProperties.SetName(action,label);
            action.Style = UI.Style(busy ? "Stop" : selected<0 ? "Primary" : "Control");
            Glyph.Set(action,busy ? "stop" : "scan");
            UI.Visible(Label("Empty"),Index.Count==0);
            Label("Empty").Text = !available ? T("Add an OCR language in Windows language settings, then reopen search.",
                    "请在 Windows 语言设置里添加文字识别功能，再重新打开逐帧搜字。") :
                busy ? T("Matches appear here as each frame is read.","扫描结果会逐帧显示在这里。") :
                Index.Done==0 ? T("Choose the language in the image. Type a word and press Enter, or scan all text.",
                    "选好画面中的文字语言。输入关键词按 Enter 查找，也可直接扫描全部文字。") :
                Index.Errors==Index.Done ? T("Could not read any scanned frame. Check the language or choose a larger area.",
                    "无法读取已扫描的帧。请检查识别语言或扩大选区。") :
                Index.Query.Length>0 ? T("No match. Try a shorter word or clear the filter.","没有匹配的文字。请试试更短的关键词，或清除筛选。") :
                    T("No readable text. Check the language or try a smaller area.","没有识别到文字。请检查语言或缩小识别范围。");
            UI.Visible(Label("Hint"),selected<0);
            Label("Hint").Text = T("Select a result to check the words against the image.","选中一条结果，可对照画面核对文字。");
            Label("Status").Text = canceled ? T("Stopping…","正在停止…") :
                !available ? T("No OCR language installed.","未安装识别语言。") :
                Index.Done==0 && !stopped ? T("Windows OCR runs locally. Closing this view clears the text.",
                    "使用 Windows 本机识别，关闭窗口即清除识别结果。") :
                (stopped ? T("Stopped  ","已停止  ") : T("Scanned  ","已扫描  ")) + Index.Done + " / " + stamps.Length +
                (Index.Errors==0 ? T("    Check the text before copying.","    复制前请校对文字。") :
                    T("    Unreadable frames  ","    无法读取 ") + Index.Errors + T(". Check the language or area."," 帧，请检查语言或选区。"));
            Button("Keep").IsEnabled = Button("Copy").IsEnabled = selected>=0;
            InvalidateProgress();
        }

        private void Accept()
        {
            if (closed || selected<0 || Index.Row(selected)<0) return;
            Accepted=selected;
            Box.DialogResult=true;
        }

        private void Copy()
        {
            if (closed || selected<0) return;
            try
            {
                CopyText(result.SelectionLength==0 ? result.Text : result.SelectedText);
                Label("Status").Text=T("Text copied.","已复制文字。");
            }
            catch (Exception) { Label("Status").Text=T("Check the clipboard and try again.","无法复制，请检查剪贴板后重试。"); }
        }

        private void Press(object sender,KeyEventArgs e)
        {
            var mods=Keyboard.Modifiers;
            if (composing || e.Key==Key.ImeProcessed || languages.IsDropDownOpen || scope.IsDropDownOpen) return;
            if (e.Key==Key.Escape) Box.Close();
            else if (mods==ModifierKeys.Control && e.Key==Key.F) { query.Focus(); query.SelectAll(); }
            else if (mods==(ModifierKeys.Control|ModifierKeys.Shift) && e.Key==Key.C) Copy();
            else if (e.Key==Key.F3 && (mods==ModifierKeys.None || mods==ModifierKeys.Shift))
                MoveTo(Index.Step(selected,mods==ModifierKeys.Shift ? -1 : 1));
            else if (mods==ModifierKeys.None && e.Key==Key.Enter && (query.IsKeyboardFocused || rows.IsKeyboardFocusWithin))
            {
                if (!e.IsRepeat)
                {
                    if (query.IsKeyboardFocused && Index.Done==0 && pending==null) ToggleScan();
                    else Accept();
                }
            }
            else if (query.IsKeyboardFocused && mods==ModifierKeys.None && (e.Key==Key.Up || e.Key==Key.Down))
            {
                if (Index.Count>0) rows.SelectedIndex=(rows.SelectedIndex+Index.Count+(e.Key==Key.Up ? -1 : 1))%Index.Count;
            }
            else return;
            e.Handled=true;
        }

        public void Dispose()
        {
            if (closed) return;
            closed=true;
            if (pending!=null) pending.Cancel();
            render=null;
            preview.Source=null;
            Array.Clear(thumbs,0,thumbs.Length);
            query.Clear();
            result.Clear();
            rows.Items.Clear();
            Index.Clear();
            Index.Filter("");
        }
    }
}
