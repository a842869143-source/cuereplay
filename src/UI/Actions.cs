using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void ClearWithCheck()
        {
            if (ConfirmBoardChange(T("Clear this replay?", "清空当前复盘？"), T("Clear board", "确认清空"))) Clear();
        }

        private void LoadExample()
        {
            if (CanImportMaterial && ConfirmBoardChange(T("Load the practice flight?", "载入飞行示例？"),
                T("Load example","载入示例"))) Demo();
        }

        private void SetupActions()
        {
            On("Commands", ShowActions);
            On("Paste", PasteMaterial);
            On("PlayFrames", PlayFrames);
            On("WordSearch", SearchWords);
            On("Steps", OpenSteps);
            On("Gif", ExportGif);
            Main.PreviewKeyDown += delegate(object o, KeyEventArgs e)
            {
                if (dialog || done || e.Handled) return;
                if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && !focus && CanImportMaterial && !board.Empty)
                {
                    if (e.Key == Key.F) { e.Handled=true; if (!e.IsRepeat) SearchWords(); }
                    else if (e.Key == Key.B) { e.Handled=true; if (!e.IsRepeat) OpenSteps(); }
                    return;
                }
                if (Keyboard.Modifiers != ModifierKeys.Control) return;
                if (e.Key == Key.K) { e.Handled = true; if (!e.IsRepeat) ShowActions(); return; }
                if (focus || e.IsRepeat || !CanImportMaterial) return;
                if (e.Key == Key.O) { e.Handled = true; Import(); }
                else if (e.Key == Key.B && !board.Empty) { e.Handled = true; Bookmark(board.Selected); }
                else if (e.Key == Key.G && board.Frames.Length >= 2) { e.Handled = true; ExportGif(); }
                else if (e.Key == Key.S && !board.Empty) { e.Handled = true; SaveCard(); }
                else if (e.Key == Key.D && board.Picks.Length > 1) { e.Handled = true; Inspect(false); }
                else if (e.Key == Key.R && !board.Empty) { e.Handled = true; Inspect(true); }
                else if (e.Key == Key.F && board.Frames.Length > 3) { e.Handled = true; BeginFind(); }
            };
        }

        private List<BoardAction> Commands()
        {
            var actions = new List<BoardAction>();
            bool idle = CanImportMaterial;
            bool has = idle && !board.Empty;
            var pinned = caption;
            bool armed = timing.Armed;
            if (focus) actions.Add(new BoardAction("back","Back to editing","返回编辑","Esc","exit clean view 退出专注",ReturnToEdit));
            if (capture != null)
                actions.Add(new BoardAction("stop","Freeze now","定格",CanFreeze() ? prefs.Chord(1) : "","stop 停止采样",() => Freeze(true)));
            if (has && board.Picks.Length > 1)
            {
                actions.Add(new BoardAction("split","Compare frames","对比画面","Ctrl+D","split blend 分屏 叠影 比较",() => Inspect(false)));
                actions.Add(new BoardAction("diff","Highlight differences","高亮差异","","diff changes 变化 找不同 对比",() => Inspect(false,true)));
                actions.Add(new BoardAction("animation","Export animated GIF","导出 GIF 动图","Ctrl+G","clip loop animation 选段 动画",ExportGif));
            }
            if (has)
            {
                actions.Add(new BoardAction("text","Read text in a frame","框选读字","Ctrl+R","ocr copy 文字识别 提取文字 复制文字",() => Inspect(true)));
                actions.Add(new BoardAction("wordSearch","Find text across frames","逐帧搜字","Ctrl+Shift+F","search subtitle ocr subtitles 字幕 搜索 查找 文字",SearchWords));
                actions.Add(new BoardAction("bookmark","Bookmark frame","收藏当前帧","Ctrl+B","save step mark collect 书签 标记 加入步骤",() => Bookmark(board.Selected)));
                actions.Add(new BoardAction("steps","Open step guide","整理步骤单","Ctrl+Shift+B","steps notes bookmark export html record list pin reference 长图 书签 导出网页 步骤 说明 置顶小窗",OpenSteps));
                actions.Add(new BoardAction("annotate","Mark & export","标注与导出","Ctrl+S","png save arrow copy image 箭头 保存图片 复制图片 序号 单帧",SaveCard));
            }
            if (idle)
            {
                actions.Add(new BoardAction("folder","Open a video, images or a saved guide","打开视频、截图或步骤单","Ctrl+O","file import mp4 png jpg html reopen steps 导入 文件 录像 网页 恢复步骤",Import));
                actions.Add(new BoardAction("paste","Paste screenshot or files","粘贴截图或文件","Ctrl+V","clipboard image 剪贴板 图片",PasteMaterial));
                actions.Add(new BoardAction("record","Choose a window","选取窗口","","record capture 录制 选择 采样",PickWindow));
            }
            if (has)
            {
                if (board.Frames.Length > 3)
                {
                    actions.Add(new BoardAction("play","Play sampled frames","回放采样画面","","loop playback animation speed 循环 播放 逐帧",PlayFrames));
                    actions.Add(new BoardAction("activity","Jump to biggest change","跳到最大变化","","peak replay 回放 跳转 峰值",()=>PlayFrames(true)));
                    actions.Add(new BoardAction("scan",finding ? "Cancel selection" : "Find a change",
                        finding ? "取消框选" : "框选找变化","Ctrl+F","area flash search 查找变化 闪现",BeginFind));
                    if (CanRestorePicks && !finding)
                        actions.Add(new BoardAction("undo","Restore previous frames","恢复原选帧","","undo picks 区域 撤销选帧",ToggleArea));
                    if (options != null && options.Length > 1 && !masking && !finding)
                        actions.Add(new BoardAction("cycle","Next change","换一个变化","","flash next 下一处 闪现",NextArea));
                }
                actions.Add(new BoardAction("mask",masking ? "Finish masking" : "Mask private areas",masking ? "完成遮挡" : "遮挡隐私",
                    "","cover redact 隐藏 打码",() => { finding = false; masking = !masking; RefreshMarks(); }));
                if (cover.Count > 0) actions.Add(new BoardAction("undo","Undo last mask","撤销遮挡","","mask 恢复",() => { cover.Undo(); PaintFrames(); }));
                actions.Add(new BoardAction("expand","Clean view","专注复盘","","expand fullscreen 全屏 放大",() => Present(-1)));
                actions.Add(new BoardAction("copy","Copy question for Skydive","复制给 Skydive","","ask prompt 提问",() => Ask(false)));
                if (prefs.Chinese) actions.Add(new BoardAction("copy","Copy English prompt","复制英文提问，中文回答","","Skydive",() => Ask(true)));
            }
            actions.Add(new BoardAction("bar","Show voice bar","打开悬浮朗读条",shortcuts != null && shortcuts.Has(0) ? prefs.Chord(0) : "",
                "voice reply speech 语音 回答",() => ShowBar(true)));
            if (!string.IsNullOrWhiteSpace(answer.Text))
            {
                bool stop = timing.Waiting || reader.Speaking;
                actions.Add(new BoardAction(stop ? "stop" : "say",stop ? "Stop or cancel speech" : "Read the reply",
                    stop ? "停止或取消朗读" : "朗读回答","","voice speech 听提示 语音",stop ? (Action)StopVoice : Speak));
                actions.Add(new BoardAction("pin",pinned == null ? "Pin reply for 30 seconds" : "Unpin reply",
                    pinned == null ? "置顶回答 30 秒" : "取消置顶","","caption 字幕",
                    () => { if (pinned == caption) TogglePin(); }));
            }
            actions.Add(new BoardAction("clock",armed ? "Cancel reminder" : "Start a reminder",armed ? "取消提醒" : "开始提醒",
                "","timer 计时 倒计时",() => { if (armed == timing.Armed) ToggleTimer(); }));
            actions.Add(new BoardAction("settings","Voice, reminders & shortcuts","语音、提醒和快捷键","","settings hotkeys 设置 偏好",ShowSettings));
            actions.Add(new BoardAction(prefs.LightTheme ? "moon" : "sun",prefs.LightTheme ? "Use dark theme" : "Use light theme",
                prefs.LightTheme ? "切换到深色" : "切换到浅色","","theme appearance light dark 主题 外观 日间 夜间",SwitchTheme));
            if (idle) actions.Add(new BoardAction("image","Load practice flight","载入飞行示例","","demo 练习 样例",LoadExample));
            actions.Add(new BoardAction("help","How to use CueReplay","使用方法","F1","guide help 教程 帮助",ShowGuide));
            return actions;
        }

        private void ShowActions()
        {
            if (dialog || done || intake != null) return;
            HidePreview();
            var original = board;
            var chooser = new ActionPicker(prefs, Commands());
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) chooser.Box.Owner = Main;
            if (Modal(chooser.Box) && !done && board == original && chooser.Chosen != null)
                chooser.Chosen.Invoke();
        }
    }

    internal sealed class BoardAction
    {
        internal readonly string Icon, English, Chinese, Keys;
        internal readonly Action Invoke;
        private readonly string searchable;
        internal BoardAction(string icon, string english, string chinese, string keys, string aliases, Action run)
        {
            Icon=icon; English=english; Chinese=chinese; Keys=keys; Invoke=run;
            searchable=english+" "+chinese+" "+aliases+" "+keys;
        }

        internal static BoardAction[] Find(IEnumerable<BoardAction> items, string filter)
        {
            string[] terms = filter.Split(new[]{' ','\t','　','+'},StringSplitOptions.RemoveEmptyEntries);
            if (terms.Length > 0 && string.Equals(terms[0],"Ctrl",StringComparison.OrdinalIgnoreCase))
                return items.Where(item => item.Keys.StartsWith(string.Join("+",terms),StringComparison.OrdinalIgnoreCase)).ToArray();
            return items.Where(item => terms.All(word => item.searchable.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0))
                .OrderByDescending(item => item.English.StartsWith(filter,StringComparison.OrdinalIgnoreCase)
                    || item.Chinese.StartsWith(filter,StringComparison.OrdinalIgnoreCase)).ToArray();
        }
    }

    // A local, ephemeral list of available UI actions. Never evaluates a query as code.
    internal sealed class ActionPicker
    {
        internal readonly Window Box;
        internal readonly TextBox Query;
        internal readonly ListBox List;
        internal BoardAction Chosen { get; private set; }
        private readonly Preferences prefs;
        private readonly List<BoardAction> actions;
        private readonly TextBlock empty, prompt, count;
        private bool composing;

        internal ActionPicker(Preferences prefs, List<BoardAction> actions)
        {
            this.prefs = prefs;
            this.actions = actions;
            var shell = new DockPanel { Background = UI.Brush("Paper") };
            string title = prefs.Text("Find an action","查找操作");
            Box = new Window { Title="CueReplay  ·  "+title, Width=564, Height=468, MinWidth=400, MinHeight=290,
                WindowStartupLocation=WindowStartupLocation.CenterOwner, ShowInTaskbar=false, Content=shell, Icon=UI.Logo() };
            Box.SourceInitialized += delegate { Appearance.Caption(Box,prefs.LightTheme); };
            UI.Fit(Box);
            var header = new Grid { Margin=new Thickness(14,14,14,8) };
            Query = new TextBox { Style=UI.Style("Note"), MaxLength=64, Height=46,
                Padding=new Thickness(42,7,12,7), FontSize=16, TextWrapping=TextWrapping.NoWrap,
                VerticalScrollBarVisibility=ScrollBarVisibility.Disabled };
            AutomationProperties.SetName(Query,title);
            header.Children.Add(Query);
            var glass = Symbol("search",UI.Brush("Dim"));
            glass.HorizontalAlignment = HorizontalAlignment.Left;
            glass.Margin = new Thickness(15,0,0,0);
            header.Children.Add(glass);
            prompt = new TextBlock { Text=prefs.Text("Search for a tool or shortcut","查找功能或快捷键"),
                FontSize=15, Foreground=UI.Brush("Dim"), Margin=new Thickness(44,0,8,0),
                VerticalAlignment=VerticalAlignment.Center, IsHitTestVisible=false };
            header.Children.Add(prompt);
            DockPanel.SetDock(header,Dock.Top);
            shell.Children.Add(header);
            var footer = new DockPanel { Margin=new Thickness(19,10,19,11) };
            count = new TextBlock { FontSize=12,Foreground=UI.Brush("Muted") };
            AutomationProperties.SetLiveSetting(count,AutomationLiveSetting.Polite);
            DockPanel.SetDock(count,Dock.Right);
            footer.Children.Add(count);
            footer.Children.Add(new TextBlock { Text=prefs.Text("↑ ↓  Choose       Enter  Run       Esc  Back",
                "↑ ↓  选择       Enter  执行       Esc  返回"), FontSize=12, Foreground=UI.Brush("Dim") });
            var band = new Border { Child=footer, Background=UI.Brush("Chrome"),BorderBrush=UI.Brush("Rule"),BorderThickness=new Thickness(0,1,0,0) };
            DockPanel.SetDock(band,Dock.Bottom);
            shell.Children.Add(band);
            List = new ListBox { Background=Brushes.Transparent, Margin=new Thickness(12,0,9,8),
                HorizontalContentAlignment=HorizontalAlignment.Stretch };
            ScrollViewer.SetHorizontalScrollBarVisibility(List,ScrollBarVisibility.Disabled);
            AutomationProperties.SetName(List,prefs.Text("Available actions","可用操作"));
            var area = new Grid();
            area.Children.Add(List);
            empty = new TextBlock { Text=prefs.Text("No match. Try “open”, “OCR” or “settings”.",
                "没有匹配的操作。试试「打开」「OCR」或「设置」。"), TextWrapping=TextWrapping.Wrap,
                FontSize=14, Margin=new Thickness(20), Foreground=UI.Brush("Dim"),
                VerticalAlignment=VerticalAlignment.Center, HorizontalAlignment=HorizontalAlignment.Center };
            area.Children.Add(empty);
            shell.Children.Add(area);
            Box.Loaded += delegate { Query.Focus(); };
            Query.TextChanged += delegate { Filter(); };
            TextCompositionManager.AddPreviewTextInputStartHandler(Query, (o,e) => composing = e.TextComposition.CompositionText.Length > 0);
            Query.PreviewTextInput += delegate { composing = false; };
            Query.LostKeyboardFocus += delegate { composing = false; };
            Box.PreviewKeyDown += KeyPress;
            Filter();
        }

        private static Viewbox Symbol(string icon, Brush stroke)
        {
            var grid = new Canvas {Width=24,Height=24};
            grid.Children.Add(new System.Windows.Shapes.Path { Data=Glyph.Path(icon), Stroke=stroke,StrokeThickness=1.8,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round });
            return new Viewbox { Width=18, Height=18, Child=grid, IsHitTestVisible=false, UseLayoutRounding=false };
        }

        private ListBoxItem Entry(BoardAction item)
        {
            string title = prefs.Text(item.English,item.Chinese);
            var line = new DockPanel { Height=27,LastChildFill=true, Background=Brushes.Transparent };
            var icon = Symbol(item.Icon,UI.Brush("Muted"));
            icon.Margin = new Thickness(3,0,13,0);
            line.Children.Add(icon);
            if (item.Keys != "")
            {
                var label = new Border { Background=UI.Brush("Raised"), Padding=new Thickness(7,2,7,3),
                    VerticalAlignment=VerticalAlignment.Center, CornerRadius=new CornerRadius(5), Margin=new Thickness(8,0,0,0),
                    Child=new TextBlock { Text=item.Keys.Replace("+"," + "),FontSize=12,Foreground=UI.Brush("Muted") } };
                DockPanel.SetDock(label,Dock.Right);
                line.Children.Add(label);
            }
            line.Children.Add(new TextBlock { Text=title, FontSize=14, VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis });
            var row = new ListBoxItem { Content=line, Tag=item, Cursor=Cursors.Hand, Margin=new Thickness(1,1,4,1) };
            AutomationProperties.SetName(row,title);
            AutomationProperties.SetAcceleratorKey(row,item.Keys);
            row.PreviewMouseLeftButtonDown += delegate(object o,MouseButtonEventArgs e)
            {
                e.Handled=true;
                List.SelectedItem=row;
                Run();
            };
            return row;
        }

        private void Filter()
        {
            var found = BoardAction.Find(actions,Query.Text.Trim());
            List.Items.Clear();
            foreach (var item in found) List.Items.Add(Entry(item));
            if (found.Length > 0) { List.SelectedIndex=0; List.ScrollIntoView(List.SelectedItem); }
            count.Text = found.Length + prefs.Text(found.Length==1 ? " action" : " actions"," 项操作");
            UI.Visible(empty,found.Length == 0);
            UI.Visible(prompt,Query.Text.Length == 0);
        }

        private void Run()
        {
            var choice = List.SelectedItem as ListBoxItem;
            if (choice == null) return;
            Chosen=(BoardAction)choice.Tag;
            Box.DialogResult=true;
        }

        private void KeyPress(object sender, KeyEventArgs e)
        {
            if (composing || e.Key==Key.ImeProcessed) return;
            if (e.Key==Key.Escape) { if (!e.IsRepeat) Box.Close(); }
            else if (e.Key==Key.Enter) { if (!e.IsRepeat) Run(); }
            else if (e.Key==Key.Up || e.Key==Key.Down)
            {
                int n=List.Items.Count;
                if (n>0)
                {
                    List.SelectedIndex=(List.SelectedIndex + n + (e.Key==Key.Up ? -1 : 1)) % n;
                    List.ScrollIntoView(List.SelectedItem);
                }
            }
            else return;
            e.Handled = true;
        }
    }
}
