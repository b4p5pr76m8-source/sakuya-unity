#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class CalibrationTests
    {
        [TestCase(0, 0)]
        [TestCase(0.18, 180)]
        [TestCase(-0.18, -180)]
        [TestCase(0.014, 10)]
        [TestCase(0.016, 20)]
        [TestCase(-0.016, -20)]
        public void Estimate_uses_median_and_rounds(double delta, int expected)
        {
            double[] clicks = CalibrationMath.MeasurementClicks();
            var result = CalibrationMath.Estimate(clicks,clicks.Select(t => t+delta).ToArray());
            Assert.That(result.Success, Is.True); Assert.That(result.OffsetMs, Is.EqualTo(expected));
            Assert.That(result.AcceptedTaps, Is.EqualTo(8));
        }
        [Test] public void Estimate_discards_taps_beyond_half_beat()
        {
            double[] clicks = CalibrationMath.MeasurementClicks();
            var taps = clicks.Concat(new[] { clicks[0]-CalibrationMath.MaxDistance-0.01,
                clicks[clicks.Length-1]+CalibrationMath.MaxDistance+0.01 }).ToArray();
            var result = CalibrationMath.Estimate(clicks,taps);
            Assert.That(result.Success, Is.True); Assert.That(result.OffsetMs, Is.EqualTo(0));
            Assert.That(result.AcceptedTaps, Is.EqualTo(8));
        }
        [TestCase(0, false)] [TestCase(4, false)] [TestCase(5, true)]
        public void Estimate_requires_five_taps(int count, bool success)
        {
            double[] clicks = CalibrationMath.MeasurementClicks();
            Assert.That(CalibrationMath.Estimate(clicks,clicks.Take(count).ToArray()).Success, Is.EqualTo(success));
        }
        [Test] public void Estimate_uses_middle_pair_for_even_count_and_resists_outlier()
        {
            double[] clicks = CalibrationMath.MeasurementClicks();
            double[] deltas = { 0, 0.10, 0.12, 0.13, 0.15, 0.16, 0.17, 0.20 };
            var result = CalibrationMath.Estimate(clicks,clicks.Select((t,i) => t+deltas[i]).ToArray());
            Assert.That(result.OffsetMs, Is.EqualTo(140));
        }
        [TestCase(400, 300)] [TestCase(-400, -300)]
        [TestCase(15, 20)] [TestCase(-15, -20)]
        public void Offset_rounding_clamps_and_rounds_midpoints_away_from_zero(double ms, int expected) =>
            Assert.That(CalibrationMath.RoundOffset(ms), Is.EqualTo(expected));
        [Test] public void Calibration_configuration()
        {
            Assert.That(RhythmConfig.MinCalibrationMs, Is.EqualTo(-300));
            Assert.That(RhythmConfig.MaxCalibrationMs, Is.EqualTo(300));
            Assert.That(RhythmConfig.DefaultCalibrationMs, Is.EqualTo(0));
            Assert.That(RhythmConfig.CalibrationStepMs, Is.EqualTo(10));
            Assert.That(CalibrationMath.MeasurementClicks().Length, Is.EqualTo(8));
            Assert.That(CalibrationMath.MeasurementClicks()[0], Is.EqualTo(4*60.0/146));
        }
        [Test] public void Measurement_window_and_end_include_last_late_tap()
        {
            var clicks = CalibrationMath.MeasurementClicks();
            double first = clicks[0]-CalibrationMath.MaxDistance;
            double end = clicks[clicks.Length-1]+CalibrationMath.MaxDistance;
            Assert.That(CalibrationMath.IsMeasurementTime(first), Is.True);
            Assert.That(CalibrationMath.IsMeasurementTime(first-0.001), Is.False);
            Assert.That(CalibrationMath.IsMeasurementTime(end), Is.True);
            Assert.That(CalibrationMath.IsFinished(end,0), Is.False);
            Assert.That(CalibrationMath.IsFinished(end+0.001,0), Is.True);
        }
        [TestCase(-1, 4)]
        [TestCase(0, 4)]
        [TestCase(0.5, 4)]
        [TestCase(1, 3)]
        [TestCase(2, 2)]
        [TestCase(3, 1)]
        [TestCase(3.5, 1)]
        [TestCase(4, 0)]
        [TestCase(12, 0)]
        public void Listen_remaining_counts_clicks_in_each_beat(double beat, int expected) =>
            Assert.That(CalibrationMath.ListenRemaining(beat * CalibrationMath.BeatSeconds), Is.EqualTo(expected));

        [Test] public void Listen_remaining_starts_at_four_before_scheduled_audio() =>
            Assert.That(CalibrationMath.ListenRemaining(double.NegativeInfinity), Is.EqualTo(RhythmConfig.CalibrationListenCount));

        [TestCase(-1, 8)]
        [TestCase(0, 8)]
        [TestCase(1, 7)]
        [TestCase(7, 1)]
        [TestCase(8, 0)]
        [TestCase(9, 0)]
        public void Tap_remaining_counts_measured_taps_and_stops_at_zero(int countedTaps, int expected) =>
            Assert.That(CalibrationMath.TapRemaining(countedTaps), Is.EqualTo(expected));

        [TestCase(0, false)]
        [TestCase(7, false)]
        [TestCase(8, true)]
        [TestCase(9, true)]
        public void Measurement_finishes_immediately_at_eight_counted_taps(int countedTaps, bool expected) =>
            Assert.That(CalibrationMath.IsFinished(CalibrationMath.MeasurementClicks()[0],countedTaps), Is.EqualTo(expected));

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(7)]
        public void Measurement_times_out_with_missing_taps(int countedTaps)
        {
            double[] clicks = CalibrationMath.MeasurementClicks();
            double end = clicks[clicks.Length-1] + CalibrationMath.MaxDistance;
            Assert.That(CalibrationMath.IsFinished(end-0.001,countedTaps), Is.False);
            Assert.That(CalibrationMath.IsFinished(end,countedTaps), Is.False);
            Assert.That(CalibrationMath.IsFinished(end+0.001,countedTaps), Is.True);
        }
        [Test] public void Song_time_subtracts_automatic_latency_and_signed_manual_offset()
        {
            Assert.That(SongTimeMath.SongTime(15,10,2,50,0.18), Is.EqualTo(2.77).Within(1e-10));
            Assert.That(SongTimeMath.SongTime(15,10,2,-50,0.18), Is.EqualTo(2.87).Within(1e-10));
        }
        [Test] public void Empty_clicks_or_invalid_taps_fail()
        {
            Assert.That(CalibrationMath.Estimate(Array.Empty<double>(),new[] { 0.0 }).Success, Is.False);
            Assert.That(CalibrationMath.Estimate(new[] { 0.0 },new[] { double.NaN,double.PositiveInfinity }).Success, Is.False);
        }
    }
}
