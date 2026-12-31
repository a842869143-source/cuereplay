using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        internal void CheckReference()
        {
            Demo();
            var draft = PracticeSteps();
            draft[0].Note = "";
            var masks = new Redaction();
            var guide = new StepWindow(prefs,board,masks,draft,board.Picks[1],()=>true);
            var box = guide.Box;
            var editor = box.Content;
            var label = box.Title;
            var list = (ListBox)box.FindName("List");
            var note = (TextBox)box.FindName("Note");
            note.Select(1,3);
            FocusManager.SetFocusedElement(box,note);
            box.Left = -943;
            box.Top = 41;
            box.Width = 930;
            box.Height = 643;
            double minW = box.MinWidth, minH = box.MinHeight;
            // A mask applied after the editor was drawn still covers every pinned step.
            masks.Add(new Rect(0,0,.30,.30));
            draft.Saved(masks);
            ClickOn((Button)box.FindName("PinSteps"));
            var pinned = (Grid)box.Content;
            var prev = (Button)pinned.FindName("RefPrev");
            var next = (Button)pinned.FindName("RefNext");
            var photo = (Image)pinned.FindName("RefPhoto");
            var text = (TextBlock)pinned.FindName("RefNote");
            var notes = (ScrollViewer)pinned.FindName("RefNotes");
            Checks.Is(box.Topmost && box.Width < 500 && box.Height < 450 && !box.Title.Contains(draft.Title) &&
                pinned != editor && text.Text == draft[1].Note && Checks.Black((BitmapSource)photo.Source,25,25),
                "pin uses the same window and the selected step with current masks");
            ClickOn(prev);
            Checks.Is(!prev.IsEnabled && next.IsEnabled && notes.Visibility == Visibility.Collapsed &&
                Checks.Black((BitmapSource)photo.Source,25,25),"first step uses the whole stage without an empty note");
            ClickOn(next);
            ClickOn(next);
            Checks.Is(!next.IsEnabled && prev.IsEnabled && text.Text == draft[2].Note && list.SelectedIndex == 1 &&
                Checks.Black((BitmapSource)photo.Source,25,25),"browsing masked steps leaves editor selection intact");
            ClickOn((Button)pinned.FindName("RefReturn"));
            Checks.Is(!box.Topmost && box.Content == editor && box.Title == label && box.Left == -943 && box.Top == 41 &&
                box.Width == 930 && box.Height == 643 && box.MinWidth == minW && box.MinHeight == minH &&
                FocusManager.GetFocusedElement(box) == note && note.SelectionStart == 1 && note.SelectionLength == 3 &&
                list.SelectedIndex == 1 && !draft.Dirty(masks) && guide.Jump < 0,
                "return restores the editor bounds, note selection and focus without a guide edit");
            Checks.Is(photo.Source == null && text.Text == "","detached reference holds no picture or note");
            box.WindowState = WindowState.Maximized;
            box.Topmost = true;
            ClickOn((Button)box.FindName("PinSteps"));
            pinned = (Grid)box.Content;
            Checks.Is(box.WindowState == WindowState.Normal && ((TextBlock)pinned.FindName("RefNote")).Text == draft[1].Note,
                "pin reopens at the edited step from a maximized guide");
            ClickOn((Button)pinned.FindName("RefReturn"));
            Checks.Is(box.WindowState == WindowState.Maximized && box.Topmost && box.Content == editor,
                "return restores prior maximized and always-on-top states");
            box.Close();

            var preview = new StepWindow(prefs,board,cover,steps,board.Picks[0],()=>true);
            ClickOn((Button)preview.Box.FindName("PinSteps"));
            pinned = (Grid)preview.Box.Content;
            ClickOn((Button)pinned.FindName("RefNext"));
            preview.Box.Close();
            Checks.Is(preview.Preview && steps.Count == 0 && !preview.Box.Topmost &&
                ((Image)pinned.FindName("RefPhoto")).Source == null && ((Image)preview.Box.FindName("Photo")).Source == null,
                "closing a pinned preview releases both images and never adds steps");
        }

        internal void TestReferenceWindow()
        {
            Demo();
            steps = PracticeSteps();
            steps[2].Note = new string('步',StepBook.NoteLimit);
            var guide = new StepWindow(prefs,board,cover,steps,board.Picks[1],()=>!done && !closingSession);
            var box = guide.Box;
            Offscreen(box);
            var editor = box.Content;
            var original = (TextBox)box.FindName("Note");
            Grid pinned = null;
            box.Loaded += delegate {
                double left = box.Left, top = box.Top, width = box.Width, height = box.Height;
                FocusManager.SetFocusedElement(box,original);
                ClickOn((Button)box.FindName("PinSteps"));
                pinned = (Grid)box.Content;
                var note = (TextBlock)pinned.FindName("RefNote");
                Action<Key> press = key => {
                    var ev = new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(box),Environment.TickCount,key)
                        { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                    box.RaiseEvent(ev);
                    if (!ev.Handled) throw new InvalidOperationException("Unhandled pinned key "+key);
                };
                press(Key.Right);
                Checks.Is(note.Text == steps[2].Note && box.Topmost,"pinned window accepts local arrow navigation");
                var scroll = (ScrollViewer)pinned.FindName("RefNotes");
                box.UpdateLayout();
                press(Key.Down);
                Finish(Task.Delay(25));
                Checks.Is(scroll.VerticalOffset > 0,"down scrolls a long pinned note by a line");
                press(Key.Home);
                press(Key.End);
                Finish(Task.Delay(25));
                Checks.Is(scroll.VerticalOffset == 0,"revisiting a step starts at the first line");
                press(Key.Home);
                press(Key.PageDown);
                press(Key.End);
                press(Key.Left);
                press(Key.PageUp);
                Checks.Is(note.Text == steps[0].Note,"step paging and first/last navigation stay in the reference");
                box.Width = 330;
                box.Height = 286;
                press(Key.Escape);
                Checks.Is(!box.Topmost && box.Content == editor && note.Text == "" && FocusManager.GetFocusedElement(box) == original &&
                    box.Left == left && box.Top == top && box.Width == width && box.Height == height,
                    "Escape restores the same open guide after resizing the reference");
                ClickOn((Button)box.FindName("PinSteps"));
                pinned = (Grid)box.Content;
                Lock();
            };
            Modal(box);
            Checks.Is(!box.Topmost && steps.Count == 0 && board.Empty && original.Text == "" &&
                ((Image)box.FindName("Photo")).Source == null && ((Image)pinned.FindName("RefPhoto")).Source == null &&
                ((TextBlock)pinned.FindName("RefNote")).Text == "",
                "session interruption closes the pinned window and clears both views");
            Demo();
        }

        private void RenderReference(string name)
        {
            var guide = new StepWindow(prefs,board,cover,PracticeSteps(),board.Picks[2],()=>true);
            ClickOn((Button)guide.Box.FindName("PinSteps"));
            Snapshot(guide.Box,"build/screens/reference-"+name+".png",436,360,1);
            guide.Box.Close();

            var draft = new StepBook();
            for (int i=0; i<StepBook.Limit; i++) draft.Add(i,board.Frames.Length);
            draft[StepBook.Limit-1].Note = new string(prefs.Chinese ? '步' : 'W',StepBook.NoteLimit);
            var compact = new StepWindow(prefs,board,cover,draft,StepBook.Limit-1,()=>true);
            ClickOn((Button)compact.Box.FindName("PinSteps"));
            Snapshot(compact.Box,"build/screens/reference-compact-"+name+".png",284,222,1.5);
            var root = (Grid)compact.Box.Content;
            var count = (TextBlock)root.FindName("RefCount");
            var prev = (Button)root.FindName("RefPrev");
            var back = (Button)root.FindName("RefReturn");
            var note = (ScrollViewer)root.FindName("RefNotes");
            Checks.Is(count.TranslatePoint(new Point(count.ActualWidth,0),root).X <= prev.TranslatePoint(new Point(),root).X &&
                back.TranslatePoint(new Point(back.ActualWidth,0),root).X <= 284 &&
                ((Image)root.FindName("RefPhoto")).ActualHeight > 90 && note.ScrollableHeight > 0 && note.ScrollableWidth == 0,
                "compact pin fits 12 steps and wraps long notes in "+name);
            compact.Box.Close();
        }
    }
}
