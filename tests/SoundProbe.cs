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
                    var line=reader.PreviewLine(voice.Name,false);
                    var slow=reader.Wave(line,voice.Name,-3);
                    var fast=reader.Wave(line,voice.Name,4);
                    Checks.Is(slow.Length>fast.Length && fast.Length>4096 &&
                        line.Contains(voice.Culture.TwoLetterISOLanguageName=="zh" ? "门环" : "gate"),
                        "settings sample uses the selected voice language and rate in memory");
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
                    var ids = new HashSet<uint> { (uint)Process.GetCurrentProcess().Id };
                    silence.Load();
                    Checks.Is(MicProbe.SilentOutputCheck(ids)!=Mic.Active,
                        "memory synthesis does not leave an active render stream");
                    silence.PlayLooping();
                    try
                    {
                        Checks.Is(WaitForOwner(ids,true), "Core Audio identifies the silent test process");
                        Checks.Is(MicProbe.SilentOutputCheck(new HashSet<uint>()) != Mic.Active,
                            "other audio cannot fire a PID match");
                    }
                    finally { silence.Stop(); }
                    Checks.Is(WaitForOwner(ids,false), "silent test process no longer active after stop");
                }
            }
        }

        // SoundPlayer starts asynchronously. Log the observed transition and its
        // latency rather than presuming a render session exists when Play returns.
        private static bool WaitForOwner(HashSet<uint> ids,bool playing)
        {
            var clock=Stopwatch.StartNew();
            Mic? last=null;
            int streak=0;
            do
            {
                Mic current=MicProbe.SilentOutputCheck(ids);
                if (last!=current)
                    Console.WriteLine("Render {0} +{1} ms  {2}",playing?"start":"stop",clock.ElapsedMilliseconds,current);
                last=current;
                if (playing ? current==Mic.Active : current==Mic.NoStream)
                {
                    if (++streak==2) return true;
                }
                else streak=0;
                Thread.Sleep(110);
            } while (clock.ElapsedMilliseconds<6000);
            return false;
        }
    }
}
