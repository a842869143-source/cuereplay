using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace CueReplay
{
    internal sealed partial class StepWindow
    {
        internal readonly Window Box = UI.Load<Window>("StepWindow.xaml");
        internal readonly StepBook Book;
        internal int Jump = -1;
        internal bool Preview { get; private set; }
        internal Action<DataObject> SendImage = data => Clipboard.SetDataObject(data,true);
        internal Action<string> SendText = text => Clipboard.SetText(text);
        private readonly Board board;
        private readonly Redaction cover;
        private readonly Preferences prefs;
        private readonly Func<bool> alive;
        private readonly ListBox list;
        private readonly TextBox title, note;
        private readonly List<TextBlock> snippets = new List<TextBlock>();
        private readonly List<Tuple<StepBook.Entry,int>> removed = new List<Tuple<StepBook.Entry,int>>();
        private bool rebuilding, closed;
        private CancellationTokenSource saving;
        private T Find<T>(string name) where T:class { return (T)Box.FindName(name); }
        private TextBlock Label(string name) { return Find<TextBlock>(name); }
        private Button Btn(string name) { return Find<Button>(name); }
        private string T(string en,string zh) { return prefs.Text(en,zh); }
        private int At { get { return list.SelectedIndex; } }
        private bool Current { get { return !closed && alive(); } }

        internal StepWindow(Preferences settings, Board source, Redaction masks, StepBook existing, int frame, Func<bool> current)
        {
            prefs = settings;
            board = source;
            cover = masks;
            alive = current;
            Preview = existing.Count == 0 && string.IsNullOrWhiteSpace(existing.Title);
            Book = Preview ? new StepBook() : existing;
            if (Preview) Book.AddPicks(board);
            UI.Fit(Box);
            Box.Title = "CueReplay  ·  " + (Label("Heading").Text=T("Step guide","步骤单"));
            Box.SourceInitialized += delegate { Appearance.Caption(Box, prefs.LightTheme); };
            Box.PreviewKeyDown += Keys;
            Box.Closed += delegate {
                closed = true;
                CloseReference(true);
                ResetPicker();
                if (saving != null) saving.Cancel();
                rebuilding = true;
                Find<Image>("Photo").Source = null;
                list.Items.Clear();
                snippets.Clear();
                removed.Clear();
                title.IsUndoEnabled = note.IsUndoEnabled = false;
                title.Clear();
                note.Clear();
            };

            list = Find<ListBox>("List");
            title = Find<TextBox>("TitleText");
            note = Find<TextBox>("Note");
            title.MaxLength = StepBook.TitleLimit;
            note.MaxLength = StepBook.NoteLimit;
            title.Text = Book.Title;
            Label("TitlePrompt").Text=T("Guide title (optional)","给步骤单起个名字（可选）");
            Label("NotePrompt").Text=T("What should someone notice here?","写下这一步要留意的细节");
            Label("Empty").Text=T("Choose frames to start a guide.","从左侧挑选画面，组成新的步骤单。");
            AutomationProperties.SetName(list,T("Steps in export order","导出顺序"));
            AutomationProperties.SetName(title,Label("TitlePrompt").Text);
            AutomationProperties.SetName(note,T("Step note","步骤说明"));
            Bind("Back","back",T("Back","返回"),"Esc",() => { if (picking) EndPicker(false); else Box.Close(); });
            Bind("Go","panel",T("Show on board","定位到此帧"),"Ctrl+Enter",Go);
            Bind("PinSteps","pin",T("Pin","置顶"),"Ctrl+P",ShowReference);
            Btn("PinSteps").ToolTip=T("Keep a small step viewer above other windows","用小窗置顶查看步骤")+"   Ctrl+P";
            BindPicker();
            Bind("Add","bookmark",T("Add displayed frames","加入板上画面"),"",Add);
            Bind("Up","stepUp",T("Move up","上移"),"Alt+↑",() => Move(-1),true);
            Bind("Down","stepDown",T("Move down","下移"),"Alt+↓",() => Move(1),true);
            Bind("Remove","clear",T("Remove step","移除这一步"),"Del",Remove,true);
            Bind("Restore","undo",T("Restore removed step","恢复上次移除的步骤"),"",Restore,true);
            Bind("Prev","left",T("Previous step","上一步"),"PageUp",() => Select(At-1),true);
            Bind("Next","right",T("Next step","下一步"),"PageDown",() => Select(At+1),true);
            Bind("CopyText","copy",T("Copy notes","复制文字"),"",() => Copy(false));
            Bind("CopyImage","image",T("Copy as image","复制长图"),"",() => Copy(true));
            Bind("Save","export",T("Save HTML…","保存网页…"),"Ctrl+S",Save);
            Btn("Save").ToolTip=T("Save one offline HTML file with only the listed frames and notes.",
                "只将列表里的画面和说明存为一个离线 HTML 文件。")+"   Ctrl+S";
            list.SelectionChanged += delegate { if (!rebuilding) Draw(); };
            note.TextChanged += delegate {
                if (rebuilding || At < 0) return;
                Book[At].Note = note.Text;
                Caption(At);
                Changed();
            };
            title.TextChanged += delegate {
                if (rebuilding) return;
                Book.Title = title.Text;
                Changed();
            };
            Rebuild(Math.Max(0,Book.Find(frame)));
            Hint(DefaultHint());
        }

        private void Bind(string id, string glyph, string name, string shortcut, Action run, bool icon=false)
        {
            var b = Btn(id);
            Glyph.Set(b,glyph);
            if (!icon) b.Content = name;
            AutomationProperties.SetName(b,name);
            b.ToolTip = name+(shortcut.Length>0 ? "   "+shortcut : "");
            if (shortcut.Length>0) AutomationProperties.SetAcceleratorKey(b,shortcut);
            b.Click += delegate { if (Current && saving==null && b.IsEnabled) run(); else if (id=="Back") Box.Close(); };
        }

        private void Hint(string value)
        {
            Label("Status").Text = value;
            Label("Status").ToolTip = value;
        }

        private string DefaultHint()
        {
            return Preview ? T("Preview of the board. Edit or keep these steps to collect them.",
                "正在预览所选画面。编辑或点「保留」就能收进步骤单。") :
                T("Only the listed frames and notes are included. Check masks before sharing.",
                  "仅导出列表内的画面和说明。分享前请逐帧检查遮挡。");
        }

        private void Changed()
        {
            Preview = false;
            Refresh();
            Hint(DefaultHint());
        }

        private void Add()
        {
            if (!Preview)
            {
                int before = Book.Count;
                var fresh = board.Picks.Where(n=>Book.Find(n)<0).ToArray();
                if (before + fresh.Length > StepBook.Limit)
                {
                    Hint(T("Up to 12 steps. Remove a step to make room.","最多 12 步，请先移除部分步骤。"));
                    return;
                }
                foreach (int n in fresh) AddFrame(n);
                Rebuild(Math.Min(before,Book.Count-1));
            }
            Changed();
            Hint(T("Kept on this board. Save an HTML copy to keep the guide after closing.",
                "已加入本次复盘。要在关闭后保留步骤单，请保存网页。"));
        }

        private void AddFrame(int frame)
        {
            var erased = removed.FirstOrDefault(record=>record.Item1.Index==frame);
            if (erased == null) Book.Add(frame,board.Frames.Length);
            else if (Book.Restore(erased.Item1,Book.Count)) removed.Remove(erased);
        }

        private void Select(int at)
        {
            if (at < 0 || at >= Book.Count) return;
            list.SelectedIndex = at;
            list.ScrollIntoView(list.SelectedItem);
        }

        private void Go()
        {
            if (At < 0) return;
            Jump = Book[At].Index;
            Box.Close();
        }

        private void Move(int by)
        {
            int to = At+by;
            if (Book.Move(At,to)) { Rebuild(to); Changed(); }
        }

        private void Remove()
        {
            if (At < 0) return;
            int at = At;
            removed.Add(Tuple.Create(Book.Remove(at),at));
            Rebuild(Math.Min(at,Book.Count-1));
            Changed();
            Hint(T("Step removed. Use the undo arrow to put it back.","已移除这一步。点下方的撤销按钮可恢复。"));
        }

        private void Restore()
        {
            if (removed.Count == 0) return;
            var last = removed.Last();
            if (Book.Restore(last.Item1,last.Item2))
            {
                removed.RemoveAt(removed.Count-1);
                Rebuild(Book.Find(last.Item1.Index));
                Changed();
            }
        }

        private void Caption(int at)
        {
            var entry = Book[at];
            string snippet = string.IsNullOrWhiteSpace(entry.Note)
                ? T("Frame ","第 ") + (entry.Index+1) + T(""," 帧") : entry.Note.Trim().Replace('\r',' ').Replace('\n',' ');
            snippets[at].Text = snippet;
            AutomationProperties.SetName((ListBoxItem)list.Items[at],(at+1) + ". " + board.Stamp(entry.Index) + "  " + snippet);
        }

        private void Rebuild(int at)
        {
            rebuilding = true;
            snippets.Clear();
            list.Items.Clear();
            for (int i=0;i<Book.Count;i++)
            {
                var entry = Book[i];
                var row = new DockPanel();
                var image = new Image {
                    Source = cover.Render(board.Frames[entry.Index],154),
                    Width = 74, Height = 50, Stretch=Stretch.Uniform, VerticalAlignment=VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
                var mat = new Border { Background = UI.Brush("Stage"),Child=image,CornerRadius=new CornerRadius(4),
                    Margin=new Thickness(0,0,12,0),VerticalAlignment=VerticalAlignment.Center };
                row.Children.Add(mat);
                var text = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
                var line = new StackPanel { Orientation = Orientation.Horizontal };
                line.Children.Add(new TextBlock { Text=(i+1).ToString("00"), FontSize=13,
                    FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center });
                line.Children.Add(new TextBlock { Text=board.Stamp(entry.Index), FontSize=12.5, Margin=new Thickness(9,0,0,0),
                    Foreground=UI.Brush("Dim"),FontFamily=(FontFamily)Application.Current.FindResource("Numbers"),
                    VerticalAlignment=VerticalAlignment.Center });
                var words = new TextBlock { FontSize=13, Margin=new Thickness(0,5,0,0),TextTrimming=TextTrimming.CharacterEllipsis };
                snippets.Add(words);
                text.Children.Add(line);
                text.Children.Add(words);
                row.Children.Add(text);
                var item = new ListBoxItem { Content=row, Margin=new Thickness(0,0,0,4), HorizontalContentAlignment=HorizontalAlignment.Stretch };
                list.Items.Add(item);
                Caption(i);
            }
            Select(at);
            rebuilding = false;
            Draw();
        }

        private void Draw()
        {
            int at = At;
            var entry = at < 0 ? null : Book[at];
            Find<Image>("Photo").Source = entry==null ? null : cover.Render(board.Frames[entry.Index],1280);
            Label("Number").Text=entry==null ? "" : T("Step ","第 ")+(at+1)+T(""," 步");
            Label("Time").Text=entry==null ? "" : board.Stamp(entry.Index);
            rebuilding = true;
            note.IsUndoEnabled = false;
            note.Text = entry==null ? "" : entry.Note;
            note.IsUndoEnabled = true;
            note.ScrollToHome();
            rebuilding = false;
            Refresh();
            Hint(DefaultHint());
        }

        private void Refresh()
        {
            bool any = At >= 0;
            bool ready = saving == null;
            int extra = board.Picks.Count(n => Book.Find(n)<0);
            Label("Count").Text=Book.Count.ToString("00")+" / "+StepBook.Limit;
            Label("Meter").Text=any ? note.Text.Length+" / "+StepBook.NoteLimit : "";
            UI.Visible(Label("NotePrompt"),any && note.Text.Length==0);
            UI.Visible(Label("TitlePrompt"),title.Text.Length==0);
            UI.Visible(Label("Empty"),!any);
            note.IsEnabled = any;
            Btn("Up").IsEnabled=Btn("Prev").IsEnabled = At>0;
            Btn("Down").IsEnabled=Btn("Next").IsEnabled= any && At<Book.Count-1;
            Btn("Go").IsEnabled=Btn("PinSteps").IsEnabled=any && ready && !picking;
            Btn("Remove").IsEnabled=any;
            Btn("Restore").IsEnabled=removed.Count!=0 && Book.Count<StepBook.Limit;
            bool shortcut=Preview || (extra>0 && extra+Book.Count<=StepBook.Limit);
            bool browse=Preview || (Book.Count<StepBook.Limit && Book.Count<board.Frames.Length);
            UI.Visible(Btn("Add"),shortcut);
            Btn("Add").IsEnabled=shortcut;
            string add = Preview ? T("Keep "+Book.Count,"保留 "+Book.Count+" 步") : T("Add "+extra,"加入 "+extra+" 帧");
            Btn("Add").Content=add;
            string tip=Preview ? T("Keep these displayed frames","将预览画面加入步骤单") : T("Add the other displayed frames","加入复盘板上剩余的画面");
            Btn("Add").ToolTip=tip;
            AutomationProperties.SetName(Btn("Add"),tip);
            Btn("Browse").IsEnabled=browse;
            UI.Visible(Btn("Browse"),browse || !shortcut);
            Btn("Browse").Content=browse ? (shortcut ? T("Pick","选帧") : T("Choose frames…","从全部画面中选帧…")) :
                Book.Count==StepBook.Limit ? T("12 steps added","已满 12 步") : T("All frames added","已加入全部画面");
            title.IsEnabled=Find<Grid>("Editor").IsEnabled=ready && !picking;
            Find<StackPanel>("Share").IsEnabled=any && ready;
        }

        private void Keys(object sender, KeyEventArgs e)
        {
            if (!Current || e.Handled || e.Key==Key.ImeProcessed) return;
            var key=e.Key==Key.System ? e.SystemKey : e.Key;
            var mods=Keyboard.Modifiers;
            if (ReferenceOpen) { ReferenceKey(e); return; }
            if (picking) { PickerKey(e,key,mods); return; }
            if (key==Key.Escape && !e.IsRepeat) { e.Handled=true; Box.Close(); return; }
            if (saving!=null) return;
            bool typing=note.IsKeyboardFocusWithin || title.IsKeyboardFocusWithin;
            if (mods==ModifierKeys.Control && key==Key.S) { if (!e.IsRepeat) Save(); }
            else if (mods==ModifierKeys.Control && key==Key.P) { if (At>=0 && !e.IsRepeat) ShowReference(); }
            else if (mods==ModifierKeys.Control && key==Key.I) { if (Btn("Browse").IsEnabled && !e.IsRepeat) BeginPicker(); }
            else if (mods==ModifierKeys.Control && key==Key.Enter) { if (!e.IsRepeat) Go(); }
            else if (mods==ModifierKeys.Alt && (key==Key.Up || key==Key.Down)) Move(key==Key.Up?-1:1);
            else if (mods==ModifierKeys.None && (key==Key.PageDown || key==Key.PageUp)) Select(At+(key==Key.PageUp?-1:1));
            else if (!typing && mods==ModifierKeys.None && key==Key.Delete) { if (!e.IsRepeat) Remove(); }
            else if (!typing && mods==ModifierKeys.Control && key==Key.Z) Restore();
            else return;
            e.Handled=true;
        }

        private StepDocument Document(bool images)
        {
            return new StepDocument(Book,board,cover,prefs.Chinese,images);
        }

        private void Copy(bool pixels)
        {
            if (At<0 || !Current) return;
            try
            {
                var doc=Document(pixels);
                if (pixels)
                {
                    var data=MarkupWindow.CopyData(StepStrip.Render(doc));
                    if (!Current) return;
                    SendImage(data);
                }
                else SendText(doc.Text());
                Hint(pixels ? T("Guide copied as one image.","步骤长图已复制。") :
                    T("Title, times and notes copied as text.","标题、时间与步骤说明已复制。"));
            }
            catch (Exception)
            {
                Hint(T("Could not copy. Try again or save an HTML file.","复制失败。请重试，或保存为网页。"));
            }
        }

        private void Save()
        {
            if (At<0 || saving!=null || !Current) return;
            try
            {
                var picker=new SaveFileDialog {
                    Filter=T("HTML · Preserve detail (PNG)","HTML · 保留细节（PNG）")+"|*.html|"+
                        T("HTML · Smaller file (JPEG)","HTML · 较小文件（JPEG）")+"|*.html",
                    DefaultExt=".html",FileName="CueReplay-Steps-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".html",
                    OverwritePrompt=false,RestoreDirectory=true
                };
                if (picker.ShowDialog(Box)!=true || !Current) return;
                SavePath(picker.FileName,picker.FilterIndex==2);
            }
            catch (Exception) { if (Current) Hint(T("Could not open the file picker.","无法打开保存对话框。")); }
        }

        private async void SavePath(string path,bool compact)
        {
            try { await WriteGuide(path,compact); }
            catch (OperationCanceledException) { }
            catch (PngFile.NameTaken)
            {
                if (Current) Hint(T("Name already used. Pick a new file name.","文件已存在，请换个名字。"));
            }
            catch (Exception)
            {
                if (Current) Hint(T("Could not save. Try a new .html file in a writable folder.",
                    "保存失败。请在可写文件夹选择新的 .html 文件。"));
            }
        }

        internal async Task WriteGuide(string path,bool compact=false)
        {
            if (!Current || At < 0 || saving != null) return;
            if (!string.Equals(Path.GetExtension(path),".html",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            using (var cancel = new CancellationTokenSource())
            {
                saving = cancel;
                try
                {
                    Refresh();
                    Hint(T("Saving the offline guide… Esc cancels.","正在保存离线网页，按 Esc 取消。"));
                    var doc = Document(true);
                    var token = cancel.Token;
                    await Task.Run(() => {
                        PngFile.WriteNew(path,stream=>doc.WriteHtml(stream,token,compact),token);
                    },token);
                    if (Current)
                    {
                        Preview=false;
                        Book.Saved(cover);
                        Hint(T("Saved. View in a browser or reopen in CueReplay to edit.",
                            "已保存。用浏览器查看或打印，也可拖回听招继续编辑。"));
                    }
                }
                finally
                {
                    saving = null;
                    if (Current) Refresh();
                }
            }
        }
    }
}
