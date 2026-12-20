using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace CueReplay
{
    // All graphics objects live on a dedicated worker. The UI only takes immutable snapshots.
    internal sealed class WindowCapture : IDisposable
    {
        private readonly IntPtr hwnd;
        private readonly uint process;
        private readonly Ring ring = new Ring();
        private readonly Stopwatch clock = new Stopwatch();
        private Thread worker;
        private volatile bool stop, closed, done;
        private volatile string error;
        private long end;
        public const int LimitSeconds = 600;
        public string Error { get { return error; } }
        public bool Done { get { return done; } }
        public long Age { get { return clock.ElapsedMilliseconds; } }
        public int Count { get { return ring.Count(Age); } }

        public WindowCapture(IntPtr window, uint pid)
        {
            hwnd = window;
            process = pid;
        }

        public void Start()
        {
            if (worker != null) throw new InvalidOperationException();
            clock.Start();
            worker = new Thread(Capture) { IsBackground = true, Name = "CueReplay window" };
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        public Board Freeze()
        {
            stop = true;
            long at = done ? end : Age;
            return new Board(ring.Snapshot(at), at, false);
        }

        public void Dispose()
        {
            stop = true;
            if (worker != null) worker.Join(1200);
            ring.Clear();
        }

        private bool StillSameWindow()
        {
            uint pid;
            return hwnd != IntPtr.Zero && GetWindowThreadProcessId(hwnd, out pid) != 0 &&
                pid == process && pid != 0;
        }

        private void Capture()
        {
            try { Run(); }
            catch (Exception ex)
            {
                // Never include a title, address, path or captured data in a message.
                error = "0x" + ex.HResult.ToString("X8");
            }
            finally
            {
                end = Age;
                done = true;
            }
        }

        private void Run()
        {
            if (!GraphicsCaptureSession.IsSupported() || !StillSameWindow())
                throw new NotSupportedException();
            var item = CreateItem(hwnd);
            if (!StillSameWindow()) throw new InvalidOperationException();
            var size = item.Size;
            ValidateSize(size);
            item.Closed += ItemClosed;
            try
            {
                using (var device = CreateDevice())
                using (var pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device,
                           DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, size))
                using (var session = pool.CreateCaptureSession(item))
                {
                    session.StartCapture();
                    long next = 0;
                    var pixels = new Pixels();
                    while (!stop && !closed && Age < LimitSeconds * 1000 && StillSameWindow())
                    {
                        bool recreate = false;
                        using (var frame = pool.TryGetNextFrame())
                        {
                            if (frame != null)
                            {
                                var content = frame.ContentSize;
                                if (content.Width > 0 && content.Height > 0)
                                {
                                    if (content.Width != size.Width || content.Height != size.Height)
                                    {
                                        ValidateSize(content);
                                        size = content;
                                        recreate = true;
                                    }
                                    else if (Age >= next && !IsIconic(hwnd))
                                    {
                                        long at = Age;
                                        var captured = pixels.Copy(frame, size, at, this);
                                        if (captured != null && !stop) ring.Push(captured);
                                        next = at + 250;
                                    }
                                }
                            }
                        }
                        if (recreate) pool.Recreate(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, size);
                        // Drain the two-frame pool often enough to avoid sampling old frames.
                        Thread.Sleep(18);
                    }
                }
            }
            finally { item.Closed -= ItemClosed; }
        }

        private void ItemClosed(GraphicsCaptureItem sender, object args) { closed = true; }

        private static void ValidateSize(SizeInt32 size)
        {
            if (size.Width <= 0 || size.Height <= 0 || (long)size.Width * size.Height > 16777216)
                throw new NotSupportedException();
        }

        private sealed class Pixels
        {
            private Windows.Storage.Streams.Buffer buffer;
            private byte[] data;

            public Frame Copy(Direct3D11CaptureFrame frame, SizeInt32 size, long at, WindowCapture owner)
            {
                using (var surface = frame.Surface)
                    return ReadSurface(surface, size, at, owner);
            }

            private Frame ReadSurface(IDirect3DSurface surface, SizeInt32 size, long at, WindowCapture owner)
            {
                var copy = SoftwareBitmap.CreateCopyFromSurfaceAsync(surface);
                // This .NET Framework build references the Windows metadata shipped with the OS.
                // Wait only on this background worker. Never block the UI on a GPU operation.
                try
                {
                    while (copy.Status == AsyncStatus.Started)
                    {
                        if (owner.stop || owner.closed || owner.Age - at > 1500)
                        {
                            copy.Cancel();
                            if (owner.stop || owner.closed) return null;
                            throw new TimeoutException();
                        }
                        Thread.Sleep(1);
                    }
                    using (var bmp = copy.GetResults())
                    {
                        if (bmp.PixelWidth != size.Width || bmp.PixelHeight != size.Height ||
                            bmp.BitmapPixelFormat != BitmapPixelFormat.Bgra8) return null;
                        int length = checked(size.Width * size.Height * 4);
                        if (data == null || data.Length != length)
                        {
                            data = new byte[length];
                            buffer = new Windows.Storage.Streams.Buffer((uint)length);
                        }
                        bmp.CopyToBuffer(buffer);
                        if (buffer.Length != length) throw new InvalidOperationException();
                        using (var reader = DataReader.FromBuffer(buffer)) reader.ReadBytes(data);
                        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                        try
                        {
                            using (var raw = new Bitmap(size.Width, size.Height, size.Width * 4,
                                PixelFormat.Format32bppRgb, handle.AddrOfPinnedObject()))
                                return Frame.FromImage(raw, at);
                        }
                        finally { handle.Free(); }
                    }
                }
                finally { if (copy.Status != AsyncStatus.Started) copy.Close(); }
            }
        }

        [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ICaptureInterop
        {
            IntPtr CreateForWindow(IntPtr target, ref Guid iid);
            IntPtr CreateForMonitor(IntPtr monitor, ref Guid iid);
        }

        private static GraphicsCaptureItem CreateItem(IntPtr target)
        {
            var interop = (ICaptureInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
            var iid = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
            IntPtr ptr = interop.CreateForWindow(target, ref iid);
            try { return (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(ptr); }
            finally { if (ptr != IntPtr.Zero) Marshal.Release(ptr); }
        }

        private static IDirect3DDevice CreateDevice()
        {
            IntPtr raw = IntPtr.Zero, dxgi = IntPtr.Zero, direct = IntPtr.Zero;
            try
            {
                // BGRA-capable D3D11 hardware device. WARP supports software-rendered desktops.
                if (D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 32, IntPtr.Zero, 0, 7, out raw,
                                      IntPtr.Zero, IntPtr.Zero) < 0)
                    Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 32,
                        IntPtr.Zero, 0, 7, out raw, IntPtr.Zero, IntPtr.Zero));
                var iid = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
                Marshal.ThrowExceptionForHR(Marshal.QueryInterface(raw, ref iid, out dxgi));
                Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out direct));
                return (IDirect3DDevice)Marshal.GetObjectForIUnknown(direct);
            }
            finally
            {
                if (direct != IntPtr.Zero) Marshal.Release(direct);
                if (dxgi != IntPtr.Zero) Marshal.Release(dxgi);
                if (raw != IntPtr.Zero) Marshal.Release(raw);
            }
        }

        [DllImport("d3d11.dll")]
        private static extern int D3D11CreateDevice(IntPtr adapter, uint driver, IntPtr software,
            uint flags, IntPtr levels, uint count, uint sdk, out IntPtr device, IntPtr level, IntPtr context);
        [DllImport("d3d11.dll")]
        private static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr result);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint pid);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr handle);
    }
}
