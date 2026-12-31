using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace CueReplay
{
    internal static class Appearance
    {
        // Reference the same keys in XAML and in the code-built frame and dialogue controls.
        private static readonly Dictionary<string, string> daylight = new Dictionary<string, string> {
            { "Paper", "#F1F5FA" }, { "Chrome", "#FFFFFF" }, { "Console", "#FBFCFE" },
            { "Sea", "#006861" }, { "SeaWash", "#D5F3EF" },
            { "Field", "#F5F7FB" }, { "Raised", "#E6EBF3" }, { "Edge", "#C8D2DF" },
            { "Rule", "#D9E0E9" }, { "Harbor", "#152032" }, { "Muted", "#383F4C" },
            { "Dim", "#506076" }, { "Accent", "#864704" }, { "AccentWash", "#FFF0D6" },
            { "AccentBorder", "#BB6A0D" }, { "Hover", "#110D213D" }, { "Press", "#1E0D213D" },
            { "DangerText", "#A42B2F" }, { "FocusInk", "#205FB1" }
        };
        private static readonly Dictionary<string, Brush> night = new Dictionary<string, Brush>();

        public static void Apply(bool light)
        {
            var palette = Application.Current.Resources;
            foreach (var pair in daylight)
            {
                if (!night.ContainsKey(pair.Key)) night.Add(pair.Key, (Brush)palette[pair.Key]);
                if (light)
                {
                    var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(pair.Value);
                    brush.Freeze();
                    palette[pair.Key] = brush;
                }
                else palette[pair.Key] = night[pair.Key];
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        // Retain standard Windows caption, resize handles, system menu and Snap layouts.
        public static void Caption(Window window, bool light)
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int dark = light ? 0 : 1;
            int rgb = light ? 0xFEFDFD : 0x292019;
            try
            {
                if (DwmSetWindowAttribute(hwnd, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(hwnd, 19, ref dark, 4);
                DwmSetWindowAttribute(hwnd, 35, ref rgb, 4);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }
    }

    // One optical grid across the toolbar, transport, voice controls and overlays.
    internal static class Glyph
    {
        private static readonly Dictionary<string, string> paths = new Dictionary<string, string> {
            { "stepUp", "M12,20 V4 M5,11 L12,4 L19,11" },
            { "stepDown", "M12,4 V20 M5,13 L12,20 L19,13" },
            { "tiles", "M3,3 H10 V10 H3 Z M14,3 H21 V10 H14 Z M3,14 H10 V21 H3 Z M14,14 H21 V21 H14 Z" },
            { "bookmark", "M6,3 H18 Q19,3 19,4 V21 L12,16.5 L5,21 V4 Q5,3 6,3 Z" },
            { "kept", "M6,3 H18 Q19,3 19,4 V21 L12,16.5 L5,21 V4 Q5,3 6,3 Z M9,9 L11,11 L15,7" },
            { "steps", "M3,4 H9 V10 H3 Z M3,14 H9 V20 H3 Z M13,5 H21 M13,9 H18 M13,15 H21 M13,19 H18" },
            { "wordSearch", "M3,5 H15 M3,10 H9 M3,15 H7 M19,14 A4.5,4.5 0 1 1 10,14 A4.5,4.5 0 1 1 19,14 M18,17 L22,21" },
            { "animation", "M4,4 H20 Q22,4 22,6 V18 Q22,20 20,20 H4 Q2,20 2,18 V6 Q2,4 4,4 Z M9,8 L16,12 L9,16 Z" },
            { "activity", "M3,19 H21 M5,15 V11 M10,15 V4 M15,15 V8 M20,15 V12" },
            { "play", "M6,4 Q6,2 8,3.2 L20,11 Q21.5,12 20,13 L8,20.8 Q6,22 6,20 Z" },
            { "pause", "M7,4 H9 V20 H7 Z M15,4 H17 V20 H15 Z" },
            { "start", "M17,4 H10 V20 H17 M5,12 H13" },
            { "end", "M7,4 H14 V20 H7 M11,12 H19" },
            { "diff", "M4,3.5 H11 V20.5 H4 Q2,20.5 2,18.5 V5.5 Q2,3.5 4,3.5 Z M15,3.5 H20 Q22,3.5 22,5.5 V8 M22,16 V18.5 Q22,20.5 20,20.5 H15 M15,12 H21 M18,9 V15 M4.5,12 H8.5" },
            { "paste", "M8,5 H6 Q4,5 4,7 V19 Q4,21 6,21 H18 Q20,21 20,19 V7 Q20,5 18,5 H16 M9,3 H15 Q16,3 16,4 V7 H8 V4 Q8,3 9,3 Z M8,12 H16 M8,16 H13" },
            { "search", "M17,10.5 A6.75,6.75 0 1 1 3.5,10.5 A6.75,6.75 0 1 1 17,10.5 M15.25,15.25 L21,21" },
            { "annotate", "M14,5.5 L18.5,10 M4,20 L5,15 16.5,3.5 Q18,2 19.5,3.5 L21,5 Q22.5,6.5 21,8 L9,19 Z M13,20 H21" },
            { "arrow", "M4,20 L19,5 M8.5,5 H19 V15.5" },
            { "rect", "M5,4 H19 Q21,4 21,6 V18 Q21,20 19,20 H5 Q3,20 3,18 V6 Q3,4 5,4 Z" },
            { "step", "M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M9.5,10 L12.5,7.5 V16.5 M10,16.5 H15" },
            { "redo", "M16,4 L21,9 L16,14 M20,9 H10 A6,5.5 0 0 0 10,20 H14" },
            { "image", "M5,4 H19 Q21,4 21,6 V18 Q21,20 19,20 H5 Q3,20 3,18 V6 Q3,4 5,4 Z M3,17 L9,11 L15,17 M13,15 L16,12 L21,17 M16.5,8 A1.5,1.5 0 1 0 13.5,8 A1.5,1.5 0 1 0 16.5,8" },
            { "keys", "M4,5 H20 Q22,5 22,7 V17 Q22,19 20,19 H4 Q2,19 2,17 V7 Q2,5 4,5 Z M6,9 H6.5 M10,9 H10.5 M14,9 H14.5 M18,9 H18.5 M6,12 H6.5 M10,12 H10.5 M14,12 H14.5 M18,12 H18.5 M8,15.5 H16" },
            { "flash", "M14,2 L4,14 H11 L10,22 L20,10 H13 Z" },
            { "clock", "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,7 V12 L15.5,14" },
            { "sun", "M16,12 A4,4 0 1 1 8,12 A4,4 0 1 1 16,12 M12,2 V4 M12,20 V22 M2,12 H4 M20,12 H22 M5,5 L6.5,6.5 M17.5,17.5 L19,19 M5,19 L6.5,17.5 M17.5,6.5 L19,5" },
            { "moon", "M20.5,14 A8.8,8.8 0 0 1 9.7,3 A9,9 0 1 0 20.5,14 Z" },
            { "help", "M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 M9.3,9 A2.8,2.5 0 1 1 13.5,11.3 Q12,12 12,13.5 M12,16.7 h.1" },
            { "settings", "M4,5 H9 M13,5 H20 M4,12 H14 M18,12 H20 M4,19 H6 M10,19 H20 M13,5 A2,2 0 1 0 9,5 A2,2 0 1 0 13,5 M18,12 A2,2 0 1 0 14,12 A2,2 0 1 0 18,12 M10,19 A2,2 0 1 0 6,19 A2,2 0 1 0 10,19" },
            { "record", "M4,4 H20 Q22,4 22,6 V15 Q22,17 20,17 H4 Q2,17 2,15 V6 Q2,4 4,4 Z M9,21 H15 M12,17 V21 M15,10.5 A3,3 0 1 0 9,10.5 A3,3 0 1 0 15,10.5" },
            { "folder", "M2,8 V5 Q2,3.5 4,3.5 H9 L11.5,6 H19 Q21,6 21,8 V9 M4,10 H21 Q22.5,10 22,12 L20.5,19 Q20.2,20 18.5,20 H4 Q2,20 2,18 V8 M2,18 L4,10" },
            { "clear", "M4,6 H20 M9,6 V3 H15 V6 M6,6 L7,20 Q7,21 9,21 H15 Q17,21 17,20 L18,6 M10,10 V17 M14,10 V17" },
            { "left", "M14.5,5.5 L8,12 L14.5,18.5" }, { "right", "M9.5,5.5 L16,12 L9.5,18.5" },
            { "mask", "M5,3 H19 Q21,3 21,5 V19 Q21,21 19,21 H5 Q3,21 3,19 V5 Q3,3 5,3 Z M3,11 L11,3 M3,17 L17,3 M6,21 L21,6 M12,21 L21,12 M18,21 L21,18" },
            { "split", "M12,2 V22 M8.5,5 H4 Q2,5 2,7 V17 Q2,19 4,19 H8.5 M15.5,5 H20 Q22,5 22,7 V17 Q22,19 20,19 H15.5 M8,9 L5,12 L8,15 M16,9 L19,12 L16,15" },
            { "text", "M3,8 V5 Q3,3 5,3 H8 M16,3 H19 Q21,3 21,5 V8 M21,16 V19 Q21,21 19,21 H16 M8,21 H5 Q3,21 3,19 V16 M7.5,9 V7.5 H16.5 V9 M12,7.5 V16.5 M10,16.5 H14" },
            { "blend", "M15,12 A6.5,6.5 0 1 1 2,12 A6.5,6.5 0 1 1 15,12 M22,12 A6.5,6.5 0 1 1 9,12 A6.5,6.5 0 1 1 22,12" },
            { "scan", "M3,8 V5 Q3,3 5,3 H8 M16,3 H19 Q21,3 21,5 V8 M21,16 V19 Q21,21 19,21 H16 M8,21 H5 Q3,21 3,19 V16 M7,12 H17 M12,7 V17" },
            { "undo", "M8,4 L3,9 L8,14 M4,9 H14 A6,5.5 0 0 1 14,20 H10" },
            { "cycle", "M4,10 A8,8 0 0 1 18,6 L21,9 M21,4 V9 H16 M20,14 A8,8 0 0 1 6,18 L3,15 M3,20 V15 H8" },
            { "export", "M12,3 V15 M7,10 L12,15 L17,10 M3,15 V19 Q3,21 5,21 H19 Q21,21 21,19 V15" },
            { "expand", "M3,9 V3 H9 M15,3 H21 V9 M21,15 V21 H15 M9,21 H3 V15" },
            { "collapse", "M9,3 V9 H3 M21,9 H15 V3 M15,21 V15 H21 M3,15 H9 V21" },
            { "copy", "M10,8 H19 Q21,8 21,10 V19 Q21,21 19,21 H10 Q8,21 8,19 V10 Q8,8 10,8 Z M15,5 V4 Q15,3 13,3 H5 Q3,3 3,5 V13 Q3,15 5,15" },
            { "pin", "M9,4 H19 M11,4 L10,10 L6,13 L6,14 H20 L17,10 L17,4 M13,14 V21" },
            { "bar", "M4,4 H20 Q22,4 22,6 V17 Q22,19 20,19 H4 Q2,19 2,17 V6 Q2,4 4,4 Z M10,11 H19 V16 H10 Z" },
            { "panel", "M3,4 H21 V20 H3 Z M3,15 H21 M9,4 V15 M15,4 V15" },
            { "say", "M3,10 V14 M7.5,6 V18 M12,2 V22 M16.5,7 V17 M21,10 V14" },
            { "stop", "M7,5 H17 Q19,5 19,7 V17 Q19,19 17,19 H7 Q5,19 5,17 V7 Q5,5 7,5 Z" },
            { "close", "M6,6 L18,18 M18,6 L6,18" },
            { "check", "M4.5,12 L10,17.5 L20,6.5" },
            { "back", "M10,5 L3,12 L10,19 M4,12 H21" }
        };
        private static readonly Dictionary<string, Geometry> cache = new Dictionary<string, Geometry>();

        public static Geometry Path(string name)
        {
            Geometry g;
            if (cache.TryGetValue(name, out g)) return g;
            g = Geometry.Parse(paths[name]);
            g.Freeze();
            cache.Add(name, g);
            return g;
        }

        public static void Set(Button button, string name)
        {
            button.Tag = name == null ? null : Path(name);
        }

        public static void Icon(Button button, string name, string title)
        {
            Set(button, name);
            button.Content = null;
            button.ToolTip = title;
            AutomationProperties.SetName(button, title);
        }
    }
}
