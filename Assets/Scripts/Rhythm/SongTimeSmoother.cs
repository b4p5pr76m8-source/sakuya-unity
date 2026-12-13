#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public sealed class SongTimeSmoother
    {
        private bool initialized;
        private double previous, realtime;
        public void Reset() { initialized = false; }
        public double Update(double rawSongTime, double realtimeNow)
        {
            if (!initialized)
            { initialized = true; realtime = realtimeNow; return previous = rawSongTime; }
            double predicted = previous + Math.Max(0, realtimeNow - realtime);
            double drift = rawSongTime - predicted;
            double corrected = Math.Abs(drift) > RhythmConfig.SongTimeMaxDrift
                ? rawSongTime : predicted + drift * RhythmConfig.SongTimeCorrectionRatio;
            realtime = realtimeNow;
            return previous = Math.Max(previous, corrected);
        }
    }
}
