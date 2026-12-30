using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace CueReplay
{
    internal sealed class MarkSurface : FrameworkElement
    {
        private Point? start;
        private Point end;
        private bool keyboard;
        internal MarkKind Tool { get; private set; }
        internal int ColorIndex { get; private set; }
        internal MarkSheet Sheet { get; private set; }
        internal bool Drawing { get { return start.HasValue; } }
        internal bool MissedCover { get; private set; }
        internal event Action Changed;

        internal MarkSurface()
        {
            Focusable = true;
            FocusVisualStyle = null;
            Cursor = Cursors.Cross;
            ClipToBounds = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            LostMouseCapture += delegate { if (!keyboard && Drawing) Interrupted(); };
            // Tabbing to Copy must not silently drop a pending privacy cover.
            LostKeyboardFocus += delegate { if (!Drawing) keyboard = false; };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
        }

        internal void Use(MarkSheet sheet)
        {
            Cancel();
            Sheet = sheet;
            end = new Point(sheet.Width/2.0, sheet.Height/2.0);
            Refresh();
        }

        internal void Choose(MarkKind tool, int color)
        {
            Cancel();
            Tool = tool;
            ColorIndex = color;
            Refresh();
        }

        private void Refresh()
        {
            InvalidateVisual();
            if (Changed != null) Changed();
        }

        internal void Cancel()
        {
            start = null;
            keyboard = false;
            MissedCover = false;
            if (IsMouseCaptured) ReleaseMouseCapture();
            InvalidateVisual();
        }

        private void Interrupted()
        {
            Cancel();
            MissedCover=Tool==MarkKind.Cover;
            Refresh();
        }

        private Rect ContentRect
        {
            get { return Redaction.ContentRect(ActualWidth, ActualHeight, Sheet.Width, Sheet.Height); }
        }

        private Point Map(Point p)
        {
            var bounds = ContentRect;
            return bounds.IsEmpty ? end : Sheet.Clamp(new Point((p.X-bounds.X)*Sheet.Width/bounds.Width,
                                                                (p.Y-bounds.Y)*Sheet.Height/bounds.Height));
        }

        private void Commit()
        {
            if (Drawing) MissedCover=!Sheet.Add(Tool,start.Value,end,ColorIndex) && Tool==MarkKind.Cover;
            start = null;
            if (IsMouseCaptured) ReleaseMouseCapture();
            Refresh();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (keyboard && Drawing) { Focus(); e.Handled=true; return; }
            var at = e.GetPosition(this);
            if (Sheet == null || !ContentRect.Contains(at)) return;
            Cancel();
            Focus();
            if (!CaptureMouse()) { Interrupted(); return; }
            start = end = Map(at);
            Refresh();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!IsMouseCaptured) return;
            if (e.LeftButton != MouseButtonState.Pressed) { Interrupted(); return; }
            end = Map(e.GetPosition(this));
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (!IsMouseCaptured || !Drawing) return;
            end = Map(e.GetPosition(this));
            Commit();
            e.Handled = true;
        }

        internal bool Navigate(Key key, bool fine)
        {
            if (IsMouseCaptured || Sheet == null) return false;
            int x = key == Key.Left ? -1 : key == Key.Right ? 1 : 0;
            int y = key == Key.Up ? -1 : key == Key.Down ? 1 : 0;
            if (x != 0 || y != 0)
            {
                keyboard = true;
                double step = fine ? 1 : Math.Max(1,Math.Round(Math.Max(Sheet.Width,Sheet.Height)/80.0));
                end = Sheet.Clamp(end + new Vector(step*x,step*y));
                InvalidateVisual();
                return true;
            }
            if (key != Key.Space && key != Key.Enter) return false;
            keyboard = true;
            if (!Drawing)
            {
                start = end;
                if (Tool == MarkKind.Step) Commit(); else Refresh();
            }
            else Commit();
            return true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.None && Keyboard.Modifiers != ModifierKeys.Shift) return;
            if (e.IsRepeat && (e.Key == Key.Space || e.Key == Key.Enter)) { e.Handled = true; return; }
            e.Handled = Navigate(e.Key, Keyboard.Modifiers == ModifierKeys.Shift);
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (Sheet == null || ContentRect.IsEmpty) return;
            var r = ContentRect;
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
            dc.PushTransform(new TranslateTransform(r.Left, r.Top));
            dc.PushTransform(new ScaleTransform(r.Width/Sheet.Width,r.Height/Sheet.Height));
            Sheet.Draw(dc,Tool,start,end,ColorIndex);
            dc.Pop(); dc.Pop();
            if (IsKeyboardFocused)
                dc.DrawRectangle(null, new Pen(UI.Brush("FocusInk"),2), r);
            if (keyboard)
            {
                var point = new Point(r.Left + r.Width*end.X/Sheet.Width, r.Top + r.Height*end.Y/Sheet.Height);
                foreach (bool outer in new[]{true,false})
                {
                    var pen = new Pen(outer ? Brushes.Black : Brushes.White, outer ? 3.5 : 1.5);
                    dc.DrawLine(pen,point-new Vector(9,0),point+new Vector(9,0));
                    dc.DrawLine(pen,point-new Vector(0,9),point+new Vector(0,9));
                }
            }
        }
    }
}
