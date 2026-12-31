using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // A scripted walkthrough of the actual WPF board using the original practice data.
    // The locator is drawn into the output bitmap. No real mouse or keyboard is used.
    internal sealed partial class Studio
    {
        private const int W = 1024, H = 622;
        private int slide;
        private string folder;
        private readonly Geometry pointer = Geometry.Parse("M0,0 L2,23 L8,17 L13,27 L18,24 L13,15 L22,14 Z");

        private static Point Between(Point a, Point b, double fraction)
        {
            return a + (b-a) * (fraction * fraction * (3 - 2*fraction));
        }

        private void Scene(Point pos, int ticks, int click = 0, Window view = null)
        {
            var root = (FrameworkElement)(view ?? Main).Content;
            if (view == null) FitContents(H,W);
            root.UpdateLayout();
            root.Measure(new Size(W,H));
            root.Arrange(new Rect(0,0,W,H));
            root.UpdateLayout();
            var screen = new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
            screen.Render(root);
            if (pos.X >= 0)
            {
                var overlay = new DrawingVisual();
                using (var g = overlay.RenderOpen())
                {
                    g.PushTransform(new TranslateTransform(Math.Round(pos.X),Math.Round(pos.Y)));
                    if (click > 0) g.DrawEllipse(new SolidColorBrush(Color.FromArgb(60,255,202,76)),
                        new Pen(UI.Brush("Amber"),2),new Point(0,0),click,click);
                    g.DrawGeometry(Brushes.White,new Pen(UI.Brush("Slate"),2) { LineJoin=PenLineJoin.Round },pointer);
                    g.Pop();
                }
                screen.Render(overlay);
            }
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(screen));
            using (var output = File.Create(Path.Combine(folder,"frame-" + slide.ToString("D3") + ".png")))
                png.Save(output);
            File.AppendAllText(Path.Combine(folder,"frames.txt"),
                "file 'frame-" + slide.ToString("D3") + ".png'\n" +
                "duration " + (ticks / 10.0).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture) + "\n");
            slide++;
        }

        private Point Locate(FrameworkElement c, double x, double y)
        {
            return c.TranslatePoint(new Point(c.ActualWidth*x,c.ActualHeight*y),(FrameworkElement)Main.Content);
        }

        private void Glide(Point a, Point b, int steps)
        {
            for (int i=1; i<=steps; i++) Scene(Between(a,b,(double)i/steps),1);
        }

        public void Walkthrough()
        {
            foreach(bool zh in new[]{false,true})
            {
                slide=0;
                folder="build/tour-"+(zh?"zh":"en");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"frames.txt"),"");
                prefs.Chinese=zh;
                timing.Observe(Mic.NotRunning,0,60);
                Demo();
                Language();
                var hide=new Point(-1,-1);
                Scene(hide,11);
                var rail=Find<Border>("Rail");
                var old=Locate(rail,7.5/13,.5);
                var start=Locate(rail,2.5/13,.5);
                PreviewAt(rail.ActualWidth*7.5/13);
                Scene(old,6);
                HidePreview();
                Scene(old,2,10);
                for(int i=6;i>=2;i--)
                {
                    MoveTo(i);
                    Scene(Locate(rail,(i+.5)/13,.5),1);
                }
                Scene(start,5);
                var action=Locate(Btn("FindArea"),.65,.55);
                Glide(start,action,6);
                Scene(action,1,12);
                ToggleArea();
                Scene(action,3,19);
                var box=new Rect(.37,.26,.23,.37);
                var photo=(Grid)((DockPanel)shots[1].Child).Children[1];
                var drag=(Border)photo.Children[2];
                var image=(BitmapSource)((Image)photo.Children[0]).Source;
                var area=Redaction.ContentRect(photo.ActualWidth,photo.ActualHeight,image.PixelWidth,image.PixelHeight);
                var corner=new Point(area.Left+area.Width*box.X,area.Top+area.Height*box.Y);
                var from=photo.TranslatePoint(corner,(FrameworkElement)Main.Content);
                var to=from+new Vector(area.Width*box.Width,area.Height*box.Height);
                drag.Margin=new Thickness(corner.X,corner.Y,0,0);
                Glide(action,from,6);
                Scene(from,2,9);
                for(int i=1;i<=8;i++)
                {
                    double f=i/8.0;
                    var pos=Between(from,to,f);
                    drag.Width=pos.X-from.X;
                    drag.Height=pos.Y-from.Y;
                    drag.Visibility=Visibility.Visible;
                    Scene(pos,1);
                }
                drag.Visibility=Visibility.Collapsed;
                UseBox(box);
                Scene(to,3,15);
                Scene(hide,14);
                if(options!=null && options.Length>1)
                {
                    var cycle=Locate(Btn("Alternative"),.60,.55);
                    Glide(to,cycle,5);
                    NextArea();
                    Scene(cycle,3,16);
                    Scene(hide,11);
                }
                var inspect = Locate(Btn("Compare"),.48,.48);
                Scene(inspect,3,12);
                using (var tool = CreateInspector(false))
                {
                    Scene(hide,8,0,tool.Box);
                    var surface=tool.Surface;
                    var view=surface.View;
                    var root=(FrameworkElement)tool.Box.Content;
                    for (int i=0; i<=22; i++)
                    {
                        double fraction=.5+.26*Math.Sin(i*Math.PI/11);
                        surface.Position(fraction);
                        var grip=surface.TranslatePoint(new Point(view.Left+fraction*view.Width,view.Top+view.Height/2),root);
                        Scene(grip,1,0,tool.Box);
                    }
                    surface.SetBlend(true);
                    Scene(hide,11,0,tool.Box);
                    surface.SetBlend(false);
                    surface.Reset();
                    Scene(hide,5,0,tool.Box);
                    var difference=(Button)tool.Box.FindName("Difference");
                    var key=difference.TranslatePoint(new Point(difference.ActualWidth/2,difference.ActualHeight/2),root);
                    Scene(key,3,12,tool.Box);
                    surface.SetDifference();
                    Scene(hide,19,0,tool.Box);
                }
                Scene(hide,6);
                var open=Locate(Btn("Steps"),.55,.55);
                Scene(open,4,13);
                var desk=new StepWindow(prefs,board,cover,steps,board.Picks[1],()=>true);
                var pane=(FrameworkElement)desk.Box.Content;
                Scene(hide,8,0,desk.Box);
                var memo=(TextBox)desk.Box.FindName("Note");
                Scene(memo.TranslatePoint(new Point(21,17),pane),3,12,desk.Box);
                var pieces=zh ? new[] { "右侧", "出现挡板，", "跟着", "白箭头", "向左靠。" } :
                    new[] { "Move ", "left ", "as the ", "shutter ", "starts ", "closing." };
                foreach (var piece in pieces)
                {
                    memo.AppendText(piece);
                    Scene(hide,2,0,desk.Box);
                }
                var save=(Button)desk.Box.FindName("Save");
                Scene(save.TranslatePoint(new Point(save.ActualWidth*.6,16),pane),11,0,desk.Box);
                desk.Box.Close();
                File.AppendAllText(Path.Combine(folder,"frames.txt"),"file 'frame-"+(slide-1).ToString("D3")+".png'\n");
                Console.WriteLine("Rendered {0} practice snapshots.",slide);
            }
        }
    }
}
