#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public readonly struct CalibrationResult
    {
        public bool IsComplete { get; }
        public int OffsetMs { get; }
        public int AcceptedTaps { get; }
        public int RemainingTaps => CalibrationMath.TapRemaining(AcceptedTaps);
        public bool IsWaitingForFirstTap => AcceptedTaps == 0;
        public CalibrationResult(bool isComplete, int offsetMs, int acceptedTaps)
        { IsComplete = isComplete; OffsetMs = offsetMs; AcceptedTaps = acceptedTaps; }
    }

    public static class CalibrationMath
    {
        public static double BeatSeconds => RhythmConfig.SecondsPerMinute / RhythmConfig.CalibrationBpm;
        public static double MaxDistance => BeatSeconds * RhythmConfig.CalibrationMaxDistanceBeats;
        public static int TapRemaining(int countedTaps) =>
            RhythmConfig.CalibrationTapCount - Math.Max(0, Math.Min(RhythmConfig.CalibrationTapCount, countedTaps));

        public static bool TryGetDelta(double tapTime, out double delta)
        {
            delta = 0;
            if (tapTime < 0 || double.IsNaN(tapTime) || double.IsInfinity(tapTime)) return false;
            // The click train starts at beat zero and has no last beat. At a tie choose the later click.
            double beat = tapTime / BeatSeconds;
            double nearestBeat = Math.Round(beat, MidpointRounding.AwayFromZero);
            delta = (beat - nearestBeat) * BeatSeconds;
            return Math.Abs(delta) <= MaxDistance;
        }

        public static int RoundOffset(double milliseconds) => (int)Math.Max(RhythmConfig.MinCalibrationMs,
            Math.Min(RhythmConfig.MaxCalibrationMs, Math.Round(milliseconds / RhythmConfig.CalibrationStepMs,
                MidpointRounding.AwayFromZero) * RhythmConfig.CalibrationStepMs));

        public static CalibrationResult Estimate(IReadOnlyList<double> tapTimes)
        {
            var deltas = new List<double>();
            foreach (double tap in tapTimes)
            {
                if (!TryGetDelta(tap, out double delta)) continue;
                deltas.Add(delta);
                if (deltas.Count == RhythmConfig.CalibrationTapCount) break;
            }
            if (deltas.Count < RhythmConfig.CalibrationTapCount) return new CalibrationResult(false,0,deltas.Count);
            deltas.Sort();
            int mid = deltas.Count / 2;
            double median = deltas.Count % 2 == 0 ? (deltas[mid-1] + deltas[mid]) / 2 : deltas[mid];
            return new CalibrationResult(true,RoundOffset(median * RhythmConfig.MillisecondsPerSecond),deltas.Count);
        }
    }
}
