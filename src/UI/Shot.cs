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
        private readonly Grid photo;
        private readonly Image image;
        private readonly Border drag, region;
        private Rect selection = Rect.Empty;
        private readonly Border header;
        private Point? start;
        private Rect area;
        private readonly int index;
        private bool masking;
        public event Action<int> Select;
        public event Action<int> Enlarge;
        public event Action<Rect> BoxDrawn;

        public Shot(int i)
        {
            index = i;
            Margin = new Thickness(5, 0, 5, 0);
            CornerRadius = new CornerRadius(9);
            BorderThickness = new Thickness(2);
            Background = UI.Brush("Harbor");
            Focusable = true;
            Cursor = Cursors.Hand;
            var panel = new DockPanel();
            header = new Border { Padding = new Thickness(12, 6, 12, 6), CornerRadius = new CornerRadius(6,6,0,0) };
            DockPanel.SetDock(header, Dock.Top);
            var row = new DockPanel();
            label = new TextBlock { Text = ((char)('A'+i)).ToString(), Foreground = Brushes.White,
                FontSize = 17, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            stamp = new TextBlock { Foreground = Brushes.White, FontSize = 15,
                FontFamily = new FontFamily("Bahnschrift, Segoe UI"), Margin = new Thickness(12,0,0,0),
                VerticalAlignment = VerticalAlignment.Center };
            action = new TextBlock { Foreground = Brushes.White, FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            row.Children.Add(label); row.Children.Add(stamp); row.Children.Add(action);
            header.Child = row; panel.Children.Add(header);
            photo = new Grid { ClipToBounds = true, Background = UI.Brush("Harbor") };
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
            photo.SizeChanged += delegate { DrawSelection(); };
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
            GotKeyboardFocus += delegate { BorderBrush = UI.Brush("Amber"); };
            LostKeyboardFocus += delegate { BorderBrush = header.Background; };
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
            header.Background = UI.Brush(selected ? "Blue" : "Harbor");
            BorderBrush = IsKeyboardFocused ? UI.Brush("Amber") : header.Background;
            action.Text = selected ? verb : "";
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
                if (e.ClickCount >= 2) Enlarge(index); else Select(index);
            }
            else
            {
                start = pos;
                photo.CaptureMouse();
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
