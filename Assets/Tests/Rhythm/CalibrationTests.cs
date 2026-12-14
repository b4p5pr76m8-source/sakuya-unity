#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class CalibrationTests
    {
        private static double[] Taps(int count, double firstBeat = 0, double delta = 0) =>
            Enumerable.Range(0,count).Select(i => (firstBeat + i) * CalibrationMath.BeatSeconds + delta).ToArray();

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(100)]
        public void First_tap_counts_without_a_listening_period(double beat)
        {
            var result = CalibrationMath.Estimate(Taps(1,beat));
            Assert.That(result.AcceptedTaps, Is.EqualTo(1));
            Assert.That(result.RemainingTaps, Is.EqualTo(7));
            Assert.That(result.IsWaitingForFirstTap, Is.False);
            Assert.That(result.IsComplete, Is.False);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(4)] [TestCase(5)] [TestCase(7)]
        public void Fewer_than_eight_taps_remain_incomplete_without_a_timeout(int count)
        {
            var result = CalibrationMath.Estimate(Taps(count,10000));
            Assert.That(result.IsComplete, Is.False);
            Assert.That(result.AcceptedTaps, Is.EqualTo(count));
            Assert.That(result.RemainingTaps, Is.EqualTo(8-count));
            Assert.That(result.IsWaitingForFirstTap, Is.EqualTo(count == 0));
            Assert.That(result.OffsetMs, Is.EqualTo(0));
        }

        [Test] public void Eighth_tap_finishes_and_later_taps_do_not_change_the_result()
        {
            var firstEight = Taps(8,100,0.08);
            var result = CalibrationMath.Estimate(firstEight.Concat(Taps(20,200,-0.18)).ToArray());
            Assert.That(result.IsComplete, Is.True);
            Assert.That(result.AcceptedTaps, Is.EqualTo(8));
            Assert.That(result.RemainingTaps, Is.EqualTo(0));
            Assert.That(result.OffsetMs, Is.EqualTo(80));
        }

        [TestCase(0, 0)]
        [TestCase(0.18, 180)]
        [TestCase(-0.18, -180)]
        [TestCase(0.014, 10)]
        [TestCase(0.016, 20)]
        [TestCase(-0.016, -20)]
        public void Estimate_uses_median_and_rounds(double delta, int expected)
        {
            var result = CalibrationMath.Estimate(Taps(8,1,delta));
            Assert.That(result.IsComplete, Is.True);
            Assert.That(result.OffsetMs, Is.EqualTo(expected));
            Assert.That(result.AcceptedTaps, Is.EqualTo(8));
        }

        [Test] public void Estimate_uses_middle_pair_for_even_count_and_resists_outlier()
        {
            double[] deltas = { 0, 0.10, 0.12, 0.13, 0.15, 0.16, 0.17, 0.20 };
            var result = CalibrationMath.Estimate(Taps(8).Select((t,i) => t+deltas[i]).ToArray());
            Assert.That(result.OffsetMs, Is.EqualTo(140));
        }

        [Test] public void Taps_before_zero_and_beyond_half_a_beat_are_not_counted()
        {
            double invalid = -CalibrationMath.MaxDistance - 0.01;
            Assert.That(CalibrationMath.TryGetDelta(invalid,out _), Is.False);
            var waiting = CalibrationMath.Estimate(new[] { invalid });
            Assert.That(waiting.IsWaitingForFirstTap, Is.True);
            Assert.That(waiting.RemainingTaps, Is.EqualTo(8));
            var result = CalibrationMath.Estimate(new[] { invalid }.Concat(Taps(7)).ToArray());
            Assert.That(result.AcceptedTaps, Is.EqualTo(7));
            Assert.That(result.RemainingTaps, Is.EqualTo(1));
            Assert.That(result.IsComplete, Is.False);
        }

        [TestCase(-0.001)] [TestCase(-100)]
        [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)] [TestCase(double.NegativeInfinity)]
        public void Negative_or_nonfinite_times_do_not_decrease_remaining_count(double invalid)
        {
            Assert.That(CalibrationMath.TryGetDelta(invalid,out _), Is.False);
            var result = CalibrationMath.Estimate(new[] { invalid });
            Assert.That(result.AcceptedTaps, Is.EqualTo(0));
            Assert.That(result.RemainingTaps, Is.EqualTo(8));
            Assert.That(result.IsWaitingForFirstTap, Is.True);
            Assert.That(result.IsComplete, Is.False);
        }

        [TestCase(0, 0.1)] [TestCase(1, -0.1)]
        [TestCase(100, 0.1)] [TestCase(100, -0.1)]
        [TestCase(1000000, 0.1)] [TestCase(1000000, -0.1)]
        public void Nearest_click_is_calculated_at_any_beat(double beat, double delta)
        {
            Assert.That(CalibrationMath.TryGetDelta(beat * CalibrationMath.BeatSeconds + delta,out double actual), Is.True);
            Assert.That(actual, Is.EqualTo(delta).Within(1e-9));
        }

        [TestCase(0)] [TestCase(100)] [TestCase(1000000)]
        public void Half_beat_is_accepted_and_chooses_later_click_at_a_tie(double beat)
        {
            double tap = (beat + 0.5) * CalibrationMath.BeatSeconds;
            Assert.That(CalibrationMath.TryGetDelta(tap,out double delta), Is.True);
            Assert.That(delta, Is.EqualTo(-CalibrationMath.MaxDistance).Within(1e-10));
        }

        [Test] public void Beyond_half_a_beat_from_one_click_uses_the_next_click()
        {
            // In an infinite train every nonnegative finite time is within half a beat of some click.
            double tap = 100 * CalibrationMath.BeatSeconds + CalibrationMath.MaxDistance + 0.01;
            Assert.That(CalibrationMath.TryGetDelta(tap,out double delta), Is.True);
            Assert.That(delta, Is.EqualTo(-CalibrationMath.MaxDistance + 0.01).Within(1e-10));
        }

        [TestCase(400, 300)] [TestCase(-400, -300)]
        [TestCase(300, 300)] [TestCase(-300, -300)]
        [TestCase(15, 20)] [TestCase(-15, -20)]
        public void Offset_rounding_clamps_and_rounds_midpoints_away_from_zero(double ms, int expected) =>
            Assert.That(CalibrationMath.RoundOffset(ms), Is.EqualTo(expected));

        [Test] public void Calibration_configuration()
        {
            Assert.That(RhythmConfig.MinCalibrationMs, Is.EqualTo(-300));
            Assert.That(RhythmConfig.MaxCalibrationMs, Is.EqualTo(300));
            Assert.That(RhythmConfig.DefaultCalibrationMs, Is.EqualTo(0));
            Assert.That(RhythmConfig.CalibrationStepMs, Is.EqualTo(10));
            Assert.That(RhythmConfig.CalibrationTapCount, Is.EqualTo(8));
            Assert.That(CalibrationMath.BeatSeconds, Is.EqualTo(60.0/146));
        }

        [TestCase(-1, 8)] [TestCase(0, 8)] [TestCase(1, 7)]
        [TestCase(7, 1)] [TestCase(8, 0)] [TestCase(9, 0)]
        public void Tap_remaining_counts_measured_taps_and_stops_at_zero(int countedTaps, int expected) =>
            Assert.That(CalibrationMath.TapRemaining(countedTaps), Is.EqualTo(expected));

        [Test] public void Song_time_subtracts_automatic_latency_and_signed_manual_offset()
        {
            Assert.That(SongTimeMath.SongTime(15,10,2,50,0.18), Is.EqualTo(2.77).Within(1e-10));
            Assert.That(SongTimeMath.SongTime(15,10,2,-50,0.18), Is.EqualTo(2.87).Within(1e-10));
        }

        [Test] public void Empty_measurement_waits_for_first_tap()
        {
            var result = CalibrationMath.Estimate(Array.Empty<double>());
            Assert.That(result.IsComplete, Is.False);
            Assert.That(result.IsWaitingForFirstTap, Is.True);
            Assert.That(result.RemainingTaps, Is.EqualTo(8));
        }
    }
}
