using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private Window nestedExport;

        private MarkupWindow CreateCardEditor()
        {
            var original = board;
            int i = original.Selected;
            var still = cover.Render(original.Frames[original.Picks[i]], 1280);
            return new MarkupWindow(prefs, Card(false),
                () => !done && !closingSession && board == original, still, ((char)('A'+i)).ToString(),
                Reader.Plain(answer.Text).Length == 0 ? null : new Func<BitmapSource>(() => Card(true)));
        }

        private void SaveCard()
        {
            if (dialog || done || board.Empty || capture != null) return;
            HidePreview();
            var editor = CreateCardEditor();
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) editor.Box.Owner = Main;
            Modal(editor.Box);
        }

        private void ShowPairExport(BitmapSource image, Window owner)
        {
            if (done || board.Empty || nestedExport != null || activeDialog != owner || !owner.IsVisible) return;
            var original = board;
            var editor = new MarkupWindow(prefs, image, () => !done && !closingSession && original == board && owner.IsVisible);
            editor.Box.Owner = owner;
            nestedExport = editor.Box;
            try { editor.Box.ShowDialog(); }
            finally { nestedExport = null; }
        }
    }

    // The only source pixels are the already-masked card, still or comparison.
    // The editor neither holds the original path nor writes any history to disk.
    internal sealed class MarkupWindow
    {
        internal readonly Window Box = UI.Load<Window>("Markup.xaml");
        internal readonly MarkSurface Surface = new MarkSurface();
        private readonly Preferences prefs;
        private readonly Func<bool> current;
        private readonly MarkSheet full, single;
        private readonly Button[] colors = new Button[MarkSheet.Colors.Length];
        private readonly Button[] tools = new Button[4];
        private readonly CheckBox reply;
        private readonly bool allowReply;
        private bool closed, saving, discard, confirming;
        internal Action<DataObject> SendImage = data => Clipboard.SetDataObject(data,true);

        private TElement Get<TElement>(string name) where TElement : class { return (TElement)Box.FindName(name); }
        private TextBlock Text(string name) { return Get<TextBlock>(name); }
        private Button Btn(string name) { return Get<Button>(name); }
        private string T(string en,string zh) { return prefs.Text(en,zh); }

        private void Bind(string name, string glyph, string label, string shortcut, Action invoke)
        {
            var button = Btn(name);
            if (glyph != null) Glyph.Set(button,glyph);
            if (name != "Undo" && name != "Redo") button.Content = label;
            AutomationProperties.SetName(button, label);
            AutomationProperties.SetAcceleratorKey(button,shortcut);
            button.ToolTip = shortcut == "" ? label : label + "   " + shortcut;
            button.Click += delegate { invoke(); };
        }

        internal MarkupWindow(Preferences prefs, BitmapSource image, Func<bool> current,
                              BitmapSource selected = null, string letter = "", Func<BitmapSource> withReply = null)
        {
            this.prefs = prefs;
            this.current = current;
            Box.Icon = UI.Logo();
            Box.Title = "CueReplay  ·  " + T("Mark & export", "标注与导出");
            Box.SourceInitialized += delegate { Appearance.Caption(Box, prefs.LightTheme); };
            Box.Loaded += delegate { Surface.Focus(); };
            Box.Closed += delegate { closed = true; Surface.Cancel(); };
            Box.PreviewKeyDown += Keys;
            UI.Fit(Box);
            Get<Grid>("Page").Children.Add(Surface);
            Surface.Margin = new Thickness(16,14,16,14);
            Surface.Changed += Refresh;
            AutomationProperties.SetName(Surface, T("Preview. Use arrows to aim and Space to mark.",
                "图片预览。方向键移动光标，空格开始或结束标注。"));
            full = new MarkSheet(image);
            if (selected != null) single = new MarkSheet(selected);
            allowReply = withReply != null;
            reply = Get<CheckBox>("ReplyToggle");
            reply.Content = T("Use reply instead of question", "用回答替换问题");
            reply.Click += delegate
            {
                if (closed || !current() || !allowReply || Surface.Sheet != full) return;
                if (!Finished()) { reply.IsChecked = reply.IsChecked != true; return; }
                full.SetCaption(reply.IsChecked == true ? withReply() : image);
                Surface.InvalidateVisual();
                Refresh();
            };
            UI.Visible(Get<Border>("Formats"), single != null);
            UI.Visible(Text("Pair"), single == null);
            Text("Pair").Text = T("Comparison", "对比图");
            Bind("Full","panel",T("Review card", "复盘图"), "", () => { if (Finished()) Surface.Use(full); });
            Bind("Still","image",T("Frame ", "单帧 ") + letter, "", () => { if (Finished() && single!=null) Surface.Use(single); });
            Bind("Done","back",T("Back", "返回"),"Esc",Box.Close);
            Text("DiscardTitle").Text=T("Discard unsaved marks?", "放弃还没导出的标注？");
            Bind("KeepEditing",null,T("Keep editing","继续编辑"),"Esc",()=>ConfirmDiscard(false));
            Bind("Discard",null,T("Discard marks","放弃标注"),"",()=> { discard=true; Box.Close(); });
            Box.Closing += (sender,args) =>
            {
                if (!Box.IsVisible || discard || !Ready() || Box.Dispatcher.HasShutdownStarted) return;
                if (!full.Unsent && (single==null || !single.Unsent) && !Surface.Drawing && !Surface.MissedCover) return;
                args.Cancel=true;
                ConfirmDiscard(true);
            };
            Bind("Undo","undo",T("Undo", "撤销"),"Ctrl+Z",() => Edit(false));
            Bind("Redo","redo",T("Redo", "重做"),"Ctrl+Y",() => Edit(true));
            Bind("Save","export",T("Save PNG…", "保存 PNG…"),"Ctrl+S",() => Output(false));
            Bind("CopyImage","copy",T("Copy image", "复制图片"),"Ctrl+C",() => Output(true));

            string[] icons = { "arrow", "rect", "step", "mask" };
            string[] labels = { T("Arrow","箭头"),T("Box","矩形"),T("Number","序号"),T("Cover","遮盖") };
            for (int i=0; i<tools.Length; ++i)
            {
                int n = i;
                var button = tools[i] = UI.Button(labels[i], "Plain", () => { if (Finished()) Surface.Choose((MarkKind)n,Surface.ColorIndex); });
                button.Margin = new Thickness(0,0,3,0);
                button.Padding = new Thickness(10,5,10,5);
                button.ToolTip = labels[i] + "   " + (i+1);
                AutomationProperties.SetName(button,labels[i]);
                AutomationProperties.SetAcceleratorKey(button,(i+1).ToString());
                Glyph.Set(button,icons[i]);
                Get<StackPanel>("Toolbox").Children.Add(button);
            }
            string[] names = {T("Amber","琥珀"), T("Aqua","青蓝"), T("Coral","珊瑚")};
            for (int i=0; i<colors.Length; ++i)
            {
                int n = i;
                var button = colors[i] = UI.Button("", "Plain", () => { if (Finished()) Surface.Choose(Surface.Tool,n); });
                button.Padding = new Thickness(7,5,7,5);
                button.Margin = new Thickness(1,0,1,0);
                button.ToolTip = names[i];
                AutomationProperties.SetName(button,names[i]);
                button.Content = new Ellipse { Width=16, Height=16, Fill = new SolidColorBrush(MarkSheet.Colors[i]),
                    Stroke = new SolidColorBrush(Color.FromArgb(90,20,28,40)), StrokeThickness=1 };
                Get<StackPanel>("Swatches").Children.Add(button);
            }
            Surface.Use(full);
        }

        private void ConfirmDiscard(bool value)
        {
            confirming=value;
            Get<Grid>("Layout").IsEnabled=!value;
            UI.Visible(Get<Grid>("DiscardPanel"),value);
            if (value)
            {
                string where = single==null ? T("The comparison","对比图") :
                    full.Unsent && single.Unsent ? T("Both images","两张图") :
                    single.Unsent ? T("The single frame","单帧") : full.Unsent ? T("The review card","复盘图") : T("This image","当前图");
                Text("DiscardHint").Text=where + T(" will lose any unfinished or unsaved marks. Copy or save each edited image before leaving. The original frames stay on the board.",
                    "还有未导出或未完成的标注。请分别复制或保存想留下的图片。退出不会改动复盘板上的原画面。");
                Btn("KeepEditing").Focus();
            }
            else Surface.Focus();
        }

        private void Edit(bool redo)
        {
            if (Surface.Drawing || Surface.MissedCover) Surface.Cancel();
            else if (redo) Surface.Sheet.Redo(); else Surface.Sheet.Undo();
            Refresh();
        }

        private void Select(Button button, bool active)
        {
            button.Style = UI.Style(active ? "Active" : "Plain");
            AutomationProperties.SetItemStatus(button, active ? T("Selected","已选") : "");
        }

        internal void Refresh()
        {
            var sheet = Surface.Sheet;
            if (sheet == null) return;
            Select(Btn("Full"), sheet == full);
            Select(Btn("Still"), sheet == single);
            UI.Visible(reply, sheet == full && allowReply);
            Btn("Undo").IsEnabled = sheet.Count > 0 || Surface.Drawing || Surface.MissedCover;
            Btn("Redo").IsEnabled = sheet.CanRedo;
            for (int i = 0; i < tools.Length; ++i) Select(tools[i], i == (int)Surface.Tool);
            for (int i = 0; i < colors.Length; ++i)
            {
                bool active = i == Surface.ColorIndex;
                colors[i].IsEnabled = Surface.Tool != MarkKind.Cover;
                colors[i].BorderBrush = active ? UI.Brush("Dim") : Brushes.Transparent;
                AutomationProperties.SetItemStatus(colors[i], active ? T("Selected","已选") : "");
            }
            Text("Dimensions").Text = sheet.Width + " × " + sheet.Height;
            Text("MarkCount").Text = sheet.Count > 0 ? sheet.Count + T(sheet.Count == 1 ? " mark" : " marks"," 处标注") : "";
            string hint = Surface.Tool == MarkKind.Step ? T("Click to place the next number.", "点击画面，依次添加序号。")
                : Surface.Tool == MarkKind.Cover ? T("Drag over private details on this image.", "拖动黑框，仅遮盖本张导出图。")
                : Surface.Tool == MarkKind.Box ? T("Drag around the detail you want to highlight.", "拖动矩形，框住要提醒的位置。")
                : T("Drag toward the point of interest.", "从起点拖向要指出的位置。");
            if (sheet.Count >= MarkSheet.Limit)
                hint = T("Mark limit reached. Undo a mark to continue.","标注已满，撤销后可以继续添加。");
            if (Surface.MissedCover) hint=CoverWarning();
            Hint(hint,Surface.MissedCover || sheet.Count>=MarkSheet.Limit);
            Text("Privacy").Text = T("Check private details before copying or saving.", "复制或保存前，请检查是否还有隐私内容。");
            Surface.InvalidateVisual();
        }

        private void Hint(string message, bool accent)
        {
            var hint = Text("Hint");
            hint.Text = message;
            hint.ToolTip = message;
            hint.Foreground = UI.Brush(accent ? "Accent" : "Harbor");
        }

        private void Keys(object sender, KeyEventArgs e)
        {
            var mods = Keyboard.Modifiers;
            if (e.IsRepeat && e.Key==Key.Escape) { e.Handled=true; return; }
            if (confirming)
            {
                if (e.Key==Key.Escape) { ConfirmDiscard(false); e.Handled=true; }
                return;
            }
            if (e.Key == Key.Escape)
            {
                if (Surface.Drawing || Surface.MissedCover) { Surface.Cancel(); Refresh(); } else Box.Close();
            }
            else if (mods == ModifierKeys.None && e.Key >= Key.D1 && e.Key <= Key.D4)
            {
                if (Finished()) Surface.Choose((MarkKind)(e.Key-Key.D1), Surface.ColorIndex);
                Surface.Focus();
            }
            else if (mods == ModifierKeys.Control && e.Key == Key.Z) Edit(false);
            else if (mods == ModifierKeys.Control && e.Key == Key.Y ||
                mods == (ModifierKeys.Control|ModifierKeys.Shift) && e.Key == Key.Z) Edit(true);
            else if (mods == ModifierKeys.Control && (e.Key == Key.C || e.Key == Key.S))
            {
                if (!e.IsRepeat) Output(e.Key == Key.C);
            }
            else return;
            e.Handled = true;
        }

        internal static byte[] Encode(BitmapSource image)
        {
            using (var stream = new MemoryStream())
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        internal static DataObject CopyData(BitmapSource image)
        {
            // Both bitmap-aware apps and apps looking for PNG receive flat pixels.
            var data = new DataObject();
            data.SetImage(image);
            data.SetData("PNG",new MemoryStream(Encode(image), false), false);
            return data;
        }

        private bool Ready() { return !closed && current(); }

        private string CoverWarning()
        {
            return Surface.Sheet.Count>=MarkSheet.Limit
                ? T("Cover not applied. Press Esc and undo a mark.", "未能遮盖。标注已满，请按 Esc 后撤销一笔。")
                : T("Cover not applied. Redraw it or press Esc.", "未能遮盖。请重新画框，或按 Esc 取消。");
        }

        private bool Finished()
        {
            if (confirming) return false;
            if (!Surface.Drawing && !Surface.MissedCover) return true;
            Surface.Focus();
            Hint(Surface.MissedCover ? CoverWarning() : T("Finish this mark or press Esc to cancel it.", "请先完成标注，或按 Esc 取消这一笔。"),true);
            return false;
        }

        private void Output(bool copy)
        {
            if (!Ready() || saving || !Finished()) return;
            saving = true;
            try
            {
                var bitmap = Surface.Sheet.Flatten();
                if (copy)
                {
                    var data = CopyData(bitmap);
                    if (!Ready()) return;
                    SendImage(data);
                    Surface.Sheet.Delivered();
                    Hint(T("Image copied to your clipboard.", "已复制图片，可直接粘贴。"),true);
                }
                else if (PngFile.Save(Box,bitmap,Ready))
                {
                    Surface.Sheet.Delivered();
                    Hint(T("PNG saved.", "已保存 PNG 图片。"),true);
                }
            }
            catch (PngFile.NameTaken)
            {
                Hint(T("That name already exists. Save under a new name.", "已有同名文件，请换一个名字保存。"),true);
            }
            catch (Exception)
            {
                Hint(copy ? T("Clipboard busy. Retry or save a PNG.", "剪贴板正忙，请重试或保存图片。")
                    : T("Could not save here. Choose a writable folder.", "保存失败，请换一个可写目录。"),true);
            }
            finally { saving = false; }
        }
    }
}
