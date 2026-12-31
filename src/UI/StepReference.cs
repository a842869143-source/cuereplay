using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shapes;

namespace CueReplay
{
    internal sealed partial class StepWindow
    {
        // The editor keeps its own selection, text and undo stack. The reference
        // view has a separate XAML name scope and never mutates the guide.
        private sealed class ReferenceView
        {
            internal readonly Grid Root = UI.Load<Grid>("StepReference.xaml");
            internal object Editor;
            internal IInputElement Focus;
            internal WindowState State;
            internal Rect Bounds;
            internal double MinWidth, MinHeight;
            internal string Title;
            internal bool Topmost;
            internal int Index;
            internal T Get<T>(string key) where T : class { return (T)Root.FindName(key); }
        }

        private ReferenceView reference;
        private bool ReferenceOpen { get { return reference != null; } }

        private void ShowReference()
        {
            if (!Current || ReferenceOpen || saving != null || picking || At < 0) return;
            var view = new ReferenceView {
                Editor = Box.Content, Focus = FocusManager.GetFocusedElement(Box),
                State = Box.WindowState, Topmost = Box.Topmost, Title = Box.Title,
                MinWidth = Box.MinWidth, MinHeight = Box.MinHeight,
                Bounds = Box.WindowState == WindowState.Normal || Box.RestoreBounds.IsEmpty
                    ? new Rect(Box.Left,Box.Top,Box.Width,Box.Height) : Box.RestoreBounds,
                Index = At
            };
            view.Get<Path>("RefPin").Data = Glyph.Path("pin");
            var prev = view.Get<Button>("RefPrev");
            var next = view.Get<Button>("RefNext");
            var back = view.Get<Button>("RefReturn");
            Glyph.Icon(prev,"left",T("Previous step","上一步"));
            Glyph.Icon(next,"right",T("Next step","下一步"));
            Glyph.Set(back,"steps");
            back.Content = T("Guide","步骤单");
            AutomationProperties.SetName(back,T("Return to step guide","返回步骤单"));
            AutomationProperties.SetAcceleratorKey(prev,"Left");
            AutomationProperties.SetAcceleratorKey(next,"Right");
            AutomationProperties.SetAcceleratorKey(back,"Esc");
            prev.ToolTip = T("Previous step","上一步")+"   ←";
            next.ToolTip = T("Next step","下一步")+"   →";
            back.ToolTip = AutomationProperties.GetName(back)+"   Esc  /  Ctrl+P";
            prev.Click += delegate { if (reference == view) ReferenceStep(view.Index-1); };
            next.Click += delegate { if (reference == view) ReferenceStep(view.Index+1); };
            back.Click += delegate { if (reference == view) CloseReference(false); };
            view.Get<Border>("RefStage").MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
                if (reference == view && Current && e.LeftButton == MouseButtonState.Pressed && Box.WindowState == WindowState.Normal)
                    Box.DragMove();
            };
            var notes = view.Get<ScrollViewer>("RefNotes");
            double padding = notes.Padding.Top + notes.Padding.Bottom;
            double line = view.Get<TextBlock>("RefNote").LineHeight;
            view.Root.SizeChanged += delegate {
                // Leave the picture in view and show whole lines, even at the minimum size.
                double lines = Math.Floor((view.Root.ActualHeight*.36-padding)/line);
                notes.MaxHeight = padding + Math.Max(2,Math.Min(7,lines))*line;
            };

            reference = view;
            ReferenceStep(view.Index);
            Box.Content = view.Root;
            Box.Title = "CueReplay  ·  "+T("Pinned steps","置顶看步骤");
            PositionReference(view.Bounds);
            Box.Topmost = true;
            FocusManager.SetFocusedElement(Box,view.Root);
            if (Box.IsActive) view.Root.Focus();
        }

