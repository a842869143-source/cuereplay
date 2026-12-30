using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // One coordinate system per surface. Zoom and pan transform the pixels under
    // the wipe, never the handle, the selection, or the keyboard focus ring.
    internal sealed class ReviewSurface : FrameworkElement
    {
        internal event Action Changed;
        internal event Action Selecting;
        internal event Action<Rect> Selected;

        private BitmapSource first, second;
        private DifferenceMap map;
        private enum ViewMode { Split, Blend, Difference }
        private ViewMode effect;
        internal Rect[] Masks = new Rect[0];
        private string firstLabel, secondLabel;
        private bool panning;
        private MouseButton dragButton;
        private Point? down;
        private Point center = new Point(.5, .5), originalCenter;
        private readonly Brush amber = UI.Brush("Amber"), dark = UI.Brush("Stage");
        private readonly Brush glass = new SolidColorBrush(Color.FromArgb(218, 13, 17, 23));
        private readonly Pen hair = new Pen(UI.Brush("Amber"), 2);
        private readonly Typeface type = new Typeface((FontFamily)Application.Current.FindResource("Numbers"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private readonly Geometry arrows = Geometry.Parse("M-4,-5 L-9,0 L-4,5 M4,-5 L9,0 L4,5");
        internal double Fraction { get; private set; }
        internal int Zoom { get; private set; }
        internal bool Blend { get { return effect == ViewMode.Blend; } }
        internal bool Difference { get { return !Reading && effect == ViewMode.Difference; } }
        internal int Threshold { get; private set; }
        internal bool HasChanges { get { return Difference && map.HasChanges(Threshold); } }
        internal bool DifferentShape
        {
            get { return !Reading && first.PixelWidth * second.PixelHeight != first.PixelHeight * second.PixelWidth; }
        }
        internal Rect Selection { get; private set; }
        private bool Reading { get { return second == null; } }

        internal ReviewSurface()
        {
            Focusable = true;
            FocusVisualStyle = null;
            ClipToBounds = true;
            Zoom = 1;
            Fraction = .5;
            Threshold = DifferenceMap.DefaultThreshold;
            Selection = Rect.Empty;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            SizeChanged += delegate { StopDrag(); };
            LostMouseCapture += delegate { down = null; UpdateCursor(); };
            GotKeyboardFocus += delegate { InvalidateVisual(); };
            LostKeyboardFocus += delegate { InvalidateVisual(); };
        }

        internal void Show(BitmapSource a, string labelA, BitmapSource b, string labelB, bool preserveView)
        {
            StopDrag();
            first = a;
            second = b;
            map = null;
            firstLabel = labelA;
            secondLabel = labelB;
            Selection = Rect.Empty;
            UpdateCursor();
            if (preserveView) Update(); else Reset();
        }

        internal void Reset()
        {
            Zoom = 1;
            center = new Point(.5, .5);
            Threshold = DifferenceMap.DefaultThreshold;
            Position(.5);
        }

        internal void Position(double value)
        {
            double last = Fraction;
            Fraction = Clamp(value, 0, 1);
            Update();
            var peer = UIElementAutomationPeer.FromElement(this);
            if (peer != null && !Reading && !Difference && Fraction != last)
                peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, last*100, Fraction*100);
        }

        internal void SetBlend(bool blend)
        {
            SetEffect(blend ? ViewMode.Blend : ViewMode.Split);
        }

        internal void SetDifference() { SetEffect(ViewMode.Difference); }

        private void SetEffect(ViewMode value)
        {
            if (Reading || effect == value) return;
            StopDrag();
            effect = value;
            Update();
        }

        internal void SetThreshold(int value)
        {
            int next = Math.Max(0, Math.Min(value, 100));
            if (Threshold == next) return;
            Threshold = next;
            Update();
        }

        internal void SelectRegion(Rect region)
        {
            Selection = region;
            InvalidateVisual();
        }

        private void Update()
        {
            if (Difference && map == null) map = new DifferenceMap(first, second, Masks);
            UpdateCursor();
            InvalidateVisual();
            if (Changed != null) Changed();
        }

        private void UpdateCursor()
        {
            Cursor = down.HasValue && panning ? Cursors.ScrollAll : Reading ? Cursors.Cross :
                Difference ? (Zoom == 1 ? Cursors.Arrow : Cursors.Hand) : Cursors.SizeWE;
        }

        private static double Clamp(double value, double low, double high)
        {
            return Math.Min(high, Math.Max(low, value));
        }

        internal Rect View
        {
            get
            {
                if (first == null || ActualWidth < 2 || ActualHeight < 2) return Rect.Empty;
                return Redaction.ContentRect(ActualWidth, ActualHeight, first.PixelWidth, first.PixelHeight);
            }
        }

        // Source coordinates are always in [0,1], even when the display has
        // letterboxing. Zoomed selections can only include the visible part.
        internal Point SourcePoint(Point point)
        {
            var view = View;
            return new Point(Clamp(center.X + (point.X - view.Left - view.Width/2) / (view.Width*Zoom), 0, 1),
                             Clamp(center.Y + (point.Y - view.Top - view.Height/2) / (view.Height*Zoom), 0, 1));
        }

        private void CenterOn(double x, double y)
        {
            double edge = .5 / Zoom;
            center = new Point(Clamp(x, edge, 1-edge), Clamp(y, edge, 1-edge));
            Update();
        }

        internal void Magnify(int level, Point? anchor = null)
        {
            if (View.IsEmpty) return;
            var before = anchor.HasValue ? SourcePoint(anchor.Value) : center;
            Zoom = level <= 1 ? 1 : level <= 2 ? 2 : 4;
            var after = anchor.HasValue ? SourcePoint(anchor.Value) : center;
            CenterOn(center.X + before.X - after.X, center.Y + before.Y - after.Y);
        }

        internal void FocusRegion(Rect area)
        {
            if (area.IsEmpty) return;
            double span = Math.Max(area.Width, area.Height);
            Zoom = span <= .21 ? 4 : span <= .43 ? 2 : 1;
            CenterOn(area.Left + area.Width/2, area.Top + area.Height/2);
        }

        internal void Pan(Vector fraction)
        {
            CenterOn(center.X + fraction.X/Zoom, center.Y + fraction.Y/Zoom);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            if (!View.Contains(e.GetPosition(this)) || down.HasValue) return;
            Magnify(e.Delta > 0 ? Zoom*2 : Zoom/2, e.GetPosition(this));
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            var point = e.GetPosition(this);
            if (!View.Contains(point) || down.HasValue) return;
            if (e.ChangedButton != MouseButton.Left && (e.ChangedButton != MouseButton.Right || Zoom == 1)) return;
            Focus();
            if (Difference && Zoom == 1) { e.Handled = true; return; }
            if (!CaptureMouse()) return;
            panning = Difference || e.ChangedButton == MouseButton.Right;
            dragButton = e.ChangedButton;
            originalCenter = center;
            down = point;
            UpdateCursor();
            if (!panning && Reading && Selecting != null) Selecting();
            DragTo(point);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (down.HasValue && IsMouseCaptured) DragTo(e.GetPosition(this));
        }

        private void DragTo(Point point)
        {
            var view = View;
            if (!down.HasValue || view.IsEmpty) return;
            if (panning)
            {
                var delta = down.Value - point;
                CenterOn(originalCenter.X + delta.X/(view.Width*Zoom),
                         originalCenter.Y + delta.Y/(view.Height*Zoom));
            }
            else if (!Reading) Position((point.X - view.Left)/view.Width);
            else SelectRegion(Region(down.Value, point));
        }

        internal Rect Region(Point start, Point end)
        {
            var view = View;
            if (view.IsEmpty || !view.Contains(start)) return Rect.Empty;
            end = new Point(Clamp(end.X, view.Left, view.Right), Clamp(end.Y, view.Top, view.Bottom));
            return new Rect(SourcePoint(start), SourcePoint(end));
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (!down.HasValue || e.ChangedButton != dragButton) return;
            DragTo(e.GetPosition(this));
            bool submit = !panning && Reading;
            StopDrag();
            if (submit && Selected != null) Selected(Selection);
            e.Handled = true;
        }

        private void StopDrag()
        {
            down = null;
            if (IsMouseCaptured) ReleaseMouseCapture();
        }

        internal bool Navigate(Key key, bool shift)
        {
            if (down.HasValue || View.IsEmpty) return false;
            if (shift && Zoom > 1 && (key == Key.Left || key == Key.Right || key == Key.Up || key == Key.Down))
                Pan(new Vector(key == Key.Left ? -.1 : key == Key.Right ? .1 : 0,
                               key == Key.Up ? -.1 : key == Key.Down ? .1 : 0));
            else if (key == Key.Add || key == Key.OemPlus) Magnify(Zoom*2);
            else if (key == Key.Subtract || key == Key.OemMinus) Magnify(Zoom/2);
            else if (key == Key.D0 || key == Key.NumPad0) Reset();
            else if (Reading) return false;
            else if (Difference && (key == Key.Left || key == Key.Right)) SetThreshold(Threshold + (key == Key.Left ? -1 : 1));
            else if (Difference && (key == Key.Home || key == Key.End)) SetThreshold(key == Key.Home ? 0 : 100);
            else if (key == Key.Left || key == Key.Right) Position(Fraction + (key == Key.Left ? -.01 : .01));
            else if (key == Key.Home || key == Key.End) Position(key == Key.Home ? 0 : 1);
            else return false;
            return true;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!View.IsEmpty) Draw(dc, View, true);
        }

        private void Draw(DrawingContext dc, Rect view, bool interactive)
        {
            double x = view.X + view.Width*Fraction;
            Rect image = new Rect(view.X + view.Width*(.5 - center.X*Zoom),
                                  view.Y + view.Height*(.5 - center.Y*Zoom), view.Width*Zoom, view.Height*Zoom);
            var outline = new RectangleGeometry(view, 9, 9);
            dc.PushClip(outline);
            dc.DrawRectangle(dark, null, view);
            if (Difference)
            {
                dc.DrawImage(map.At(Threshold), image);
                if (interactive && view.Height > 90 && view.Width > 265)
                {
                    Badge(dc, view, firstLabel, false);
                    Badge(dc, view, secondLabel, true);
                }
            }
            else if (!Reading)
            {
                var target = Redaction.ContentRect(image.Width, image.Height, second.PixelWidth, second.PixelHeight);
                target.Offset(image.Left, image.Top);
                dc.DrawImage(second, target);
                if (Blend) dc.PushOpacity(Fraction);
                else dc.PushClip(new RectangleGeometry(new Rect(view.Left, view.Top, x-view.Left, view.Height)));
                dc.DrawImage(first, image);
                dc.Pop();
                if (!Blend)
                {
                    dc.DrawLine(new Pen(glass, 4), new Point(x, view.Top), new Point(x, view.Bottom));
                    dc.DrawLine(hair, new Point(x, view.Top), new Point(x, view.Bottom));
                    if (interactive && x-view.Left >= 20 && view.Right-x >= 20)
                    {
                        dc.PushTransform(new TranslateTransform(x, view.Y + view.Height/2));
                        dc.DrawEllipse(amber, new Pen(glass, 1.5), new Point(), 18, 18);
                        dc.DrawGeometry(null, new Pen(dark, 2) { LineJoin = PenLineJoin.Round }, arrows);
                        dc.Pop();
                    }
                }
                if (interactive && view.Height > 90 && view.Width > 265)
                {
                    if (Blend ? Fraction > 0 : x-view.Left > 136) Badge(dc, view, firstLabel, false);
                    if (Blend ? Fraction < 1 : view.Right-x > 136) Badge(dc, view, secondLabel, true);
                }
            }
            else dc.DrawImage(first, image);
            // If the user pans away, an off-screen OCR box must not dim the whole view.
            var visible = new Rect(center.X - .5 / Zoom, center.Y - .5 / Zoom, 1.0 / Zoom, 1.0 / Zoom);
            if (Reading && !Selection.IsEmpty && Selection.Width > 0 && Selection.Height > 0 &&
                visible.IntersectsWith(Selection))
            {
                var rect = new Rect(image.Left + Selection.X*image.Width, image.Top + Selection.Y*image.Height,
                                    Selection.Width*image.Width, Selection.Height*image.Height);
                dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(116, 0, 4, 12)), null, new CombinedGeometry(
                    GeometryCombineMode.Exclude, outline, new RectangleGeometry(rect)));
                dc.DrawRectangle(null, hair, rect);
                foreach (var p in new[] {rect.TopLeft, rect.TopRight, rect.BottomLeft, rect.BottomRight})
                    dc.DrawEllipse(amber, null, p, 3.5, 3.5);
            }
            dc.Pop();
            if (interactive) dc.DrawGeometry(null, new Pen(IsKeyboardFocused ? UI.Brush("FocusInk") : UI.Brush("Edge"),
                IsKeyboardFocused ? 2 : 1), outline);
        }

        // Render the crop at a stable size independent of window size and DPI.
        // No window title, raw metadata, draggable knob, reply or OCR text.
        internal BitmapSource Comparison(string mode)
        {
            if (Reading) throw new InvalidOperationException();
            var fit = Redaction.ContentRect(1536, 1344, first.PixelWidth, first.PixelHeight);
            int width = Math.Max(720, (int)Math.Ceiling(fit.Width)) + 48;
            int height = (int)Math.Ceiling(fit.Height) + 144;
            var page = new DrawingVisual();
            using (var dc = page.RenderOpen())
            {
                dc.DrawRectangle(UI.Brush("Slate"), null, new Rect(0,0,width,height));
                var view = new Rect((width-fit.Width)/2, 72, fit.Width, fit.Height);
                Draw(dc, view, false);
                var left = Caption(firstLabel, 25);
                var right = Caption(secondLabel, 25);
                left.SetForegroundBrush(amber, 0, 1);
                right.SetForegroundBrush(amber, 0, 1);
                dc.DrawText(left, new Point(26, 36 - left.Height/2));
                dc.DrawText(right, new Point(width - 26 - right.Width, 36 - right.Height/2));
                dc.DrawImage(UI.Logo(), new Rect(24,height-51,30,30));
                var title = Caption("CueReplay", 22);
                dc.DrawText(title, new Point(66, height - 36 - title.Height/2));
                string setting = Difference ? " " + Threshold : "  ·  " + firstLabel[0] + " " + (int)Math.Round(Fraction*100);
                var info = Caption(mode + setting + "%  ·  " + Zoom + "×", 21);
                dc.DrawText(info, new Point(width - 26 - info.Width, height - 36 - info.Height/2));
            }
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(page);
            bitmap.Freeze();
            return bitmap;
        }

        private FormattedText Caption(string text, int size)
        {
            return new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                type, size, UI.Brush("Light"), 1);
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new SurfacePeer(this);
        }

        private sealed class SurfacePeer : FrameworkElementAutomationPeer, IRangeValueProvider
        {
            private readonly ReviewSurface surface;
            internal SurfacePeer(ReviewSurface owner) : base(owner) { surface = owner; }
            protected override string GetClassNameCore() { return "ReviewSurface"; }
            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return IsReadOnly ? AutomationControlType.Image : AutomationControlType.Slider;
            }
            public override object GetPattern(PatternInterface pattern)
            {
                if (!IsReadOnly && pattern == PatternInterface.RangeValue) return this;
                return base.GetPattern(pattern);
            }
            public double Value { get { return surface.Fraction*100; } }
            public double Minimum { get { return 0; } }
            public double Maximum { get { return 100; } }
            public double SmallChange { get { return 1; } }
            public double LargeChange { get { return 10; } }
            // Difference has its own accessible slider. The image is no longer the wipe control.
            public bool IsReadOnly { get { return surface.Reading || surface.Difference; } }
            public void SetValue(double value)
            {
                if (!surface.IsEnabled) throw new ElementNotEnabledException();
                if (IsReadOnly) throw new InvalidOperationException();
                if (double.IsNaN(value) || value < 0 || value > 100) throw new ArgumentOutOfRangeException("value");
                surface.Position(value/100);
            }
        }

        private void Badge(DrawingContext dc, Rect view, string label, bool right)
        {
            var text = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                type, 13.5, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            text.SetForegroundBrush(amber, 0, 1);
            double x = right ? view.Right - text.Width - 34 : view.Left + 14;
            double y = view.Bottom - 43;
            dc.DrawRoundedRectangle(glass, null, new Rect(x, y, text.Width+20, 29), 6, 6);
            dc.DrawText(text, new Point(x + 10, y + (29-text.Height)/2));
        }
    }
}
