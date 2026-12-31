using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private void RenderActions(string lang)
        {
            var menu = new ActionPicker(prefs,Commands());
            Snapshot(menu.Box,"build/screens/commands-"+lang+".png",544,420,1);
            menu.Query.Text = T("image","图片");
            Snapshot(menu.Box,"build/screens/query-"+lang+".png",462,332,1.5);
            menu.Box.Close();
        }

        private static void DrawCallouts(MarkSheet page)
        {
            // Real annotation commands on the original practice frame triptych.
            page.Add(MarkKind.Step,new Point(187,161),new Point(187,161),0);
            page.Add(MarkKind.Step,new Point(763,161),new Point(763,161),0);
            page.Add(MarkKind.Step,new Point(1500,161),new Point(1500,161),0);
            page.Add(MarkKind.Arrow,new Point(1090,148),new Point(939,220),1);
            page.Add(MarkKind.Box,new Point(1607,192),new Point(1750,233),1);
        }

        private void RenderMarkup(string lang)
        {
            var editor = CreateCardEditor();
            DrawCallouts(editor.Surface.Sheet);
            editor.Surface.Choose(MarkKind.Arrow,1);
            Snapshot(editor.Box,"build/screens/export-"+lang+".png",1024,584,1);
            Snapshot(editor.Box,"build/screens/export-small-"+lang+".png",714,390,1.5);
            foreach (var name in new[]{"CopyImage","Save","Done","Full","Still","Redo"})
            {
                var button=(Button)editor.Box.FindName(name);
                var corner=button.TranslatePoint(new Point(),(FrameworkElement)editor.Box.Content);
                Checks.Is(corner.X>=0 && corner.X+button.ActualWidth<=715 && corner.Y>=0 && corner.Y+button.ActualHeight<=391,
                    "compact editor button in bounds " + name + " " + lang);
            }
            if (!lang.StartsWith("light-",StringComparison.Ordinal))
            {
                var reply=(CheckBox)editor.Box.FindName("ReplyToggle");
                reply.IsChecked=true;
                reply.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                File.WriteAllBytes("build/screens/marked-"+lang+".png",MarkupWindow.Encode(editor.Surface.Sheet.Flatten()));
            }
            ClickOn((Button)editor.Box.FindName("Still"));
            var single=editor.Surface.Sheet;
            single.Add(MarkKind.Arrow,new Point(.743*single.Width,.19*single.Height),new Point(.53*single.Width,.396*single.Height),1);
            single.Add(MarkKind.Box,new Point(.328*single.Width,.409*single.Height),new Point(.435*single.Width,.516*single.Height),0);
            editor.Surface.Choose(MarkKind.Arrow,1);
            Snapshot(editor.Box,"build/screens/single-"+lang+".png",984,694,1);
            editor.Box.Close();
        }

        internal void CheckMarkingAndActions()
        {
            var commands = Commands();
            Checks.Is(BoardAction.Find(commands,"diff").Any(x=>x.Icon=="diff") &&
                BoardAction.Find(commands,"复制 图片").Any(x=>x.Icon=="annotate") &&
                BoardAction.Find(commands,"oCr").Select(x=>x.Icon).OrderBy(x=>x).SequenceEqual(new[]{"text","wordSearch"}) &&
                BoardAction.Find(commands,"ctrl+k-fake").Length==0,"action search in both languages and multiple terms");
            var search=new ActionPicker(prefs,commands);
            search.Query.Text="Ctrl+D";
            Checks.Is(search.List.Items.Count==1 && search.List.SelectedIndex==0,"find a command by shortcut");
            search.Query.Text="null _no command_";
            Checks.Is(search.List.SelectedItem==null && search.Chosen==null,"empty query results never run an action");
            search.Box.Close();
            caption=CreateCaption("Preview");
            timing.ToggleTimer(400,30);
            var stale=Commands();
            caption.Close();
            caption=null;
            timing.ToggleTimer(410,30);
            stale.Single(c=>c.Icon=="clock").Invoke();
            stale.Single(c=>c.Icon=="pin").Invoke();
            Checks.Is(!timing.Armed && caption==null,"expired reminder and pin cannot be restarted by stale cancel actions");
            var original=answer.Text;
            cover.Add(new Rect(.015,.01,.21,.17));
            var editor=CreateCardEditor();
            var surface=editor.Surface;
            var full=surface.Sheet;
            var flat=full.Flatten();
            Checks.Is(Checks.Black(flat,92,120) && Checks.Black(flat,676,120) && Checks.Black(flat,1260,120),
                "all masks reach the editor");
            Checks.Is(!full.Add(MarkKind.Arrow,new Point(),new Point(),0) &&
                !full.Add(MarkKind.Cover,new Point(20,20),new Point(20,41),0),"reject empty gestures");
            surface.Choose(MarkKind.Step,1);
            surface.Navigate(Key.Space,false);
            surface.Choose(MarkKind.Arrow,0);
            surface.Navigate(Key.Space,false); surface.Navigate(Key.Right,false);
            surface.Navigate(Key.Space,false);
            Checks.Is(full.Count==2 && !surface.Drawing,"keyboard steps and two-point marks");
            surface.Choose(MarkKind.Box,1); surface.Navigate(Key.Enter,false); surface.Cancel();
            Checks.Is(!surface.Drawing && full.Count==2,"cancel unfinished mark");
            full.Add(MarkKind.Cover,new Point(360,300),new Point(240,200),0);
            Checks.Is(Checks.Black(full.Flatten(),300,260),"opaque per-export cover in reverse drag");
            ClickOn((Button)editor.Box.FindName("Undo"));
            Checks.Is(!Checks.Black(full.Flatten(),300,260) && full.CanRedo,"undo a cover");
            ClickOn((Button)editor.Box.FindName("Redo"));
            Checks.Is(Checks.Black(full.Flatten(),300,260) && !full.CanRedo,"redo a cover");
            int copies=0;
            editor.SendImage=dataObject=>{ copies++; };
            surface.Choose(MarkKind.Cover,0);
            surface.Navigate(Key.Space,false);
            ClickOn((Button)editor.Box.FindName("CopyImage"));
            ClickOn((Button)editor.Box.FindName("Still"));
            Checks.Is(copies==0 && surface.Drawing && surface.Sheet==full,"an unfinished cover blocks copy and format switching");
            ClickOn((Button)editor.Box.FindName("Undo"));
            ClickOn((Button)editor.Box.FindName("CopyImage"));
            Checks.Is(copies==1 && !surface.Drawing && Checks.Black(full.Flatten(),300,260),
                "undo cancels just the draft and leaves completed covers intact");
            Checks.Is(!full.Unsent, "copied changes do not trigger a discard warning");
            surface.Navigate(Key.Space,false); surface.Navigate(Key.Space,false);
            ClickOn((Button)editor.Box.FindName("CopyImage"));
            Checks.Is(copies==1 && surface.MissedCover,"an empty cover requires a redraw or explicit cancellation before export");
            surface.Cancel();
            full.Undo();
            Checks.Is(full.Unsent,"undo after copying requires a new export");
            full.Add(MarkKind.Step,new Point(),new Point(-300,-20),2);
            Checks.Is(!full.CanRedo && full.Count==3 && full.Unsent,"new branch forgets redo and invalidates an earlier export");
            ClickOn((Button)editor.Box.FindName("Still"));
            Checks.Is(surface.Sheet!=full && surface.Sheet.Count==0 && Checks.Black(surface.Sheet.Flatten(),80,40),
                "single frame starts with masks and its own empty history");
            var one=surface.Sheet;
            one.Add(MarkKind.Cover,new Point(-10,-20),new Point(9000,50),0);
            Checks.Is(Checks.Black(one.Flatten(),500,15),"drag beyond image bounds clamps");
            ClickOn((Button)editor.Box.FindName("Full"));
            Checks.Is(surface.Sheet==full && full.Count==3,"switching formats retains separate histories");
            var rendered=surface.Sheet.Flatten();
            var data=MarkupWindow.CopyData(rendered);
            using(var png=(MemoryStream)data.GetData("PNG",false))
            {
                Checks.Is(data.ContainsImage() && !data.ContainsText() && !data.ContainsFileDropList() &&
                    png.ToArray().SequenceEqual(MarkupWindow.Encode(rendered)),"PNG clipboard uses saved pixels only");
            }
            for(int i=0; i<90; ++i)one.Add(MarkKind.Step,new Point(20,20),new Point(40,40),1);
            Checks.Is(one.Count==MarkSheet.Limit && !one.CanRedo,"bounded mark history");
            ClickOn((Button)editor.Box.FindName("Still"));
            surface.Navigate(Key.Space,false);
            surface.Navigate(Key.Right,false); surface.Navigate(Key.Down,false);
            surface.Navigate(Key.Space,false);
            ClickOn((Button)editor.Box.FindName("CopyImage"));
            Checks.Is(copies==1 && surface.MissedCover && one.Unsent,"at the mark limit a rejected cover blocks copying");
            editor.Box.Close();
            Checks.Is(answer.Text==original && cover.Count==1,"closing does not change original reply or mask");
            cover.Reset();
            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"CueReplay-check-"+Guid.NewGuid().ToString("N")));
            string path=Path.Combine(directory.FullName,"my-picture.png");
            try
            {
                byte[] bytes=MarkupWindow.Encode(rendered);
                PngFile.WriteNew(path,bytes);
                bool refused=false;
                try { PngFile.WriteNew(path,new byte[]{1,2,3}); }
                catch (PngFile.NameTaken) { refused=true; }
                Checks.Is(refused && File.ReadAllBytes(path).SequenceEqual(bytes) && directory.GetFiles().Length==1,
                    "saving an existing PNG refuses the name and leaves no scratch image");
            }
            finally { File.Delete(path); directory.Delete(); }
        }
    }
}
