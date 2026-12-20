using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Interop;

namespace CueReplay
{
    internal sealed class WindowChoice
    {
        public readonly IntPtr Hwnd;
        public readonly uint Pid;
        private readonly string label;

        public WindowChoice(IntPtr hwnd, uint pid, string title)
        {
            Hwnd = hwnd;
            Pid = pid;
            label = title;
        }

        public override string ToString() { return label; }

        // List on demand only. Titles never enter the frame buffer, reports or prompts.
        public static List<WindowChoice> Visible()
        {
            var result = new List<WindowChoice>();
            uint self;
            using (var me = Process.GetCurrentProcess()) self = (uint)me.Id;
            EnumWindows(delegate(IntPtr handle, IntPtr arg)
            {
                uint pid;
                int cloaked;
                if (GetWindowThreadProcessId(handle, out pid) == 0 || pid == self ||
                    !IsWindowVisible(handle) || IsIconic(handle) || handle == GetShellWindow()) return true;
                if (DwmGetWindowAttribute(handle, 14, out cloaked, sizeof(int)) == 0 && cloaked != 0)
                    return true;
                var label = new StringBuilder(220);
                if (GetWindowTextW(handle, label, label.Capacity) == 0) return true;
                string name = label.ToString().Replace('\r', ' ').Replace('\n', ' ').Trim();
                if (name.Length > 0) result.Add(new WindowChoice(handle, pid, name));
                return true;
            }, IntPtr.Zero);
            return result;
        }

        private delegate bool Visitor(IntPtr hwnd, IntPtr arg);
        [DllImport("user32.dll")] private static extern bool EnumWindows(Visitor callback, IntPtr arg);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int GetWindowTextW(IntPtr hwnd, StringBuilder text, int size);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    }

    internal sealed class Shortcuts : IDisposable
    {
        private readonly HwndSource source;
        private readonly Action<int> call;
        private const int First = 0x1751;
        private readonly bool[] registered = new bool[3];

        public Shortcuts(IntPtr hwnd, Action<int> action)
        {
            call = action;
            source = HwndSource.FromHwnd(hwnd);
            source.AddHook(Handle);
        }

        public bool Has(int index) { return registered[index]; }

        public List<int> Set(int key)
        {
            var taken = new List<int>();
            for (int i = 0; i < registered.Length; i++)
            {
                if (registered[i]) UnregisterHotKey(source.Handle, First + i);
                registered[i] = false;
            }
            if (key == 0) return taken;
            for (int i = 0; i < registered.Length; i++)
            {
                // MOD_ALT + MOD_CONTROL + MOD_NOREPEAT. We never install a keyboard hook.
                registered[i] = RegisterHotKey(source.Handle, First + i, 0x4003, (uint)(0x6F + key + i));
                if (!registered[i]) taken.Add(i);
            }
            return taken;
        }

        private IntPtr Handle(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x0312)
            {
                int key = wParam.ToInt32() - First;
                if (key >= 0 && key < 3 && registered[key])
                {
                    handled = true;
                    source.Dispatcher.BeginInvoke(new Action(() => call(key)));
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            Set(0);
            source.RemoveHook(Handle);
        }

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr handle, int id);
    }
}
