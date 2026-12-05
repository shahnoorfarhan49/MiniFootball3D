using System;

namespace MiniFootball
{
    // Wall-clock intervals between successive active rendered frames, in chronological order.
    internal sealed class FrameHistory
    {
        readonly double[] intervals;
        int next;
        double previous;
        bool running;

        public int Count { get; private set; }

        public FrameHistory(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            intervals = new double[capacity];
        }

        public void Reset()
        {
            Count = next = 0;
            Suspend();
        }

        public void Suspend() => running = false;

        public void Sample(double seconds)
        {
            if (running && seconds > previous)
            {
                intervals[next] = (seconds - previous) * 1000;
                next = (next + 1) % intervals.Length;
                Count = Math.Min(Count + 1, intervals.Length);
            }
            previous = seconds;
            running = true;
        }

        public double[] Snapshot()
        {
            var result = new double[Count];
            int first = Count == intervals.Length ? next : 0;
            int leading = Math.Min(Count, intervals.Length - first);
            Array.Copy(intervals, first, result, 0, leading);
            Array.Copy(intervals, 0, result, leading, Count - leading);
            return result;
        }

        internal readonly struct Report
        {
            public readonly double Seconds, MedianMs, P95Ms, WorstMs, MeanFps;
            public Report(double[] samples)
            {
                Seconds = MedianMs = P95Ms = WorstMs = MeanFps = 0;
                if (samples.Length == 0) return;
                var sorted = (double[])samples.Clone();
                Array.Sort(sorted);
                foreach (double interval in sorted) Seconds += interval / 1000;
                int middle = sorted.Length / 2;
                MedianMs = sorted.Length % 2 == 0 ? (sorted[middle - 1] + sorted[middle]) / 2 : sorted[middle];
                P95Ms = sorted[(int)Math.Ceiling(.95 * sorted.Length) - 1];
                WorstMs = sorted[sorted.Length - 1];
                MeanFps = sorted.Length / Seconds;
            }
        }
    }
}
