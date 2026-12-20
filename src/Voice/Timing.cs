using System;

namespace CueReplay
{
    internal enum Alert { None, Mic, Manual }

    // Monotonic milliseconds. No token estimates, account, history or inactivity inference.
    internal sealed class Timing
    {
        private long observed = -1, started = -1, next = -1, manual = -1;
        private int negatives;
        public Mic State { get; private set; }
        public bool Armed { get { return manual >= 0; } }
        public bool Waiting { get; private set; }
        private long requested;
        public bool UnknownWhileWaiting { get; private set; }

        public long Elapsed(long now) { return started < 0 ? 0 : Math.Max(0, now - started); }
        public long Remaining(long now) { return Math.Max(0, manual - now); }

        public Timing() { State = Mic.Unknown; }

        public void Observe(Mic signal, long now, int seconds)
        {
            if (Waiting && (signal == Mic.Unknown || signal == Mic.Disabled ||
                (observed >= 0 && now - observed > 4000))) UnknownWhileWaiting = true;
            if (signal == Mic.Disabled)
            {
                State = signal;
                started = next = observed = -1;
                negatives = 0;
                return;
            }
            if (observed >= 0 && now - observed > 4000)
            {
                started = next = -1;
                negatives = 0;
            }
            observed = now;
            if (signal == Mic.Active)
            {
                if (started < 0)
                {
                    started = now;
                    next = now + seconds * 1000L;
                }
                negatives = 0;
                State = Mic.Active;
                return;
            }
            if (signal == Mic.Unknown)
            {
                State = signal;
                negatives = 0;
                started = next = -1;
                return;
            }
            // Avoid releasing a pending answer during a one-poll device handoff.
            negatives++;
            if (negatives < 2 && State == Mic.Active) return;
            State = signal;
            started = next = -1;
        }

        public void ToggleTimer(long now, int seconds)
        {
            manual = Armed ? -1 : now + seconds * 1000L;
        }

        public Alert Tick(long now, int seconds)
        {
            if (observed >= 0 && now - observed > 4000 && State != Mic.Disabled)
                Observe(Mic.Unknown, now, seconds);
            bool due = Armed && manual <= now;
            bool mic = State == Mic.Active && next >= 0 && now >= next;
            if (due) manual = -1;
            if (mic || (due && State == Mic.Active)) next = now + seconds * 1000L;
            if (mic || (due && State == Mic.Active)) return Alert.Mic;
            return due ? Alert.Manual : Alert.None;
        }

        public bool NeedHold(bool guard)
        {
            return guard && (State == Mic.Active || State == Mic.Unknown);
        }

        public void Hold(long now)
        {
            requested = now;
            Waiting = true;
            UnknownWhileWaiting = State == Mic.Unknown;
        }

        public void Cancel() { Waiting = false; }

        public bool ReleaseIfReady(long now)
        {
            if (!Waiting) return false;
            if (now - requested >= 30000)
            {
                Waiting = false;
                return false;
            }
            if (State == Mic.Unknown) UnknownWhileWaiting = true;
            // After a blind interval require an explicit new play, never surprise the user.
            if (UnknownWhileWaiting || State == Mic.Disabled || negatives < 2) return false;
            Waiting = false;
            return true;
        }
    }
}
