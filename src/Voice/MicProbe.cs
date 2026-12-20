using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace CueReplay
{
    internal enum Mic { Unknown, NotRunning, NoStream, Active, Disabled }

    // No audio client and no sample buffers. Query active capture-session ownership by PID.
    // This is a positive hint. A negative reading cannot establish silence or billing state.
    internal sealed class MicProbe : IDisposable
    {
        private readonly Action<Mic> observed;
        private readonly ManualResetEvent quit = new ManualResetEvent(false);
        private readonly Thread worker;

        public MicProbe(Action<Mic> callback)
        {
            observed = callback;
            worker = new Thread(Poll) { IsBackground = true, Name = "CueReplay mic status" };
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        private void Poll()
        {
            do
            {
                Mic value;
                try { value = Read(); }
                catch (Exception) { value = Mic.Unknown; }
                if (quit.WaitOne(0)) return;
                observed(value);
            } while (!quit.WaitOne(900));
        }

        public void Dispose()
        {
            quit.Set();
            if (worker.Join(500)) quit.Dispose();
        }

        public static Mic Read()
        {
            var ids = new HashSet<uint>();
            int current;
            using (var app = Process.GetCurrentProcess()) current = app.SessionId;
            foreach (var process in Process.GetProcessesByName("Skydive"))
            {
                using (process)
                {
                    if (process.SessionId == current) ids.Add((uint)process.Id);
                }
            }
            if (ids.Count == 0) return Mic.NotRunning;
            return CheckCapture(ids);
        }

        internal static Mic CheckCapture(HashSet<uint> ids)
        {
            return Inspect(ids, 1); // eCapture
        }

#if CUEREPLAY_TEST
        internal static Mic SilentOutputCheck(HashSet<uint> ids)
        {
            return Inspect(ids, 0); // eRender, only in the test executable
        }
#endif

        private static Mic Inspect(HashSet<uint> ids, int flow)
        {
            var devices = (IDeviceEnumerator)new EndpointEnumerator();
            IDeviceList list = null;
            bool partial = false;
            try
            {
                devices.EnumAudioEndpoints(flow, 1, out list); // DEVICE_STATE_ACTIVE
                uint count;
                list.GetCount(out count);
                if (count == 0) return Mic.Unknown;
                for (uint i = 0; i < count; ++i)
                {
                    IDevice device = null;
                    object activated = null;
                    ISessionList sessions = null;
                    try
                    {
                        list.Item(i, out device);
                        var iid = typeof(ISessionManager).GUID;
                        device.Activate(ref iid, 23, IntPtr.Zero, out activated);
                        ((ISessionManager)activated).GetSessionEnumerator(out sessions);
                        int total;
                        sessions.GetCount(out total);
                        for (int j = 0; j < total; ++j)
                        {
                            ISession session = null;
                            try
                            {
                                sessions.GetSession(j, out session);
                                int state;
                                session.GetState(out state);
                                if (state != 1) continue; // AudioSessionStateActive
                                uint pid;
                                int hr = ((ISessionOwner)session).GetProcessId(out pid);
                                if (hr != 0) { partial = true; continue; }
                                if (ids.Contains(pid)) return Mic.Active;
                            }
                            catch (COMException) { partial = true; }
                            finally { Release(session); }
                        }
                    }
                    catch (COMException) { partial = true; }
                    finally { Release(sessions); Release(activated); Release(device); }
                }
                return partial ? Mic.Unknown : Mic.NoStream;
            }
            finally { Release(list); Release(devices); }
        }

        private static void Release(object value)
        {
            if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class EndpointEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDeviceEnumerator
        {
            void EnumAudioEndpoints(int flow, uint states, out IDeviceList devices);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDeviceList
        {
            void GetCount(out uint count);
            void Item(uint index, out IDevice endpoint);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDevice
        {
            void Activate(ref Guid iid, int context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISessionManager
        {
            void GetControlSlot();
            void GetVolumeSlot();
            void GetSessionEnumerator(out ISessionList list);
        }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISessionList
        {
            void GetCount(out int count);
            void GetSession(int index, out ISession control);
        }
        [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISession
        {
            void GetState(out int state);
        }
        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISessionOwner
        {
            void StateSlot(); void NameSlot(); void RenameSlot(); void IconSlot(); void ChangeIconSlot();
            void GroupSlot(); void ChangeGroupSlot(); void SubscribeSlot(); void UnsubscribeSlot();
            void IdSlot(); void InstanceSlot();
            [PreserveSig] int GetProcessId(out uint pid);
        }
    }
}
