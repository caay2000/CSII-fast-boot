using System;
using System.Globalization;

namespace FastBoot.Core
{
    public sealed class FrameStats
    {
        public const double SlowFrameMs = 100;

        int frames;
        double totalMs;
        double worstMs;
        int slowFrames;
        double slowMs;

        public int Frames => frames;

        public void Add(double ms)
        {
            frames++;
            totalMs += ms;
            worstMs = Math.Max(worstMs, ms);
            if (ms > SlowFrameMs)
            {
                slowFrames++;
                slowMs += ms;
            }
        }

        public string Summary() => frames == 0
            ? "no frames"
            : string.Format(CultureInfo.InvariantCulture, "{0} frames in {1:F1} s, mean {2:F0} ms, worst {3:F0} ms, {4} frames over {5:F0} ms ({6:F1} s)",
                frames, totalMs / 1000, totalMs / frames, worstMs, slowFrames, SlowFrameMs, slowMs / 1000);

        public void Reset()
        {
            frames = 0;
            totalMs = 0;
            worstMs = 0;
            slowFrames = 0;
            slowMs = 0;
        }
    }
}
