using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed class Shot : Border
    {
        private readonly TextBlock label, stamp, action;
        private readonly Button bookmark;
        private readonly Grid photo;
        private readonly Image image;
        private readonly Border drag, region;
        private Rect selection = Rect.Empty;
        private readonly Border header, chip, focusRing;
        private bool current;
        private Point? start;
        internal bool Drawing { get { return start.HasValue; } }
        internal void CancelDrawing()
        {
            start = null;
            if (photo.IsMouseCaptured) photo.ReleaseMouseCapture();
            drag.Visibility = Visibility.Collapsed;
        }
        private Rect area;
        private readonly int index;
        private bool masking;
        public event Action<int> Select;
        public event Action<int> Bookmark;
        public event Action<int> Enlarge;
        public event Action<Rect> BoxDrawn;

        public Shot(int i)
        {
            index = i;
            Margin = new Thickness(6, 0, 6, 0);
            CornerRadius = new CornerRadius(11);
            BorderThickness = new Thickness(1.5);
            SetResourceReference(BackgroundProperty, "Chrome");
            Focusable = true;
            FocusVisualStyle = null;
            Cursor = Cursors.Hand;
            var panel = new DockPanel();
            header = new Border { Padding = new Thickness(10, 7, 12, 7), CornerRadius = new CornerRadius(9,9,0,0) };
            DockPanel.SetDock(header, Dock.Top);
            var row = new DockPanel();
            label = new TextBlock { Text = ((char)('A'+i)).ToString(), FontSize = 12, FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            chip = new Border { Width = 21, Height = 20, Child = label, CornerRadius = new CornerRadius(5) };
            stamp = new TextBlock { FontSize = 13.5,
                FontFamily = (FontFamily)Application.Current.FindResource("Numbers"), Margin = new Thickness(10,0,0,0),
                VerticalAlignment = VerticalAlignment.Center };
            action = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right };
            // Focus can move between A, B and C independently of the active time selection.
            focusRing = new Border { Child = chip, CornerRadius = new CornerRadius(9), Margin = new Thickness(-4),
                BorderThickness = new Thickness(2), Padding = new Thickness(2) };
            bookmark = UI.Button(null,"Plain",() => { if (Bookmark != null) Bookmark(index); });
            bookmark.IsTabStop = false;
            bookmark.Focusable = false;
            bookmark.MinHeight=26;
            bookmark.MinWidth=28;
            bookmark.Padding = new Thickness(5,1,5,1);
            bookmark.Margin = new Thickness(5,-3,-6,-3);
            bookmark.FontSize = 12;
            bookmark.FontWeight = FontWeights.SemiBold;
            DockPanel.SetDock(bookmark,Dock.Right);
            row.Children.Add(focusRing); row.Children.Add(stamp); row.Children.Add(bookmark); row.Children.Add(action);
            header.Child = row; panel.Children.Add(header);
            photo = new Grid { ClipToBounds = true, Background = UI.Brush("Stage") };
            image = new Image { Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            drag = new Border { Background = Brushes.Black, BorderThickness = new Thickness(1),
                BorderBrush = UI.Brush("Amber"), HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed,
                IsHitTestVisible = false };
            region = new Border { BorderBrush = UI.Brush("Amber"), BorderThickness = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            photo.Children.Add(image); photo.Children.Add(region); photo.Children.Add(drag);
            photo.SizeChanged += delegate
            {
                photo.Clip = new RectangleGeometry(new Rect(0, -10, photo.ActualWidth, photo.ActualHeight+10), 9, 9);
                DrawSelection();
            };
            panel.Children.Add(photo);
            Child = panel;
            MouseLeftButtonDown += Begin;
            MouseMove += MoveDrag;
            MouseLeftButtonUp += End;
            LostMouseCapture += delegate { start = null; drag.Visibility = Visibility.Collapsed; };
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter || e.Key == Key.Space)
                {
                    if (e.Key == Key.Space) Select(index); else Enlarge(index);
                    e.Handled = true;
                }
            };
            GotKeyboardFocus += delegate { Edge(); };
            LostKeyboardFocus += delegate { Edge(); };
            MouseEnter += delegate { Edge(); };
            MouseLeave += delegate { Edge(); };
        }

        public void SetBookmark(int position, bool visible, bool chinese)
        {
            UI.Visible(bookmark,visible);
            bool saved = position >= 0;
            Glyph.Set(bookmark,saved ? "kept" : "bookmark");
            bookmark.Content = saved ? (position+1).ToString() : null;
            bookmark.Foreground = UI.Brush(saved ? "Sea" : "Dim");
            bookmark.Background = saved ? UI.Brush("SeaWash") : Brushes.Transparent;
            string title = saved ? chinese ? "打开第 "+(position+1)+" 步" : "Open step "+(position+1) :
                chinese ? "收藏这帧到步骤单" : "Bookmark this frame";
            bookmark.ToolTip = title;
            AutomationProperties.SetName(bookmark,label.Text+"  "+title);
            AutomationProperties.SetHelpText(this,visible ? title+"   M" : "");
        }

        private void Edge()
        {
            focusRing.BorderBrush = IsKeyboardFocused ? UI.Brush("FocusInk") : Brushes.Transparent;
            BorderBrush = UI.Brush(current ? "AccentBorder" : IsMouseOver ? "Dim" : "Rule");
        }

        public double FittedHeight(double width)
        {
            return image.Source == null || image.Source.Width <= 0 ? 0 :
                Math.Max(0,width) * image.Source.Height / image.Source.Width;
        }

        public void Load(BitmapSource source, string time)
        {
            image.Source = source;
            stamp.Text = time;
            DrawSelection();
            AutomationProperties.SetName(this, label.Text + " " + time);
        }

        private void DrawSelection()
        {
            var source = image.Source as BitmapSource;
            var content = source == null ? Rect.Empty :
                Redaction.ContentRect(photo.ActualWidth,photo.ActualHeight,source.PixelWidth,source.PixelHeight);
            if (selection.IsEmpty || content.IsEmpty) { UI.Visible(region,false); return; }
            region.Margin = new Thickness(content.Left+selection.Left*content.Width,content.Top+selection.Top*content.Height,0,0);
            region.Width = selection.Width * content.Width;
            region.Height = selection.Height * content.Height;
            UI.Visible(region,true);
        }

        public void SetState(bool selected, bool edit, string verb, bool finding, Rect activeRegion)
        {
            selection = activeRegion;
            DrawSelection();
            masking = edit || finding;
            drag.Background = finding ? new SolidColorBrush(Color.FromArgb(48,255,206,98)) : Brushes.Black;
            current = selected;
            header.Background = UI.Brush(selected ? "AccentWash" : "Chrome");
            chip.Background = UI.Brush(selected ? "Amber" : "Raised");
            label.Foreground = UI.Brush(selected ? "OnAmber" : "Muted");
            stamp.Foreground = UI.Brush(selected ? "Harbor" : "Muted");
            action.Foreground = UI.Brush("Accent");
            Edge();
            action.FontWeight = FontWeights.SemiBold;
            action.Text = selected ? verb : "";
            AutomationProperties.SetItemStatus(this, action.Text);
            Cursor = masking ? Cursors.Cross : Cursors.Hand;
        }

        private void Begin(object sender, MouseButtonEventArgs e)
        {
            var pos = e.GetPosition(photo);
            var source = (BitmapSource)image.Source;
            area = Redaction.ContentRect(photo.ActualWidth, photo.ActualHeight,
                                          source.PixelWidth, source.PixelHeight);
            if (!masking || !area.Contains(pos))
            {
                if (e.ClickCount >= 2) Enlarge(index);
                else { Focus(); Select(index); }
            }
            else
            {
                if (photo.CaptureMouse()) start = pos;
            }
            e.Handled = true;
        }

        private Rect DragRect(Point pos)
        {
            var rect = new Rect(start.Value, pos);
            rect.Intersect(area);
            return rect;
        }

        private void MoveDrag(object sender, MouseEventArgs e)
        {
            if (!start.HasValue || !photo.IsMouseCaptured) return;
            var rect = DragRect(e.GetPosition(photo));
            if (rect.IsEmpty) return;
            drag.Margin = new Thickness(rect.Left, rect.Top, 0, 0);
            drag.Width = rect.Width;
            drag.Height = rect.Height;
            drag.Visibility = Visibility.Visible;
        }

        private void End(object sender, MouseButtonEventArgs e)
        {
            if (!start.HasValue) return;
            var rect = DragRect(e.GetPosition(photo));
            photo.ReleaseMouseCapture();
            if (rect.Width >= 4 && rect.Height >= 4)
                BoxDrawn(new Rect((rect.X - area.X) / area.Width, (rect.Y - area.Y) / area.Height,
                              rect.Width / area.Width, rect.Height / area.Height));
            e.Handled = true;
        }
    }
}
