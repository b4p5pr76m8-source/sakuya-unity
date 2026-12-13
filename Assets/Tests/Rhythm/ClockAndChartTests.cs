#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class ClockAndChartTests
    {
        private static ChartEvent Dish(double beat = 8, double x = 700, double y = 420) =>
            new ChartEvent { beat = beat, kind = "dish", x = x, y = y };
        private static ChartData Chart(params ChartEvent[] events) => new ChartData {
            tempos = new[] { new TempoPoint { bpm = 146 } }, lengthBeats = 64,
            fevers = new[] { new FeverSection { beat = 32 } }, events = events };
        [Test] public void SongTime_subtracts_offset_and_paused_time() =>
            Assert.That(SongTimeMath.SongTime(15, 10, 2, 50), Is.EqualTo(2.95).Within(1e-10));
        [Test] public void SongTime_does_not_advance_while_paused() =>
            Assert.That(SongTimeMath.SongTime(20, 10, 5, 0), Is.EqualTo(SongTimeMath.SongTime(15, 10, 0, 0)));
        [Test] public void Smoother_never_goes_backwards()
        {
            var s = new SongTimeSmoother(); s.Update(5, 10);
            Assert.That(s.Update(0, 11), Is.EqualTo(5));
            Assert.That(s.Update(0, 9), Is.EqualTo(5));
        }
        [Test] public void Smoother_snaps_when_drift_exceeds_limit()
        { var s = new SongTimeSmoother(); s.Update(0, 0); Assert.That(s.Update(1, 0.01), Is.EqualTo(1)); }
        [Test] public void Smoother_interpolates_between_coarse_dsp_updates()
        {
            var s = new SongTimeSmoother(); s.Update(0, 0);
            double a = s.Update(0, 0.01), b = s.Update(0, 0.02);
            Assert.That(a, Is.GreaterThan(0).And.LessThan(0.01));
            Assert.That(b, Is.GreaterThan(a).And.LessThan(0.02));
        }
        [Test] public void Smoother_reset_discards_paused_realtime()
        { var s = new SongTimeSmoother(); s.Update(1, 0); s.Reset(); Assert.That(s.Update(1, 100), Is.EqualTo(1)); }
        [Test] public void Input_time_uses_event_timestamp() =>
            Assert.That(SongTimeMath.InputTime(5, 100, 99.98), Is.EqualTo(4.98).Within(1e-10));
        [Test] public void Validator_accepts_a_valid_chart() => Assert.That(ChartValidator.Validate(Chart(Dish(), new ChartEvent { beat = 34, kind = "bonus" })), Is.Empty);
        [Test] public void Validator_rejects_off_half_beat() => Assert.That(ChartValidator.Validate(Chart(Dish(8.25))), Is.Not.Empty);
        [Test] public void Validator_rejects_dish_on_table() => Assert.That(ChartValidator.Validate(Chart(Dish(8, 960, 640))), Is.Not.Empty);
        [Test] public void Validator_rejects_dish_out_of_range() => Assert.That(ChartValidator.Validate(Chart(Dish(8, 299))), Is.Not.Empty);
        [Test] public void Validator_rejects_normal_note_on_fever_start() => Assert.That(ChartValidator.Validate(Chart(Dish(32))), Is.Not.Empty);
        [Test] public void Validator_rejects_normal_note_right_after_fever() => Assert.That(ChartValidator.Validate(Chart(Dish(41))), Is.Not.Empty);
        [TestCase(33.5)] [TestCase(41)] public void Validator_rejects_bonus_outside_window(double beat) => Assert.That(ChartValidator.Validate(Chart(new ChartEvent { beat = beat, kind = "bonus" })), Is.Not.Empty);
        [Test] public void Validator_rejects_overlapping_cirno() => Assert.That(ChartValidator.Validate(Chart(new ChartEvent { beat = 8, kind = "cirno" }, new ChartEvent { beat = 9.5, kind = "cirno" })), Is.Not.Empty);
        [Test] public void Validator_accepts_boundaries() => Assert.That(ChartValidator.Validate(Chart(Dish(47), new ChartEvent { beat = 40.5, kind = "bonus" })), Is.Empty);
        [Test] public void Validator_rejects_overlapping_fevers()
        { var c = Chart(); c.fevers = new[] { new FeverSection { beat = 32 }, new FeverSection { beat = 40.5 } }; Assert.That(ChartValidator.Validate(c), Is.Not.Empty); }
        [Test] public void Validator_rejects_close_simultaneous_normals() => Assert.That(ChartValidator.Validate(Chart(Dish(), Dish(8, 720))), Is.Not.Empty);
        [Test] public void Visual_rings_close_on_target_and_hold_finishes()
        {
            var n = new Note { AppearTime = 0, CloseTime = 2, HoldSeconds = 1 };
            Assert.That(NoteVisualMath.Radius(n, 0, 72), Is.EqualTo(270));
            Assert.That(NoteVisualMath.Radius(n, 1, 72), Is.EqualTo(171));
            Assert.That(NoteVisualMath.Radius(n, 2, 72), Is.EqualTo(72));
            Assert.That(NoteVisualMath.HoldProgress(n, 2.5), Is.EqualTo(0.5));
        }
    }
}
