using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CueReplay
{
    internal sealed partial class Studio
    {
        private static BitmapSource Colors(int width, int height, params int[] rgb)
        {
            var data = new int[width*height];
            for (int i = 0; i < data.Length; ++i) data[i] = unchecked((int)0xff000000) | rgb[i % rgb.Length];
            return BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, data, width*4);
        }

        private static int RGB(BitmapSource picture, int x, int y)
        {
            var pixel = new int[1];
            picture.CopyPixels(new Int32Rect(x,y,1,1), pixel, 4, 0);
            return pixel[0] & 0xffffff;
        }

        private static void VerifyDifferencePixels()
        {
            var none = new Rect[0];
            var black = Colors(5,1,0);
            var second = Colors(5,1,0x1e0000,0x001f00,0x000033,0xffffff,0);
            var map = new DifferenceMap(black, second, none);
            var output = map.At(12);
            Checks.Is(Checks.Black(output,0,0) && RGB(output,1,0) == 0xffa230 && RGB(output,2,0) >> 16 == 255,
                "difference compares the maximum channel against 12 percent of 255");
            Checks.Is(Checks.Black(output,4,0) && RGB(output,3,0) == 0xffe087, "unchanged black and maximum change colors");
            Checks.Is(map.At(20) == output && Checks.Black(output,2,0) && RGB(map.At(19),2,0) >> 16 == 255,
                "strict threshold reuses the same pixel buffer");
            Checks.Is(!map.HasChanges(100) && map.HasChanges(99) && Checks.Black(map.At(100),3,0) &&
                Checks.Black(map.At(0),4,0), "difference slider endpoints");
            var white = Colors(60,40,0xffffff);
            var narrow = Colors(20,40,0);
            var shape = new DifferenceMap(white, narrow, none);
            Checks.Is(RGB(shape.At(12),4,20) == 0x0a0d11 && RGB(shape.At(12),55,20) == 0x0a0d11 &&
                RGB(shape.At(12),30,20) == 0xffe087, "center different shapes without reporting letterboxing as changes");
            var covered = new DifferenceMap(white, narrow, new[]{new Rect(.35,.25,.03,.5)});
            Checks.Is(Checks.Black(covered.At(0),21,20) && Checks.Black(covered.At(0),27,20) &&
                RGB(covered.At(0),34,20) == 0xffe087, "union of offset masks stays black at the most sensitive threshold");
            var identical = new DifferenceMap(white, Colors(30,20,0xffffff), none);
            Checks.Is(!identical.HasChanges(0) && RGB(identical.At(0),30,20) == 0x2f4051,
                "equal colors stay blue gray after fitting to the same aspect ratio");
            var all = new DifferenceMap(white, narrow, new[]{new Rect(0,0,1,1)});
            Checks.Is(!all.HasChanges(0) && Checks.Black(all.At(0),30,20),
                "fully covered differences cannot trigger a change indicator");
        }

        private static void VerifyDifferenceControls(FrameInspector inspector)
        {
            var surface = inspector.Surface;
            var box = inspector.Box;
            var threshold = (Slider)box.FindName("Threshold");
            var panel = (Grid)box.FindName("ThresholdPanel");
            surface.Position(.38);
            ClickOn((Button)box.FindName("Difference"));
            var peer = UIElementAutomationPeer.CreatePeerForElement(threshold);
            var range = (IRangeValueProvider)peer.GetPattern(PatternInterface.RangeValue);
            Checks.Is(panel.Visibility == Visibility.Visible && surface.Difference && !surface.Blend &&
                range.Value == 12 && surface.HasChanges, "difference has an accessible threshold slider");
            range.SetValue(25);
            surface.Navigate(Key.Left,false);
            Checks.Is(surface.Threshold == 24 && range.Value == 24 && surface.Fraction == .38,
                "slider and arrow keys adjust only the threshold");
            surface.Navigate(Key.Home,false);
            surface.Navigate(Key.Left,false);
            Checks.Is(range.Value == 0 && surface.HasChanges, "threshold lower bound");
            surface.Navigate(Key.End,false);
            surface.Navigate(Key.Right,false);
            Checks.Is(range.Value == 100 && !surface.HasChanges, "threshold upper bound and no false positives");
            surface.Magnify(2);
            range.SetValue(12);
            Pick(box,0);
            Checks.Is(surface.Zoom == 2 && range.Value == 12 && surface.HasChanges,
                "changing pairs preserves the difference view");
            surface.Navigate(Key.D0,false);
            BitmapSource exported = null;
            inspector.Export = (image, owner) => exported = image;
            ClickOn((Button)box.FindName("Export"));
            Checks.Is(exported != null && exported.IsFrozen && Checks.Black(exported,110,130) &&
                Checks.Black(exported,1460,130), "difference export preserves masks and has no live controls");
            var before = new int[exported.PixelWidth * exported.PixelHeight];
            var after = new int[before.Length];
            exported.CopyPixels(before, exported.PixelWidth * 4, 0);
            range.SetValue(100);
            var quiet = surface.Comparison("Difference");
            exported.CopyPixels(after, exported.PixelWidth * 4, 0);
            Checks.Is(before.SequenceEqual(after), "dragging later cannot change an exported preview");
            quiet.CopyPixels(after, quiet.PixelWidth * 4, 0);
            Checks.Is(!before.Skip(100*quiet.PixelWidth).Take(500*quiet.PixelWidth)
                .SequenceEqual(after.Skip(100*quiet.PixelWidth).Take(500*quiet.PixelWidth)),
                "threshold affects image pixels, independent of the footer text");
            surface.SetBlend(true);
            Checks.Is(surface.Blend && !surface.Difference && panel.Visibility == Visibility.Collapsed,
                "leave difference without a lingering threshold control");
            surface.SetDifference();
            surface.Reset();
            Checks.Is(surface.Difference && surface.Threshold == 12 && surface.Zoom == 1 && surface.Fraction == .5,
                "reset view also restores the difference threshold");
            Pick(box,2);
            surface.Magnify(4);
            surface.Pan(new Vector(.6,-.3));
            surface.SetThreshold(7);
            var center = surface.SourcePoint(surface.View.TopLeft);
            ClickOn((Button)box.FindName("ReadTab"));
            Checks.Is(panel.Visibility == Visibility.Collapsed && surface.Zoom == 4 &&
                surface.SourcePoint(surface.View.TopLeft) == center &&
                ((TextBlock)box.FindName("Amount")).Text.StartsWith("C", StringComparison.Ordinal),
                "read text opens the visible pair at the same detail");
            ClickOn((Button)box.FindName("CompareTab"));
            Checks.Is(surface.Difference && surface.Zoom == 4 && surface.Threshold == 7 &&
                surface.SourcePoint(surface.View.TopLeft) == center && range.Value == 7,
                "return to difference without losing its crop or threshold");
        }
    }
}
