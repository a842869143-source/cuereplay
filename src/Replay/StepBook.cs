using System;
using System.Collections.Generic;
using System.Linq;

namespace CueReplay
{
    // Store only indices into the current board. Re-render through its current
    // redaction at every display or export, including for steps collected earlier.
    internal sealed class StepBook
    {
        internal const int Limit = 12, TitleLimit = 56, NoteLimit = 160;
        internal sealed class Entry
        {
            internal readonly int Index;
            internal string Note = "";
            internal Entry(int index) { Index = index; }
        }

        private readonly List<Entry> entries = new List<Entry>();
        private string saved = "";
        internal string Title = "";
        internal int Count { get { return entries.Count; } }
        internal Entry this[int at] { get { return entries[at]; } }

        internal int Find(int source) { return entries.FindIndex(e => e.Index == source); }

        internal int Add(int source, int frames)
        {
            if (source < 0 || source >= frames) return -1;
            int at = Find(source);
            if (at >= 0) return at;
            if (Count >= Limit) return -1;
            entries.Add(new Entry(source));
            return Count - 1;
        }

        internal bool AddPicks(Board board)
        {
            if (board.Picks.Count(n => Find(n) < 0) + Count > Limit) return false;
            foreach (var index in board.Picks) Add(index,board.Frames.Length);
            return true;
        }

        internal bool Move(int from, int to)
        {
            if (from < 0 || from >= Count || to < 0 || to >= Count || from == to) return false;
            var entry = entries[from];
            entries.RemoveAt(from);
            entries.Insert(to,entry);
            return true;
        }

        internal Entry Remove(int at)
        {
            var entry = entries[at];
            entries.RemoveAt(at);
            return entry;
        }

        internal bool Restore(Entry entry, int at)
        {
            if (Count >= Limit || entry == null || Find(entry.Index) >= 0) return false;
            entries.Insert(Math.Max(0,Math.Min(Count,at)),entry);
            return true;
        }

        internal void Clear()
        {
            entries.Clear();
            Title = saved = "";
        }

        // The receipt is volatile. A later edit, reorder or mask change makes a
        // previously exported guide a different guide again.
        private string Receipt(Redaction cover)
        {
            var text = new System.Text.StringBuilder();
            text.Append(Title.Length).Append(':').Append(Title);
            foreach (var e in entries) text.Append('|').Append(e.Index).Append('/').Append(e.Note.Length).Append(':').Append(e.Note);
            foreach (var rect in cover.Areas) text.Append('|').Append(rect.ToString(System.Globalization.CultureInfo.InvariantCulture));
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text.ToString())));
        }

        internal void Saved(Redaction cover) { saved = Receipt(cover); }
        internal bool Dirty(Redaction cover)
        {
            return Count != 0 && saved != Receipt(cover);
        }
    }
}