        private void PositionReference(Rect original)
        {
            Box.WindowState = WindowState.Normal;
            Box.MinWidth = 308;
            Box.MinHeight = 270;
            Box.Width = 452;
            Box.Height = 400;
            var source = PresentationSource.FromVisual(Box);
            if (source != null && source.CompositionTarget != null)
            {
                // WPF window coordinates are DIPs. Pick the work area on this
                // monitor, including displays left of the primary one.
                var screen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(Box).Handle).WorkingArea;
                var area = Rect.Transform(new Rect(screen.X,screen.Y,screen.Width,screen.Height),
                    source.CompositionTarget.TransformFromDevice);
                if (area.IntersectsWith(original))
                {
                    Box.Width = Math.Min(Box.Width,area.Width);
                    Box.Height = Math.Min(Box.Height,area.Height);
                    Box.Left = Math.Max(area.Left,area.Right-Box.Width-16);
                    Box.Top = Math.Max(area.Top,Math.Min(area.Top+16,area.Bottom-Box.Height));
                }
            }
        }

        private void ReferenceStep(int index)
        {
            var view = reference;
            if (view == null || !Current || index < 0 || index >= Book.Count) return;
            var photo = view.Get<Image>("RefPhoto");
            if (index == view.Index && photo.Source != null) return;
            var entry = Book[index];
            photo.Source = cover.Render(board.Frames[entry.Index],1280);
            view.Index = index;
            string count = T("Step "+(index+1)+"/"+Book.Count,"第 "+(index+1)+"/"+Book.Count+" 步");
            view.Get<TextBlock>("RefCount").Text = count;
            AutomationProperties.SetName(photo,count);
            view.Get<Button>("RefPrev").IsEnabled = index > 0;
            view.Get<Button>("RefNext").IsEnabled = index < Book.Count-1;
            view.Get<TextBlock>("RefNote").Text = entry.Note;
            var notes = view.Get<ScrollViewer>("RefNotes");
            UI.Visible(notes,!string.IsNullOrWhiteSpace(entry.Note));
            notes.ScrollToTop();
        }

        private void ReferenceKey(KeyEventArgs e)
        {
            var key = e.Key;
            if (key == Key.Escape || (Keyboard.Modifiers == ModifierKeys.Control && key == Key.P))
            {
                if (!e.IsRepeat) CloseReference(false);
            }
            else if (Keyboard.Modifiers != ModifierKeys.None) return;
            else if (key == Key.Left || key == Key.PageUp) ReferenceStep(reference.Index-1);
            else if (key == Key.Right || key == Key.PageDown) ReferenceStep(reference.Index+1);
            else if (key == Key.Home || key == Key.End) ReferenceStep(key == Key.Home ? 0 : Book.Count-1);
            else if (key == Key.Up || key == Key.Down)
            {
                var notes = reference.Get<ScrollViewer>("RefNotes");
                double line = reference.Get<TextBlock>("RefNote").LineHeight;
                notes.ScrollToVerticalOffset(notes.VerticalOffset+(key == Key.Up ? -line : line));
            }
            else return;
            e.Handled = true;
        }

        private void CloseReference(bool closing)
        {
            var view = reference;
            if (view == null) return;
            reference = null;
            view.Get<Image>("RefPhoto").Source = null;
            AutomationProperties.SetName(view.Get<Image>("RefPhoto"),"");
            view.Get<TextBlock>("RefNote").Text = "";
            view.Get<TextBlock>("RefCount").Text = "";
            Box.Topmost = view.Topmost;
            Box.Content = view.Editor;
            view.Editor = null;
            Box.Title = view.Title;
            FocusManager.SetFocusedElement(Box,null);
            if (closing) { view.Focus = null; return; }

            Box.WindowState = WindowState.Normal;
            Box.MinWidth = view.MinWidth;
            Box.MinHeight = view.MinHeight;
            Box.Width = view.Bounds.Width;
            Box.Height = view.Bounds.Height;
            Box.Left = view.Bounds.Left;
            Box.Top = view.Bounds.Top;
            Box.WindowState = view.State;
            var focus = view.Focus ?? list;
            view.Focus = null;
            FocusManager.SetFocusedElement(Box,focus);
            if (Box.IsActive) Keyboard.Focus(focus);
        }
    }
}
