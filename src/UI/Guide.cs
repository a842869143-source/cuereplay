using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void GuideItem(StackPanel page,string icon,string title,string shortcut,string detail)
        {
            var row=new DockPanel { Margin=new Thickness(0,18,0,2) };
            if (!String.IsNullOrEmpty(shortcut))
            {
                var key=new Border { CornerRadius=new CornerRadius(5), Background=UI.Brush("Raised"),
                    Padding=new Thickness(8,4,8,4), Margin=new Thickness(12,0,0,0),
                    Child=new TextBlock { Text=shortcut, FontSize=12.5, FontFamily=(System.Windows.Media.FontFamily)Application.Current.FindResource("Numbers"),
                        Foreground=UI.Brush("Muted") } };
                DockPanel.SetDock(key,Dock.Right);
                row.Children.Add(key);
            }
            var glyph=new System.Windows.Shapes.Path { Data=Glyph.Path(icon), Width=18, Height=18,
                Stretch=System.Windows.Media.Stretch.Uniform, Stroke=UI.Brush("Accent"), StrokeThickness=1.5,
                StrokeLineJoin=System.Windows.Media.PenLineJoin.Round, VerticalAlignment=VerticalAlignment.Center,
                Margin=new Thickness(1,0,12,0) };
            row.Children.Add(glyph);
            row.Children.Add(new TextBlock { Text=title, FontSize=15.5, FontWeight=FontWeights.SemiBold,
                TextWrapping=TextWrapping.Wrap, VerticalAlignment=VerticalAlignment.Center });
            page.Children.Add(row);
            var description=Body(detail);
            description.Margin=new Thickness(31,2,4,2);
            page.Children.Add(description);
        }

        private void ShowGuide()
        {
            var panel=new DialogBody();
            var box=Dialog(T("Using CueReplay","听招使用方法"),panel,670);
            var tabs=new UniformGrid {Rows=1};
            panel.Children.Add(new Border {Background=UI.Brush("Field"), BorderBrush=UI.Brush("Rule"), BorderThickness=new Thickness(1),
                Padding=new Thickness(3), CornerRadius=new CornerRadius(10), Child=tabs });
            var stack=new Grid();
            panel.Children.Add(stack);
            var pages=new[]{new StackPanel(),new StackPanel(),new StackPanel(),new StackPanel(),new StackPanel()};
            var choices=new Button[pages.Length];
            var labels=new[]{T("Start","快速上手"),T("Replay & find","回放与搜字"),T("Compare","对比与标注"),T("Steps & GIF","步骤与动图"),T("Voice","朗读与提问")};
            Action<int> select=at=>{
                for (int i=0;i<pages.Length;i++)
                {
                    pages[i].Visibility=at==i?Visibility.Visible:Visibility.Hidden;
                    choices[i].Style=UI.Style(at==i?"SelectedMode":"Plain");
                    AutomationProperties.SetItemStatus(choices[i],at==i?T("Selected","已选"):"");
                }
            };
            for (int i=0;i<pages.Length;i++)
            {
                int index=i;
                var button=choices[i]=UI.Button(labels[i],"Plain",()=>select(index));
                button.Padding=new Thickness(5,6,5,6);
                button.KeyDown+=(o,e)=>{
                    if (e.Key!=Key.Left && e.Key!=Key.Right) return;
                    int n=(index+pages.Length+(e.Key==Key.Left?-1:1))%pages.Length;
                    select(n);
                    choices[n].Focus();
                    e.Handled=true;
                };
                tabs.Children.Add(button);
                stack.Children.Add(pages[i]);
            }
            var start=pages[0]; var play=pages[1]; var mark=pages[2]; var share=pages[3]; var tips=pages[4];
            GuideItem(start,"folder",T("Start with a clip or a screenshot","从录像或截图开始"),"Ctrl+O",
                T("Drop a local MP4, up to 12 images or a saved CueReplay HTML guide. Press Ctrl+V outside the reply field to paste a screenshot. Paste again to append.",
                  "拖入一段本机 MP4、1–12 张图片或听招导出的步骤单网页。在回答框外按 Ctrl+V 粘贴截图，再粘贴可追加。"));
            GuideItem(start,"record",T("Catch the last 12 seconds","定格最近 12 秒"),CanFreeze()?prefs.Chord(1):"",
                T("Choose a visible window and start sampling before the moment happens. Freeze keeps up to 48 stills in memory. It does not record audio.",
                  "提前选取一个可见窗口，开始采样。点击「定格」保留内存中的最近 12 秒，最多 48 帧，不录音。"));
            GuideItem(start,"play",T("Try it on the practice flight","用飞行示例试一遍"),"Ctrl+K",
                T("Find “practice”. Play the samples, pause when the gate turns amber and compare A with B. Watch the right half of the ring.",
                  "查找「示例」并载入。点时间轴左侧的播放键，门环变黄时按空格暂停。再对比 A、B 两张图，看看门环右半边发生了什么。"));
            GuideItem(start,"mask",T("Before you share","分享之前"),"",
                T("Mask names and notifications. The same area is covered on every frame. Check moving details one frame at a time. The amber outline only finds changes.",
                  "先用黑框遮住昵称和通知，同一位置会在所有画面中遮住。移动的内容请逐帧确认。黄框只找变化，不遮挡。"));
            GuideItem(play,"play",T("Review a range","回放一段画面"),"Space",
                T("With at least four frames, click Play beside the timeline. Space pauses. Set start and end with I and O. L loops. Speeds are samples per second.",
                  "有四帧以上时点时间轴左侧的回放键。按空格暂停，I、O 设起点和终点，L 循环。速度按每秒显示的采样帧数计算。"));
            GuideItem(play,"activity",T("Jump to the biggest change","跳到最大变化"),"P",
                T("In playback, taller bars mean more color changed. Press P to pause at the tallest bar in the range. Step left to see the previous image.",
                  "回放时柱越高，相邻画面的颜色差别越大。按 P 跳到选定范围内最高的柱子，再按左键看变化前的画面。"));
            GuideItem(play,"scan",T("Look for a brief warning","找一闪而过的提示"),"Ctrl+F",
                T("Box the warning. Next change offers up to three suggestions. Playback measures that area. Press Z to switch between the box and the full frame.",
                  "用黄框圈住提示。点「换一个」最多查看三组候选。此时回放只比较黄框内的变化，按 Z 在局部与全图间切换。"));
            GuideItem(play,"panel",T("Keep three frames","带回相邻三帧"),"A / B / C",
                T("Choose Use 3 frames within a range of at least three samples. On the board, choose A, B or C and scrub. Undo picks restores your previous frames.",
                  "在至少三帧的范围内点「取相邻三帧」。回到复盘板选中 A、B 或 C，拖动时间轴微调。点「恢复原选帧」可撤销。"));
            GuideItem(play,"wordSearch",T("Find a word in the replay","查一行字在哪一帧出现过"),"Ctrl+Shift+F",
                T("Choose the text language and scan the frame, lower third or marked area. Filter results, check the image and press Enter to go to the frame. OCR can miss words.",
                  "选好文字语言，扫描全图、底部三分之一或黄框。输入关键词筛选，核对原图后按 Enter 定位。识别可能漏字。"));
            GuideItem(share,"bookmark",T("Mark a moment","收藏一帧"),"Ctrl+B",
                T("Select a frame and press Ctrl+B to bookmark it. Open Steps to add notes or start with the displayed frames. Ctrl+I lets you pick from all frames in order.",
                  "选中一帧按 Ctrl+B 收藏。打开步骤单可补上说明，也可直接从当前画面开始。按 Ctrl+I 从所有画面按顺序挑选。"));
            GuideItem(share,"steps",T("Save a step guide","保存步骤单"),"Ctrl+Shift+B",
                T("Collect up to 12 steps. Alt+↑ or ↓ reorders them. Copy notes, copy a tall image or save an offline HTML file with Ctrl+S. A new board clears the draft.",
                  "最多 12 步。用 Alt+↑ 或 ↓ 调整顺序。可复制文字、长图，或按 Ctrl+S 保存离线网页。换一批素材后草稿会清空。"));
            GuideItem(share,"pin",T("Keep steps on top","置顶看步骤"),"Ctrl+P",
                T("In Steps, click Pin for a small reference window. Focus it and press ← or → to turn a page. Esc returns to editing.",
                  "在步骤单里点「置顶」。点进小窗，用左右键翻页。按 Esc 回到编辑状态。"));
            GuideItem(share,"animation",T("Save a silent GIF","导出无声动图"),"Ctrl+G",
                T("Start with at least two frames. To trim, click Edit range, set I and O, then press G. Check masks and speed before saving with Ctrl+S.",
                  "至少需要两帧。要截取片段，点「调整范围」，用 I、O 选起止，再按 G。逐帧检查遮挡和播放速度，按 Ctrl+S 保存。"));
            GuideItem(mark,"split",T("Line up two frames","并排对照两帧"),"Ctrl+D",
                T("Drag the divider, blend the pair or highlight differences in amber. Lower the threshold for finer changes. Scroll to zoom. Right-drag to pan.",
                  "拖动分界线，或切换叠影、差异。琥珀色是变化处，阈值越低越敏感。滚轮同步放大，右键拖动画面。"));
            GuideItem(mark,"text",T("Read a line on screen","框选一行字"),"Ctrl+R",
                T("Pick the language in the image and draw around the words. Check the text, then copy or listen to the selection. Windows OCR sees masked images.",
                  "选好画面中的语言，框住文字。Windows 在应用遮挡后识别。校对后可复制全文或选中一段朗读。"));
            GuideItem(mark,"annotate",T("Add a cue","加一笔说明"),"Ctrl+S",
                T("Choose a review card, a single frame or open the editor from Compare. Keys 1–4 select arrow, box, number or opaque cover. Aim with arrows and press Space at each end.",
                  "选择复盘图或单帧，也可以从对比图进入。按 1–4 选择箭头、方框、序号或遮盖。用鼠标拖动，或用方向键定位，在两端按空格。"));
            GuideItem(mark,"copy",T("Copy or save your image","复制或另存为图片"),"Ctrl+C",
                T("Check the preview. Ctrl+C copies the image. Ctrl+S saves a new PNG. Each format has its own marks. Save the ones you want before leaving.",
                  "核对预览。按 Ctrl+C 复制图片，或 Ctrl+S 另存为新 PNG。复盘图和单帧的标注相互独立，退出前请分别保存。"));
            GuideItem(tips,"say",T("Hear a short reply","听一句回答"),prefs.Hotkey!=0 && (shortcuts==null || shortcuts.Has(0))?prefs.Chord(0):"",
                T("Type or paste into the voice bar. Enter reads it aloud. CueReplay cannot read your chat. Asking Skydive to type here is optional and unverified.",
                  "在悬浮朗读条输入或粘贴一句话，按 Enter 朗读。听招无法读取聊天记录。也可请 Skydive 代填，真实会话中尚未验证。"));
            if (prefs.Hotkey != 0 && (shortcuts == null || shortcuts.Has(0)))
            {
                var recipe = new TextBox { Text = Prompts.Shortcut(prefs), IsReadOnly = true, Style = UI.Style("Note"),
                    Padding = new Thickness(12,10,12,10), FontSize = 13.5, MaxLength = 0, Margin = new Thickness(0,6,0,7) };
                AutomationProperties.SetName(recipe, T("Voice instruction", "朗读指令"));
                tips.Children.Add(recipe);
                Button copy = null;
                copy = UI.Button(T("Copy voice instruction", "复制朗读指令"), "Soft", () =>
                {
                    bool ok = Copy(recipe.Text);
                    copy.Content = ok ? T("Copied", "已复制") : T("Select and copy the text above", "请手动复制上方文字");
                    Glyph.Set(copy, ok ? "check" : "copy");
                });
                Glyph.Set(copy, "copy");
                var line = new DockPanel();
                line.Children.Add(copy);
                var help = Body(T("Paste it into one request or custom instructions. Update it if you change the shortcut.",
                    "用于一次提问或自定义指令。更改快捷键后请同步更新。"));
                help.Margin = new Thickness(12,0,0,0);
                help.VerticalAlignment = VerticalAlignment.Center;
                help.Foreground = UI.Brush("Dim");
                line.Children.Add(help);
                tips.Children.Add(line);
            }
            GuideItem(tips,"copy",T("Ask about the board","提问前先检查共享范围"),"",
                T("Hide private content on every display. Copy a question and paste it into Skydive yourself. Only text is copied. Check the reply before using it.",
                  "收起所有显示器上的隐私内容。复制提问，自行粘贴到 Skydive，复制的只有文字。遇到中文输入问题可选英文提问。采纳前请核实回答。"));
            GuideItem(tips,"clock",T("Check the session yourself","自行检查会话"),"",
                T("The mic status alone cannot tell you when a session ends. Speech can wait up to 30 seconds for mic release. Stop or mute Skydive yourself in ChatGPT.",
                  "没检测到用麦不能证明会话已结束。朗读最多等待麦克风释放 30 秒。请在 ChatGPT 中自行停止或静音 Skydive。"));
            select(0);
            bool search=false;
            var close=UI.Button(T("Close","关闭"),"Plain",()=>box.DialogResult=false);
            close.IsCancel=true;
            close.Margin=new Thickness(0,0,9,0);
            panel.Actions.Children.Add(close);
            if (intake==null)
            {
                var find=UI.Button(T("Find an action","查找操作"),"Primary",()=>{search=true;box.DialogResult=true;});
                Glyph.Set(find,"search");
                panel.Actions.Children.Add(find);
            }
            box.PreviewKeyDown+=(o,e)=>{
                if (e.Key==Key.K && Keyboard.Modifiers==ModifierKeys.Control && !e.IsRepeat && intake==null)
                {
                    e.Handled=true;
                    search=true;
                    box.DialogResult=true;
                }
                if (e.Key==Key.Escape && e.IsRepeat) e.Handled=true;
            };
            if (Modal(box) && search && !done) ShowActions();
        }
    }
}
