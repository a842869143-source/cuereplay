using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;

namespace CueReplay
{
    internal static class SoundProbe
    {
        // No microphone streams opened. Synthesize into memory, then check ownership with
        // digital silence on a render stream. The same enumerator is used for eCapture.
        public static void Run()
        {
            using (var reader = new Reader())
            {
                Console.WriteLine("{0} local voices available",reader.Voices.Count);
                Checks.Is(reader.Voices.Count > 0, "local SAPI voice");
                foreach (var text in new[] { "Watch the amber gate.", "门环变黄时，往左靠。" })
                {
                    var voice = reader.Choose("",text);
                    var bytes = reader.Wave(text,voice.Name);
                    Console.WriteLine("Synthesis {0}: {1} bytes to memory",voice.Culture,bytes.Length);
                    Checks.Is(bytes.Length > 4096 && bytes[0]=='R' && bytes[1]=='I' &&
                        bytes.Skip(200).Any(b => b != 0), "WAV contains a signal");
                }
            }

            Console.WriteLine("Skydive signal: {0}", MicProbe.Read());
            Console.WriteLine("Capture enumeration: {0}", MicProbe.CheckCapture(new HashSet<uint>()));
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(32036);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(16000); writer.Write(32000); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(32000); writer.Write(new byte[32000]);
                stream.Position = 0;
                using (var silence = new SoundPlayer(stream))
                {
                    silence.Load();
                    silence.PlayLooping();
                    try
                    {
                        var ids = new HashSet<uint> { (uint)Process.GetCurrentProcess().Id };
                        Mic status = Mic.Unknown;
                        for (int i=0;i<20 && status!=Mic.Active;i++)
                        {
                            Thread.Sleep(110);
                            status = MicProbe.SilentOutputCheck(ids);
                        }
                        Checks.Is(status==Mic.Active, "Core Audio identifies the silent test process");
                        Checks.Is(MicProbe.SilentOutputCheck(new HashSet<uint>()) != Mic.Active,
                            "other audio cannot fire a PID match");
                    }
                    finally { silence.Stop(); }
                }
            }
        }
    }
}
