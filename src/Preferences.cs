using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace CueReplay
{
    internal sealed class Preferences
    {
        public static readonly int[] Intervals = { 30, 60, 120, 300, 600 };
        public static readonly int[] Keys = { 8, 5, 9, 0 };
        public bool Chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        public int Seconds = 60;
        public bool Monitor = true;
        public bool LightTheme;
        public bool Wait = true;
        public string Voice = "";
        public int Rate;
        public int Hotkey = 8;

        public string Chord(int delta)
        {
            if (Hotkey == 0) return Chinese ? "未设置" : "Off";
            return "Ctrl+Alt+F" + (Hotkey + delta);
        }

        public string Text(string english, string chinese) { return Chinese ? chinese : english; }
        private static string Location
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "CueReplay", "preferences-v1.txt");
            }
        }

        public static Preferences Parse(string[] lines)
        {
            var p = new Preferences();
            if (lines.Length != 7 && lines.Length != 8) return p;
            if (lines.Length == 8) p.LightTheme = lines[7] == "light";
            int value;
            if (lines[0] == "zh" || lines[0] == "en") p.Chinese = lines[0] == "zh";
            if (int.TryParse(lines[1], out value) && Intervals.Contains(value)) p.Seconds = value;
            p.Monitor = lines[2] != "off";
            p.Wait = lines[3] != "off";
            if (lines[4].Length <= 160 && !lines[4].Any(char.IsControl)) p.Voice = lines[4];
            if (int.TryParse(lines[5], out value) && value >= -4 && value <= 5) p.Rate = value;
            if (int.TryParse(lines[6], out value) && Keys.Contains(value)) p.Hotkey = value;
            return p;
        }

        public static Preferences Read()
        {
            try
            {
                var info = new FileInfo(Location);
                if (info.Exists && info.Length <= 2048) return Parse(File.ReadAllLines(Location));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Preferences();
        }

        public string[] Lines()
        {
            return new[] { Chinese ? "zh" : "en", Seconds.ToString(), Monitor ? "on" : "off",
                           Wait ? "on" : "off", Voice, Rate.ToString(), Hotkey.ToString(), LightTheme ? "light" : "dark" };
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Location));
                File.WriteAllLines(Location, Lines());
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
