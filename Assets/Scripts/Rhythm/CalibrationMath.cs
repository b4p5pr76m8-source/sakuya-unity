#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public readonly struct CalibrationResult
    {
        public bool Success { get; }
        public int OffsetMs { get; }
        public int AcceptedTaps { get; }
        public CalibrationResult(bool success, int offsetMs, int acceptedTaps)
        { Success = success; OffsetMs = offsetMs; AcceptedTaps = acceptedTaps; }
    }

    public static class CalibrationMath
    {
        public static double BeatSeconds => RhythmConfig.SecondsPerMinute / RhythmConfig.CalibrationBpm;
        public static double MaxDistance => BeatSeconds * RhythmConfig.CalibrationMaxDistanceBeats;
        public static double[] MeasurementClicks()
        {
            var clicks = new double[RhythmConfig.CalibrationTapCount];
            for (int i = 0; i < clicks.Length; i++) clicks[i] = (i + RhythmConfig.CalibrationListenCount) * BeatSeconds;
            return clicks;
        }
        public static int ListenRemaining(double time)
        {
            if (time <= 0) return RhythmConfig.CalibrationListenCount;
            if (time >= RhythmConfig.CalibrationListenCount * BeatSeconds) return 0;
            return RhythmConfig.CalibrationListenCount - (int)Math.Floor(time / BeatSeconds);
        }
        public static int TapRemaining(int countedTaps) =>
            RhythmConfig.CalibrationTapCount - Math.Max(0, Math.Min(RhythmConfig.CalibrationTapCount, countedTaps));
        public static bool IsMeasurementTime(double time) =>
            time >= RhythmConfig.CalibrationListenCount * BeatSeconds - MaxDistance &&
            time <= (RhythmConfig.CalibrationClickCount - 1) * BeatSeconds + MaxDistance;
        public static bool IsFinished(double time, int countedTaps) =>
            TapRemaining(countedTaps) == 0 ||
            time > (RhythmConfig.CalibrationClickCount - 1) * BeatSeconds + MaxDistance;

        public static int RoundOffset(double milliseconds) => (int)Math.Max(RhythmConfig.MinCalibrationMs,
            Math.Min(RhythmConfig.MaxCalibrationMs, Math.Round(milliseconds / RhythmConfig.CalibrationStepMs,
                MidpointRounding.AwayFromZero) * RhythmConfig.CalibrationStepMs));

        public static CalibrationResult Estimate(IReadOnlyList<double> clickTimes, IReadOnlyList<double> tapTimes)
        {
            var deltas = new List<double>();
            foreach (double tap in tapTimes)
            {
                if (double.IsNaN(tap) || double.IsInfinity(tap)) continue;
                double nearest = double.PositiveInfinity;
                foreach (double click in clickTimes)
                    if (Math.Abs(tap - click) < Math.Abs(nearest)) nearest = tap - click;
                if (Math.Abs(nearest) <= MaxDistance) deltas.Add(nearest);
            }
            if (deltas.Count < RhythmConfig.CalibrationMinTaps) return new CalibrationResult(false,0,deltas.Count);
            deltas.Sort();
            int mid = deltas.Count / 2;
            double median = deltas.Count % 2 == 0 ? (deltas[mid-1] + deltas[mid]) / 2 : deltas[mid];
            return new CalibrationResult(true,RoundOffset(median * RhythmConfig.MillisecondsPerSecond),deltas.Count);
        }
    }
}
