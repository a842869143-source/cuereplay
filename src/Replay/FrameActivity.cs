using System;
using System.Windows;

namespace CueReplay
{
    // A clue for navigation, not an event detector. Each value describes the
    // transition INTO a frame. Do not count the transition before the in point.
    internal sealed class FrameActivity
    {
        private readonly double[] changes;
        internal readonly bool Regional;
        internal readonly double Peak;
        internal const double Floor = .5 / 255;

        internal FrameActivity(Board source, Redaction cover, Rect area)
            : this(source.Frames.Length,!area.IsEmpty,i=>area.IsEmpty && cover.Count==0
                ? source.Frames[i].Signature
                : cover.Signature(source.Frames[i],area.IsEmpty ? new Rect(0,0,1,1) : area,area.IsEmpty ? 224 : 640))
        { }

        internal FrameActivity(int count, bool regional, Func<int,byte[]> read)
        {
            Regional=regional;
            changes = new double[count];
            byte[] previous = null;
            for (int i=0; i<changes.Length; ++i)
            {
                var signature = read(i);
                if (previous != null)
                {
                    double difference = Frame.Distance(previous,signature);
                    if (difference > Floor) changes[i] = difference;
                    Peak = Math.Max(Peak,changes[i]);
                }
                previous = signature;
            }
        }

        internal double Relative(int index) { return Peak>0 ? changes[index]/Peak : 0; }

        internal int Largest(int first,int last)
        {
            int result=-1;
            for (int i=first+1; i<=last; ++i)
                if (changes[i]>0 && (result<0 || changes[i]>changes[result])) result=i;
            return result;
        }
    }
}
