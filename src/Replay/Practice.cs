using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace CueReplay
{
    // Static embedded canyon with a procedural flight and gate. No desktop capture.
    internal static class Practice
    {
        public static Board Create()
        {
            var frames = new Frame[13];
            using (var canyon = Landscape())
                for (int i = 0; i < frames.Length; i++)
                    using (var bmp = Scene(i / 12f, canyon)) frames[i] = Frame.FromImage(bmp, i * 400);
            var board = new Board(frames, 4800, false);
            board.Picks[0] = 0;
            board.Picks[1] = 7;
            return board;
        }

        private static Color C(string hex) { return ColorTranslator.FromHtml("#" + hex); }

        private static void Shape(Graphics g, string color, params float[] values)
        {
            var points = new PointF[values.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(values[i * 2], values[i * 2 + 1]);
            using (var brush = new SolidBrush(C(color))) g.FillPolygon(brush, points);
        }

        private static void Glow(Graphics g, float x, float y, float radius, Color light)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - radius, y - radius, radius * 2, radius * 2);
                using (var b = new PathGradientBrush(path))
                {
                    b.CenterColor = light;
                    b.SurroundColors = new[] { Color.FromArgb(0, light) };
                    g.FillPath(b, path);
                }
            }
        }

        private static void Gate(Graphics g, float x, float y, float radius, float t)
        {
            var saved = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(-7 + 13 * t);
            Color active = C(t < .42 ? "69F9E4" : t < .82 ? "FFD555" : "FF6A49");
            var ring = new RectangleF(-radius, -radius, radius * 2, radius * 2);
            using (var basePen = new Pen(C("102947"), radius * .153f))
            using (var edge = new Pen(C("52718D"), radius * .119f))
            using (var strip = new Pen(active, radius * .067f))
            using (var white = new Pen(C("FFFAE2"), radius * .017f))
            {
                g.DrawEllipse(basePen, ring);
                for (int i = 0; i < 10; i++)
                {
                    g.DrawArc(edge, ring, i*36, 34);
                    g.DrawArc(strip, ring, i*36 + 1, 32);
                    g.DrawArc(white, ring, i*36 + 1, 23);
                }
            }
            float start = Math.Max(-radius * .7f, radius * (1.4f - 2.1f * t));
            if (t > .24f)
            {
                using (var clip = new GraphicsPath())
                {
                    clip.AddEllipse(ring);
                    var state = g.Save();
                    g.SetClip(clip);
                    var blocked = new RectangleF(start, -radius, radius * 2, radius * 2);
                    using (var b = new SolidBrush(Color.FromArgb(108, C("FC5434"))))
                    using (var p = new Pen(Color.FromArgb(133, C("FFAE57")), 6))
                    using (var edge = new Pen(C("FFF199"), 5))
                    {
                        g.FillRectangle(b, blocked);
                        g.SetClip(blocked, CombineMode.Intersect);
                        for (float n = -radius; n < 2*radius; n += 27)
                            g.DrawLine(p, n, radius, n+radius, -radius);
                        g.DrawLine(edge, start, -radius, start, radius);
                    }
                    g.Restore(state);
                }
            }
            for (int i = 0; i < 3; ++i)
            {
                float a = -radius * .55f + i * radius * .19f;
                float d = radius * .13f;
                Shape(g, "233B55", a-2,3, a+d,-d, a+d*1.6f+1,-d+3, a+d*.6f+1,3, a+d*1.6f+1,d+3, a+d,d+3);
                Shape(g, "FCFFE3", a,0, a+d,-d, a+d*1.6f,-d, a+d*.6f,0, a+d*1.6f,d, a+d,d);
            }
            Glow(g, 0, -radius, radius * .4f, Color.FromArgb(150, active));
            g.Restore(saved);
        }

        private static void Craft(Graphics g, float x, float y, float angle)
        {
            var saved = g.Save();
            g.TranslateTransform(x,y);
            g.RotateTransform(angle);
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = g.Save();
                g.ScaleTransform(side,1);
                Shape(g, "14223A", 1,-46, 43,-3, 173,46, 163,54, 85,40, 65,56, 34,46, 13,53, -1,48);
                Shape(g, "BFD7DD", 8,-31, 42,-8, 176,44, 83,33, 14,13);
                Shape(g, "FDF6DE", 8,-31, 41,-8, 142,31, 55,17, 17,2);
                Shape(g, "F96931", 68,2, 96,13, 127,39, 98,35);
                Shape(g, "FD4723", 153,35, 180,22, 175,45, 157,44);
                Shape(g, "FDF6DE", 32,22, 50,-29, 62,-25, 66,42);
                Shape(g, "F66933", 48,-22, 53,-43, 63,-38, 62,-18);
                Shape(g, "567486", 34,27, 57,13, 66,42, 47,41);
                Shape(g, "16304C", 31,24, 70,28, 64,47, 31,44);
                Shape(g, "375875", 70,32, 93,36, 81,40, 70,40);
                Shape(g, "DD4523", 115,32, 134,34, 146,40, 129,39);
                Shape(g, "E8AA65", 44,3, 55,-19, 58,-14, 55,9);
                Shape(g, "61EAF4", 39,29, 63,31, 60,40, 39,38);
                Glow(g, 49,37, 36, Color.FromArgb(220, C("83FAFF")));
                using (var p = new Pen(Color.FromArgb(123, C("A1F8FF")), 5))
                    g.DrawLine(p, 48,40, 93,200);
                g.Restore(wing);
            }
            Shape(g, "FCF3DE", -18,18, -14,-35, 0,-58, 15,-35, 21,18, 0,54);
            Shape(g, "14334C", -11,-13, 0,-38, 11,-13, 14,11, -14,11);
            Shape(g, "49809B", -9,-12, 0,-34, 1,-29, -5,8, -12,8);
            Shape(g, "FF6427", -17,22, 0,28, 20,21, 4,50, -6,50);
            g.Restore(saved);
        }

        private static Bitmap Landscape()
        {
            using (var stream = UI.Resource("Canyon.jpg"))
            using (var source = Image.FromStream(stream))
                return new Bitmap(source, 960, 540);
        }

        public static Bitmap Scene(float t)
        {
            using (var canyon = Landscape()) return Scene(t, canyon);
        }

        private static Bitmap Scene(float t, Bitmap canyon)
        {
            var bmp = new Bitmap(960, 540, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImageUnscaled(canyon,0,0);
                Gate(g, 461-178*t*t, 226+39*t, 69+146*t*t, t);
                Craft(g, 459+t*126, 374-t*21, -7+t*28);
                using (var dark = new SolidBrush(Color.FromArgb(190,C("102943"))))
                using (var font = new Font("Bahnschrift", 20, FontStyle.Bold,GraphicsUnit.Pixel))
                using (var text = new SolidBrush(C("FDF6DE")))
                {
                    g.FillRectangle(dark,24,24,145,39);
                    g.DrawString("Gate   03 / 06",font,text,34,32);
                    for (int i=0;i<5;i++)
                        Shape(g,i<5-(int)(t*4)?"FFF2B7":"3D5774", 794+i*25, 49, 802+i*25,29, 822+i*25,29, 814+i*25,49);
                    if (t > .84f) {
                        g.FillRectangle(dark, 705, 185, 224, 49);
                        g.DrawString("Gate missed",font,text,749,198);
                    }
                }
            }
            return bmp;
        }
    }
}
