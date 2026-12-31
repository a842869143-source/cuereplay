using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private StepBook steps = new StepBook();

        private void Bookmark(int slot)
        {
            if (!CanImportMaterial || slot < 0 || slot >= board.Picks.Length) return;
            HidePreview();
            int frame = board.Picks[slot];
            if (steps.Find(frame) >= 0) { ShowSteps(frame); return; }
            int index = steps.Add(frame,board.Frames.Length);
            if (index < 0)
            {
                Message(T("Up to 12 steps. Remove a step from the guide first.",
                    "最多 12 步。请先在步骤单中移除一步。"));
                return;
            }
            RefreshMarks();
            Message(T("Saved as step "+(index+1)+". Open Steps to add a note.",
                "已收为第 "+(index+1)+" 步。打开步骤单可补充说明。"));
        }

        private void RefreshSteps()
        {
            var button = Btn("Steps");
            Glyph.Set(button,"steps");
            button.Content = T("Steps","步骤单") + (steps.Count>0 ? "  "+steps.Count : "");
            button.ToolTip = T("Arrange frames, add notes or export an offline guide",
                "整理画面、填写说明、复制长图或保存离线网页")+"   Ctrl+Shift+B";
            AutomationProperties.SetName(button,T("Step guide","步骤单"));
            AutomationProperties.SetItemStatus(button,steps.Count+T(" collected"," 步已加入"));
            AutomationProperties.SetAcceleratorKey(button,"Ctrl+Shift+B");
        }

        private void OpenSteps()
        {
            if (CanImportMaterial && !board.Empty) ShowSteps(board.Picks[board.Selected]);
        }

        private void ShowSteps(int frame)
        {
            HidePreview();
            var original = board;
            var viewer = new StepWindow(prefs,board,cover,steps,frame,()=>!done && !closingSession && original==board);
            if (new WindowInteropHelper(Main).Handle != IntPtr.Zero) viewer.Box.Owner = Main;
            Modal(viewer.Box);
            if (done || original!=board || closingSession) return;
            if (!viewer.Preview) steps = viewer.Book;
            if (viewer.Jump >= 0) RevealFrame(viewer.Jump);
            else RefreshMarks();
        }

        private void StepMarkers(Canvas canvas, double width)
        {
            if (canvas.ActualHeight < 8) return;
            for (int i=0; i<steps.Count; i++)
            {
                double x = width*(steps[i].Index+.5)/board.Frames.Length;
                var mark = new Border {
                    Width=14,Height=7,CornerRadius=new CornerRadius(2),
                    Background=UI.Brush("SeaFlag"),BorderBrush=UI.Brush("Stage"),
                    BorderThickness=new Thickness(1),IsHitTestVisible=false
                };
                Canvas.SetLeft(mark,Math.Max(0,Math.Min(width-14,x-7)));
                Canvas.SetBottom(mark,0);
                canvas.Children.Add(mark);
            }
        }

        private bool ConfirmStepExit()
        {
            var panel = new DialogBody();
            var window = Dialog(T("Close without saving the guide?","关闭并放弃未保存的步骤单？"),panel,480);
            panel.Children.Add(Body(T("These steps are in memory only. Go back to Steps and save an HTML copy to keep them.",
                "当前步骤只保留在内存里。要留下记录，请返回步骤单并保存网页。")));
            panel.Actions.Children.Add(Cancel(window));
            panel.Actions.Children.Add(UI.Button(T("Discard and close","放弃并退出"),"Control",()=>window.DialogResult=true));
            return Modal(window);
        }
    }
}
