using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace CueReplay
{
    // Pending picks are an ordered draft. No step, note, or edit history changes
    // until the user confirms the batch, even when the guide itself is a preview.
    internal sealed partial class StepWindow
    {
        private sealed class Choice
        {
            internal Button Tile;
            internal Image Photo;
            internal TextBlock Order;
        }
        private bool picking;
        private readonly List<int> pending = new List<int>();
        private readonly List<Choice> choices = new List<Choice>();
        private UniformGrid Tiles { get { return Find<UniformGrid>("PickFrames"); } }
        private int Retained { get { return Preview ? 0 : Book.Count; } }

        private void BindPicker()
        {
            Bind("Browse","tiles",T("Choose frames from this board","从所有画面中选帧"),"Ctrl+I",BeginPicker);
            Bind("PickCancel","back",T("Cancel","取消"),"Esc",()=>EndPicker(false));
            Bind("PickReset","close",T("Clear selection","清空本次选择"),"",()=>{ pending.Clear(); ShowPicks(); });
            Bind("PickApply","check",T("Add selected","加入步骤单"),"Ctrl+Enter",()=>EndPicker(true));
            Label("PickCaption").Text=T("Choose frames","挑选画面");
            Label("PickHint").Text=T("Click in the order you want. Click again to deselect. Numbered steps in teal are already in the guide.",
                "按想要的顺序点选，再点一次取消。青色序号表示已有步骤。");
        }

        private void BeginPicker()
        {
            if (picking || !Current || !Btn("Browse").IsEnabled) return;
            picking=true;
            if (Preview) for (int i=0;i<Book.Count;i++) pending.Add(Book[i].Index);
            for(int index=0;index<board.Frames.Length;index++)
            {
                var item = MakeChoice(index);
                choices.Add(item);
                Tiles.Children.Add(item.Tile);
            }
            UI.Visible(Find<Grid>("Editor"),false);
            UI.Visible(Find<Border>("Footer"),false);
            UI.Visible(Find<Grid>("Picker"),true);
            Find<ScrollViewer>("PickScroll").ScrollToHome();
            Refresh();
            ShowPicks();
            var first=choices.FirstOrDefault(c=>c.Tile.IsEnabled);
            if(first!=null) first.Tile.Focus();
        }

        private Choice MakeChoice(int frame)
        {
            var photo=new Image { Source=cover.Render(board.Frames[frame],320),
                Width=256, Height=144, Stretch=Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(photo,BitmapScalingMode.HighQuality);
            var tile=new StackPanel();
            var mat=new Border { Child=photo, Background=UI.Brush("Stage") };
            tile.Children.Add(new Viewbox{Child=mat, Stretch=Stretch.Uniform});
            var line=new DockPanel { Margin=new Thickness(5,4,5,0), Height=23 };
            var order=new TextBlock { VerticalAlignment=VerticalAlignment.Center, FontSize=13, FontWeight=FontWeights.SemiBold };
            DockPanel.SetDock(order,Dock.Right);
            line.Children.Add(order);
            line.Children.Add(new TextBlock {Text=board.Stamp(frame), VerticalAlignment=VerticalAlignment.Center,
                Foreground=UI.Brush("Muted"),FontFamily=(FontFamily)Application.Current.FindResource("Numbers"),FontSize=13});
            tile.Children.Add(line);
            var button=new Button { Style=(Style)Tiles.FindResource("FrameChoice"), Content=tile, IsEnabled=Preview || Book.Find(frame)<0 };
            button.Click += delegate {
                if (!picking || !Current || !button.IsEnabled) return;
                if (!pending.Remove(frame) && pending.Count+Retained<StepBook.Limit) pending.Add(frame);
                ShowPicks();
            };
            return new Choice { Tile=button, Order=order, Photo=photo };
        }

        private void ShowPicks()
        {
            for(int i=0;i<choices.Count;i++)
            {
                var item=choices[i];
                int at=Preview ? -1 : Book.Find(i), queued=pending.IndexOf(i);
                bool keep=at>=0, next=queued>=0;
                var color=keep ? "Sea" : next ? "Accent" : "Dim";
                string step=T("Step ","第 ")+(keep ? at+1 : Retained+queued+1)+T(""," 步");
                string status=keep ? T("Already in guide","已加入") : next ? T("Selected","已选") : T("Select frame","选帧");
                item.Order.Text=keep || next ? step : "+";
                item.Order.Foreground=UI.Brush(color);
                item.Tile.Background=UI.Brush(keep ? "SeaWash" : next ? "AccentWash" : "Chrome");
                item.Tile.BorderBrush=UI.Brush(keep || next ? color : "Rule");
                AutomationProperties.SetName(item.Tile,board.Stamp(i)+(keep || next ? "  "+step : ""));
                AutomationProperties.SetItemStatus(item.Tile,status);
                item.Tile.ToolTip=status+"  ·  "+board.Stamp(i);
            }
            int n=pending.Count;
            int left=Math.Min(board.Frames.Length,StepBook.Limit)-n-Retained;
            Label("Count").Text=(n+Retained).ToString("00")+" / "+StepBook.Limit;
            Btn("PickApply").IsEnabled=Btn("PickReset").IsEnabled=n>0;
            Btn("PickApply").Content=n==0 ? T("Add selected","加入步骤单") : T("Add "+n+" to guide","加入 "+n+" 帧");
            Label("PickStatus").Text = left==0 && board.Frames.Length<=StepBook.Limit ?
                T("All frames selected.","已选中所有画面。") : left==0 ?
                T("12 steps selected. Deselect an amber frame to make room.","已选满 12 步。取消一张黄色选框的画面可腾出位置。") :
                T(n+" selected  ·  "+left+" more available", "新选 "+n+" 帧  ·  还可选 "+left+" 帧");
        }

        private void ResetPicker()
        {
            foreach (var item in choices) item.Photo.Source = null;
            Tiles.Children.Clear();
            choices.Clear();
            pending.Clear();
            picking=false;
        }

        private void EndPicker(bool apply)
        {
            if (!picking || (apply && pending.Count==0)) return;
            if (apply && Preview) Book.Clear();
            int first=Book.Count;
            if (apply) foreach(int frame in pending) AddFrame(frame);
            ResetPicker();
            UI.Visible(Find<Grid>("Picker"),false);
            UI.Visible(Find<Grid>("Editor"),true);
            UI.Visible(Find<Border>("Footer"),true);
            if (apply)
            {
                Rebuild(first);
                Changed();
                list.Focus();
                list.ScrollIntoView(list.SelectedItem);
            }
            else
            {
                Refresh();
                Btn("Browse").Focus();
            }
        }

        private void PickerKey(KeyEventArgs e,Key key,ModifierKeys mods)
        {
            if (key==Key.Escape && !e.IsRepeat) EndPicker(false);
            else if (key==Key.Enter && mods==ModifierKeys.Control && !e.IsRepeat) EndPicker(true);
            else return;
            e.Handled=true;
        }
    }
}
