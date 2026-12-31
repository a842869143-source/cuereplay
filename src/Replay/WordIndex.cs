using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace CueReplay
{
    // One entry for an uninterrupted run of exactly the same recognized text.
    // Empty and failed frames break a run. Never infer words between samples.
    internal sealed class WordRun
    {
        internal readonly int First;
        internal int Last;
        internal readonly string Text;
        internal readonly string Line;

        internal WordRun(int index, string text)
        {
            First = Last = index;
            Text = text;
            Line = Fold(text);
        }

        internal static string Fold(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            try { text = text.Normalize(NormalizationForm.FormKC); }
            catch (ArgumentException) { } // a partially composed query
            return FrameText.CleanLine(Regex.Replace(text, @"\s+", " "));
        }

        internal int Offset(string query)
        {
            return Line.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        }
    }

    // The index is a disposable view of this dialog's masked pixels. There is
    // no history on disk, no cross-board state and no path back to a Frame.
    internal sealed class WordIndex
    {
        private readonly List<WordRun> runs = new List<WordRun>();
        private readonly List<WordRun> shown = new List<WordRun>();
        private readonly HashSet<int> failures = new HashSet<int>();
        internal readonly int Capacity;
        internal string Query { get; private set; }
        internal int Done { get; private set; }
        internal int Errors { get { return failures.Count; } }
        internal bool Failed(int at) { return failures.Contains(at); }
        internal int Matches { get; private set; }
        internal int Count { get { return shown.Count; } }
        internal WordRun this[int i] { get { return shown[i]; } }

        internal WordIndex(int capacity)
        {
            if (capacity < 1 || capacity > Ring.MaximumFrames) throw new ArgumentOutOfRangeException("capacity");
            Capacity = capacity;
            Query = "";
        }

        internal void Clear()
        {
            runs.Clear();
            shown.Clear();
            failures.Clear();
            Done = Matches = 0;
        }

        // Each call represents one ordinal, even when the source could not
        // be read. A failure (null) is different from a successful empty read.
        internal void Add(string text)
        {
            if (Done >= Capacity) throw new InvalidOperationException("All samples processed.");
            int at = Done++;
            if (text == null) { failures.Add(at); return; }
            text = text.Trim();
            if (text.Length == 0) return;
            var prior = runs.Count > 0 ? runs[runs.Count - 1] : null;
            if (prior != null && prior.Last == at - 1 && prior.Text == text)
            {
                prior.Last = at;
                if (shown.Count > 0 && shown[shown.Count-1] == prior) ++Matches;
                return;
            }
            var run = new WordRun(at,text);
            runs.Add(run);
            Include(run);
        }

        private void Include(WordRun run)
        {
            if (run.Offset(Query) < 0) return;
            shown.Add(run);
            Matches += run.Last - run.First + 1;
        }

        internal void Filter(string query)
        {
            Query = WordRun.Fold(query);
            shown.Clear();
            Matches = 0;
            foreach (var run in runs) Include(run);
        }

        internal int Row(int at)
        {
            return shown.FindIndex(run => run.First <= at && at <= run.Last);
        }

        // F3 walks individual matching frames, including repeated copies in one row.
        internal int Step(int at, int delta)
        {
            if (Count == 0) return -1;
            int row = Row(at);
            if (delta > 0)
                return row >= 0 && at < shown[row].Last ? at+1 : shown[(row+1) % Count].First;
            if (row == -1) return shown[Count-1].Last;
            return at > shown[row].First ? at-1 : shown[(row+Count-1) % Count].Last;
        }

    }
}
