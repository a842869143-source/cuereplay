using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace CueReplay
{
    // Original practice scene. All geometry is drawn here. It never samples the desktop.
    internal static class Practice
    {
        public static Board Create()
        {
            var frames = new Frame[13];
            for (int i = 0; i < frames.Length; i++)
                using (var bmp = Scene(i / 12f)) frames[i] = Frame.FromImage(bmp, i * 400);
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

        private static void Wall(Graphics g, float x, float y, float scale, bool flip)
        {
            var saved = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(flip ? -scale : scale, scale);
            Shape(g, "152E53", -120,400, -100,60, -22,-22, 49,-40, 138,-15, 146,50, 218,74, 240,180, 293,232, 305,370);
            Shape(g, "446387", -20,-20, 51,-40, 138,-15, 146,50, 107,78, 111,164, 60,216, 84,81, 26,63);
            Shape(g, "7197A9", 138,-15, 146,50, 107,78, 115,27);
            Shape(g, "E4B698", 51,-40, 138,-15, 119,-8, 72,-14, 11,6, -44,-1);
            Shape(g, "2D5379", 146,50, 218,74, 240,180, 293,232, 260,244, 188,216, 187,157, 142,133);
            Shape(g, "6284A2", 147,51, 218,74, 189,81, 146,70);
            Shape(g, "102949", -74,272, 18,245, 87,295, 154,236, 230,245, 280,310, 340,342, 364,411, -100,410);
            Shape(g, "2C496A", 72,300, 154,236, 233,246, 176,248, 120,323, 64,398);
            for (int i = 0; i < 12; i++)
            {
                float xx = -34 + i * 10;
                float s = (float)(8 + (i * 23) % 35);
                Shape(g, "193C58", xx-8,-24, xx,-25-s, xx+9,-24);
            }
            g.Restore(saved);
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
                Shape(g, "61EAF4", 39,29, 63,31, 60,40, 39,38);
                Glow(g, 49,37, 36, Color.FromArgb(220, C("83FAFF")));
                using (var p = new Pen(Color.FromArgb(123, C("A1F8FF")), 5))
                    g.DrawLine(p, 48,40, 93,200);
                g.Restore(wing);
            }
            Shape(g, "FCF3DE", -18,18, -14,-35, 0,-58, 15,-35, 21,18, 0,54);
            Shape(g, "14334C", -11,-13, 0,-38, 11,-13, 14,11, -14,11);
            Shape(g, "FF6427", -17,22, 0,28, 20,21, 4,50, -6,50);
            g.Restore(saved);
        }

        public static Bitmap Scene(float t) { return Scene(t, false); }
        internal static Bitmap Scene(float t, bool backdrop)
        {
            const int w = 960, h = 540;
            var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var sky = new LinearGradientBrush(new Rectangle(0,0,w,330),C("6498D4"),C("FFE7BC"),90f))
                    g.FillRectangle(sky,0,0,w,330);
                Glow(g, 681,133,218,Color.FromArgb(248,C("FFDC91")));
                using (var sun = new SolidBrush(C("FFF6CC"))) g.FillEllipse(sun,639,92,85,85);
                Shape(g, "F6D6BD", 8,157, 159,121, 260,155, 355,153, 499,180, 109,171);
                Shape(g, "FDE5C9", 602,163, 717,146, 784,143, 871,113, 997,165);
                Shape(g, "8793B0", 0,252, 148,179, 236,220, 395,132, 461,218, 502,188, 595,243, 766,170, 958,223, 970,360, 0,332);
                Shape(g, "FDE8D6", 284,194, 396,132, 439,189, 396,167, 365,188, 368,171);
                Shape(g, "58779B", 0,259, 264,208, 430,290, 565,249, 612,262, 813,201, 980,234, 980,332, 0,330);
                using (var sea = new LinearGradientBrush(new Rectangle(0,277,w,265),C("80C9D5"),C("145477"),90f))
                    g.FillRectangle(sea,0,277,w,265);
                var random = new Random(139);
                using (var glint = new Pen(Color.FromArgb(112,C("B5E4EB")), 2))
                for(int j=0;j<115;j++)
                {
                    float px = random.Next(w);
                    float py = 278 + (random.Next(300) + t*80) % 270;
                    g.DrawLine(glint,px,py,px+(py-255)*.33f,py);
                }
                Shape(g, "284766", 0,212, 243,241, 279,278, 343,292, 374,339, 217,365, 0,345);
                Wall(g, 64 - 130*t, 127 - 37*t, 1.05f + .26f*t, false);
                Wall(g, 888 + t*110, 156-t*52, 1.06f+.38f*t, true);
                if (backdrop) return bmp;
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
