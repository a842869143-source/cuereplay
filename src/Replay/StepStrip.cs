using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    // The clipboard receives one self-contained picture. Measure each caption
    // first so long Chinese/English labels are never clipped to one line.
    internal static class StepStrip
    {
        private const int Width = 900, Gutter = 36, Space = Width - 2*Gutter;
        private static FormattedText Label(string value, double size, Brush ink, bool bold, int width)
        {
            var type = new Typeface((FontFamily)Application.Current.FindResource("Face"),
                FontStyles.Normal,bold ? FontWeights.SemiBold : FontWeights.Normal,FontStretches.Normal);
            return new FormattedText(value,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,type,size,ink,1) {
                MaxTextWidth = width
            };
        }

        internal static BitmapSource Render(StepDocument doc)
        {
            var panel = new DrawingVisual();
            var ink = Brushes.White;
            var paper = UI.Brush("Slate");
            var accent = UI.Brush("Amber");
            double y = 30;
            using (var dc = panel.RenderOpen())
            {
                var title = Label(doc.Title,35,ink,true,Space);
                dc.DrawText(title,new Point(Gutter,y));
                y += Math.Ceiling(title.Height)+18;
                for (int i=0;i<doc.Pages.Length;i++)
                {
                    var page = doc.Pages[i];
                    var counter = Label((i+1).ToString("00"),23,UI.Brush("OnAmber"),true,46);
                    dc.DrawRoundedRectangle(accent,null,new Rect(Gutter,y,53,38),8,8);
                    dc.DrawText(counter,new Point(Gutter+(53-counter.Width)/2,y+(38-counter.Height)/2));
                    var stamp = Label(page.Stamp,23,UI.Brush("Light"),false,Space-80);
                    dc.DrawText(stamp,new Point(Gutter+70,y+(38-stamp.Height)/2));
                    y += 52;
                    var image = page.Picture;
                    int height = Math.Max(96,Math.Min(736,(int)Math.Round(Space * (double)image.PixelHeight / image.PixelWidth)));
                    Rect frame = Redaction.ContentRect(Space,height,image.PixelWidth,image.PixelHeight);
                    frame.Offset(Gutter,y);
                    dc.DrawRectangle(UI.Brush("Stage"),null,new Rect(Gutter,y,Space,height));
                    dc.DrawImage(image,frame);
                    y += height;
                    if (page.Note.Length>0)
                    {
                        var body = Label(page.Note,25,ink,false,Space);
                        dc.DrawText(body,new Point(Gutter,y+13));
                        y += Math.Ceiling(body.Height)+13;
                    }
                    y += 36;
                }
                dc.DrawImage(UI.Logo(),new Rect(Gutter,y,29,29));
                dc.DrawText(Label("CueReplay",20,UI.Brush("Light"),true,Space-60),new Point(Gutter+40,y));
                y += 60;
            }
            if (y > 15500) throw new InvalidOperationException();
            var result = new DrawingVisual();
            using (var draw = result.RenderOpen())
            {
                draw.DrawRectangle(paper,null,new Rect(0,0,Width,y));
                draw.DrawDrawing(panel.Drawing);
            }
            var bitmap = new RenderTargetBitmap(Width,(int)y,96,96,PixelFormats.Pbgra32);
            bitmap.Render(result);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
