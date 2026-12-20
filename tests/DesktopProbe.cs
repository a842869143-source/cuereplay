using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace CueReplay
{
    // Opt in explicitly. Only capture a test HWND owned by this very process.
    internal sealed class DesktopProbe : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ExStyle |= 0x08000080; return p; }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

        public static int Run(bool longRun)
        {
            using (var view = new DesktopProbe())
            {
                view.FormBorderStyle = FormBorderStyle.None;
                view.ShowInTaskbar = false;
                view.StartPosition = FormStartPosition.Manual;
                view.Text = "CueReplay local test";
                var screen = Screen.PrimaryScreen.WorkingArea;
                int width = longRun ? 960 : 320, height = longRun ? 540 : 180;
                view.Bounds = new Rectangle(screen.Right-width-70, screen.Bottom-height-60, width, height);
                view.BackColor = Color.FromArgb(20, 85, 210);
                view.Show();
                SetWindowPos(view.Handle, new IntPtr(1), view.Left, view.Top, width, height, 0x10);
                var pid = (uint)Process.GetCurrentProcess().Id;
                using (var capture = new WindowCapture(view.Handle, pid))
                {
                    var clock = Stopwatch.StartNew();
                    capture.Start();
                    bool changed = false;
                    while (clock.ElapsedMilliseconds < (longRun ? 14800 : 6500) && !capture.Done && (longRun || capture.Count < 7))
                    {
                        Application.DoEvents();
                        if (!changed && capture.Count >= 2)
                        {
                            view.BackColor = Color.FromArgb(220, 82, 40);
                            view.Width = width + 40;
                            changed = true;
                        }
                        int delta = (int)(clock.ElapsedMilliseconds / 25 % 37);
                        view.BackColor = changed ? Color.FromArgb(220, 70 + delta, 40)
                                                 : Color.FromArgb(20 + delta, 85, 210);
                        view.Refresh();
                        System.Threading.Thread.Sleep(25);
                    }
                    var board = capture.Freeze();
                    view.Close();
                    var frames = board.Frames;
                    Console.WriteLine("Windows Graphics Capture | own test window | frames {0} | {1} ms | {2}",
                        frames.Length, clock.ElapsedMilliseconds, capture.Error ?? "no error");
                    if (frames.Length > 0) Console.WriteLine("First color {0}/{1}/{2}", frames[0].Signature[540],
                        frames[0].Signature[541], frames[0].Signature[542]);
                    if (frames.Length < 3 || capture.Error != null) return 1;
                    var first = frames[0];
                    var last = frames[frames.Length-1];
                    Console.WriteLine("Blue to orange | widths {0} -> {1} | difference {2:F3}",
                        first.Width, last.Width, first.Difference(last));
                    if (longRun)
                    {
                        Console.WriteLine("Oldest {0} ms | newest {1} ms | peak working set {2} MiB", first.Ms,
                            last.Ms, Process.GetCurrentProcess().PeakWorkingSet64 / (1024*1024));
                        if (frames.Length < 26 || frames.Length > 48 || first.Ms < 2400 ||
                            last.Ms - first.Ms > 12000 || last.Width != width + 40) return 1;
                        return 0;
                    }
                    if (first.Width != 320 || last.Width != 360 ||
                        first.Signature[542] < 150 || last.Signature[540] < 150 ||
                        last.Signature[542] > 100 || first.Difference(last) < .20) return 1;
                    return 0;
                }
            }
        }
    }
}
