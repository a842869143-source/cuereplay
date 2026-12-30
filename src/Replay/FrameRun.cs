using System;

namespace CueReplay
{
    // Indices only. A sampled stills viewer deliberately does not claim to
    // reproduce real-time motion between samples (some clips span minutes).
    internal sealed class FrameRun
    {
        internal readonly int Count;
        internal int First { get; private set; }
        internal int Last { get; private set; }
        internal int At { get; private set; }
        internal bool Loop;
        internal bool Playing { get; private set; }

        internal FrameRun(int count)
        {
            if (count < 3 || count > Ring.MaximumFrames) throw new ArgumentOutOfRangeException("count");
            Count = count;
            Reset();
        }
        internal void Reset() { First=0; Last=Count-1; }
        internal void Pause() { Playing=false; }
        internal void Seek(int i) { Pause(); At=Math.Max(0,Math.Min(i,Count-1)); }
        internal void Start()
        {
            if (At<First || At>=Last) At=First;
            Playing=true;
        }
        internal void SetIn()
        {
            Pause();
            First=Math.Min(At,Count-2);
            if (Last<=First) Last=Count-1;
        }
        internal void SetOut()
        {
            Pause();
            Last=Math.Max(At,1);
            if (First>=Last) First=0;
        }
        internal void Advance()
        {
            if (!Playing) return;
            if (At<Last) At++;
            else if (Loop) At=First;
            if (At==Last && !Loop) Pause();
        }
        internal bool CanTake { get { return Last-First>=2 && At>=First && At<=Last; } }
        internal int[] Triplet()
        {
            if (!CanTake) throw new InvalidOperationException("Choose a frame within a range of three or more.");
            int middle=Math.Min(Last-1,Math.Max(At,First+1));
            return new[]{middle-1,middle,middle+1};
        }
    }
}
