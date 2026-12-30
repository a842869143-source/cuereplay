using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.Synthesis;
using System.Text;
using System.Text.RegularExpressions;

namespace CueReplay
{
    internal sealed class Reader : IDisposable
    {
        private SpeechSynthesizer synth;
        private Prompt active;
        public bool Speaking { get { return active != null; } }
        public readonly List<VoiceInfo> Voices = new List<VoiceInfo>();
        public event Action<bool> Finished;
        public const int Limit = 240;

        public Reader()
        {
            try
            {
                synth = new SpeechSynthesizer();
                Voices.AddRange(synth.GetInstalledVoices().Where(x => x.Enabled).Select(x => x.VoiceInfo));
                synth.SpeakCompleted += OnFinished;
            }
            catch (Exception) { Dispose(); }
        }

        public static string Plain(string raw)
        {
            string flat = Regex.Replace(raw ?? "", @"\s+", " ").Trim();
            var text = new StringBuilder();
            foreach (char c in flat)
            {
                if (text.Length >= Limit) break;
                if (!char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)
                    text.Append(c);
            }
            if (text.Length > 0 && char.IsHighSurrogate(text[text.Length - 1])) text.Length--;
            return text.ToString().Trim();
        }

        public VoiceInfo Choose(string name, string text)
        {
            if (!string.IsNullOrEmpty(name)) return Voices.FirstOrDefault(x => x.Name == name);
            string lang = Regex.IsMatch(text, @"[\u3400-\u9FFF]") ? "zh" : "en";
            return Voices.FirstOrDefault(x => x.Culture.TwoLetterISOLanguageName == lang)
                ?? Voices.FirstOrDefault();
        }

        // A settings preview never uses the user's reply or the clipboard.
        public string PreviewLine(string name, bool chinese)
        {
            var selected = Choose(name, chinese ? "中文" : "English");
            if (selected != null) chinese = selected.Culture.TwoLetterISOLanguageName == "zh";
            return chinese ? "门环变黄时，往左靠。" : "Move left when the gate turns amber.";
        }

        private void Prepare(string voice, string text, int rate)
        {
            var wanted = Choose(voice, text);
            if (synth == null || wanted == null) throw new InvalidOperationException("Voice unavailable");
            if (synth.Voice.Name != wanted.Name) synth.SelectVoice(wanted.Name);
            synth.Rate = Math.Max(-4, Math.Min(5, rate));
        }

        public void Say(string text, string voice, int rate)
        {
            Stop();
            text = Plain(text);
            if (text.Length == 0) return;
            Prepare(voice, text, rate);
            var prompt = new Prompt(text, SynthesisTextFormat.Text);
            synth.SetOutputToDefaultAudioDevice();
            active = prompt;
            try { synth.SpeakAsync(prompt); }
            catch { active = null; throw; }
        }

        public void Stop()
        {
            if (synth == null || active == null) return;
            active = null;
            try { synth.SpeakAsyncCancelAll(); }
            catch (InvalidOperationException) { }
        }

        private void OnFinished(object sender, SpeakCompletedEventArgs e)
        {
            if (e.Prompt != active) return;
            active = null;
            if (Finished != null) Finished(e.Error == null);
        }

#if CUEREPLAY_TEST
        public byte[] Wave(string text, string voice, int rate=0)
        {
            Prepare(voice, text, rate);
            using (var stream = new MemoryStream())
            {
                synth.SetOutputToWaveStream(stream);
                synth.Speak(new Prompt(Plain(text), SynthesisTextFormat.Text));
                synth.SetOutputToNull();
                return stream.ToArray();
            }
        }
#endif

        public void Dispose()
        {
            if (synth == null) return;
            synth.SpeakCompleted -= OnFinished;
            Stop();
            synth.Dispose();
            synth = null;
        }
    }
}
