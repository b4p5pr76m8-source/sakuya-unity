#nullable enable
namespace Sakuya.Rhythm
{
    public static class SongTimeMath
    {
        public static double SongTime(double dspNow, double dspStart, double pausedTotal, double offsetMs, double automaticLatencySeconds = 0) =>
            dspNow - dspStart - pausedTotal - automaticLatencySeconds - offsetMs / RhythmConfig.MillisecondsPerSecond;

        public static double InputTime(double songTime, double realtimeNow, double eventTime) =>
            songTime - System.Math.Max(0, realtimeNow - eventTime);
    }
}
