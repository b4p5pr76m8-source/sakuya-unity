#nullable enable
namespace Sakuya.Rhythm
{
    public static class BeatMath
    {
        public static double BeatSeconds(double bpm) => RhythmConfig.SecondsPerMinute / bpm;

        // Before beat zero, extend the initial tempo (for pre-roll).
        public static double BeatToSeconds(ChartData c, double beat)
        {
            double seconds = c.offsetSeconds;
            int i = 0;
            while (i + 1 < c.tempos.Length && c.tempos[i + 1].beat <= beat)
            {
                seconds += (c.tempos[i + 1].beat - c.tempos[i].beat) * BeatSeconds(c.tempos[i].bpm);
                i++;
            }
            return seconds + (beat - c.tempos[i].beat) * BeatSeconds(c.tempos[i].bpm);
        }

        public static double SecondsToBeat(ChartData c, double seconds)
        {
            double remaining = seconds - c.offsetSeconds;
            int i = 0;
            while (i + 1 < c.tempos.Length)
            {
                double duration = (c.tempos[i + 1].beat - c.tempos[i].beat) * BeatSeconds(c.tempos[i].bpm);
                if (remaining < duration) break;
                remaining -= duration;
                i++;
            }
            return c.tempos[i].beat + remaining / BeatSeconds(c.tempos[i].bpm);
        }

        public static double BeatSecondsAt(ChartData c, double beat)
        {
            int i = 0;
            while (i + 1 < c.tempos.Length && c.tempos[i + 1].beat <= beat) i++;
            return BeatSeconds(c.tempos[i].bpm);
        }
    }
}
