using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal enum MarkKind { Arrow, Box, Step, Cover }

    // Pixel coordinates belong to the rendered canvas, never to the desktop.
    // Switching between card and single-frame views keeps their histories separate.
    internal sealed class MarkSheet
    {
        internal const int Limit = 64;
        private struct Mark
        {
            public MarkKind Kind;
            public Point From, To;
            public int Color;
        }

        private readonly List<Mark> edits = new List<Mark>();
        private int count, exported;
        internal int Count { get { return count; } }
        internal bool Unsent { get { return count>0 && count!=exported; } }
        internal void Delivered() { exported=count; }
        internal bool CanRedo { get { return count < edits.Count; } }
        internal BitmapSource Source { get; private set; }
        internal int Width { get { return Source.PixelWidth; } }
        internal int Height { get { return Source.PixelHeight; } }
        private double Unit { get { return Math.Max(Width, Height) / 1000.0; } }
        internal static readonly Color[] Colors = {
            Color.FromRgb(255, 205, 100), Color.FromRgb(100, 236, 226), Color.FromRgb(255, 130, 147)
        };

        internal MarkSheet(BitmapSource source) { Source = source; }
        internal void SetCaption(BitmapSource replacement)
        {
            // Changing only the text must never move a mask relative to the picture.
            if (replacement.PixelWidth != Width || replacement.PixelHeight != Height)
                throw new ArgumentException("The canvas dimensions changed.");
            if (replacement!=Source) exported=-1;
            Source = replacement;
        }

        internal Point Clamp(Point p)
        {
            return new Point(Math.Max(0, Math.Min(Width, p.X)), Math.Max(0, Math.Min(Height, p.Y)));
        }

        internal bool Add(MarkKind kind, Point from, Point to, int color)
        {
            if (count == Limit || color < 0 || color >= Colors.Length) return false;
            from = Clamp(from); to = Clamp(to);
            if (kind == MarkKind.Arrow && (to-from).Length < Unit*7) return false;
            if ((kind == MarkKind.Box || kind == MarkKind.Cover) &&
                (Math.Abs(from.X-to.X) < Math.Min(1,Unit) || Math.Abs(from.Y-to.Y) < Math.Min(1,Unit))) return false;
            if (CanRedo)
            {
                if (exported>count) exported=-1;
                edits.RemoveRange(count, edits.Count-count);
            }
            edits.Add(new Mark { Kind = kind, From = from, To = to, Color = color });
            count++;
            return true;
        }

        internal void Undo() { if (count > 0) count--; }
        internal void Redo() { if (CanRedo) count++; }

        internal BitmapSource Flatten()
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) Draw(dc);
            var result = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
            result.Render(visual);
            result.Freeze();
            return result;
        }

        internal void Draw(DrawingContext dc, MarkKind kind = MarkKind.Arrow, Point? from = null,
                           Point? to = null, int color = 0)
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, Width, Height)));
            dc.DrawImage(Source, new Rect(0, 0, Width, Height));
            int step = 0;
            for (int i = 0; i < count; i++)
            {
                if (edits[i].Kind == MarkKind.Step) step++;
                DrawOne(dc, edits[i], step);
            }
            if (from.HasValue && to.HasValue && count < Limit)
                DrawOne(dc, new Mark { Kind = kind, From = Clamp(from.Value), To = Clamp(to.Value), Color = color }, step+1);
            dc.Pop();
        }

        private static Pen Stroke(Brush brush, double thickness)
        {
            return new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        }

        private void DrawOne(DrawingContext dc, Mark m, int step)
        {
            var a = m.From; var b = m.To;
            double u = Unit;
            var ink = new SolidColorBrush(Colors[m.Color]);
            var edge = new SolidColorBrush(Color.FromRgb(12,22,36));
            if (m.Kind == MarkKind.Cover)
            {
                // Expand into whole pixels. No translucent blur or undo information
                // is embedded in the saved image.
                var box = new Rect(a,b);
                dc.DrawRectangle(Brushes.Black, null, new Rect(
                    new Point(Math.Floor(box.Left)-1, Math.Floor(box.Top)-1),
                    new Point(Math.Ceiling(box.Right)+1, Math.Ceiling(box.Bottom)+1)));
            }
            else if (m.Kind == MarkKind.Step)
            {
                double r = Math.Min(16*u, Math.Min(Width,Height)/2.0);
                var at = new Point(Math.Max(r, Math.Min(Width-r, b.X)), Math.Max(r, Math.Min(Height-r, b.Y)));
                dc.DrawEllipse(ink, Stroke(edge, 2.5*u), at, r, r);
                var number = new FormattedText(step.ToString(CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(
                    (FontFamily)Application.Current.FindResource("Face"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
                    Math.Max(.1,r*1.1), edge, 1.0);
                dc.DrawText(number, new Point(at.X-number.Width/2,at.Y-number.Height/2));
            }
            else if (m.Kind == MarkKind.Box)
            {
                var rect = new Rect(a,b);
                dc.DrawRoundedRectangle(null,Stroke(edge,6.5*u),rect,5*u,5*u);
                dc.DrawRoundedRectangle(null,Stroke(ink,3.5*u),rect,5*u,5*u);
            }
            else
            {
                Vector direction = b-a;
                if (direction.Length < 1e-6) return;
                double head = Math.Min(direction.Length*.6, 26*u);
                direction.Normalize();
                Vector side = new Vector(-direction.Y,direction.X);
                Point neck = b-direction*head;
                Point basePoint = neck+direction*head*.18;
                var arrow = new StreamGeometry();
                using (var path = arrow.Open())
                {
                    path.BeginFigure(b,true,true);
                    path.LineTo(neck + side*head*.48,true,false);
                    path.LineTo(basePoint + side*3.5*u,true,false);
                    path.LineTo(a+side*2.8*u,true,false);
                    path.LineTo(a-side*2.8*u,true,false);
                    path.LineTo(basePoint - side*3.5*u,true,false);
                    path.LineTo(neck - side*head*.48,true,false);
                }
                dc.DrawGeometry(ink,Stroke(edge,1.8*u),arrow);
            }
        }
    }
}
