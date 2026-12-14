#nullable enable
using System;
using NUnit.Framework;

namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class RhythmTests
    {
        private static ChartData Chart(params ChartEvent[] items) => new ChartData
        {
            tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } },
            offsetSeconds = 0.403, lengthBeats = 32, events = items
        };
        private static ChartEvent Dish(double beat = 8, double x = 700, double y = 420) =>
            new ChartEvent { beat = beat, kind = "dish", x = x, y = y };
        private static ChartEvent Cirno(double beat = 8) => new ChartEvent { beat = beat, kind = "cirno" };
        private static RhythmSession Session(params ChartEvent[] items) => new RhythmSession(Chart(items), 42);
        private static PointerEvent Input(Note note, double time, int id = 1, PointerPhase phase = PointerPhase.Down) =>
            new PointerEvent(id, phase, note.X, note.Y, time);
        private static void Advance(RhythmSession session, double time) => session.Step(time, Array.Empty<PointerEvent>());

        [Test]
        public void BeatMath_120bpm_beat8_is_4seconds_plus_offset()
        {
            ChartData chart = Chart();
            Assert.That(BeatMath.BeatSeconds(120), Is.EqualTo(0.5));
            Assert.That(BeatMath.BeatToSeconds(chart, 8), Is.EqualTo(4.403).Within(1e-10));
        }

        [Test]
        public void BeatMath_tempo_change_120_to_240_at_beat8_beat12_is_5seconds_plus_offset()
        {
            ChartData chart = Chart();
            chart.tempos = new[] { new TempoPoint { beat = 0, bpm = 120 }, new TempoPoint { beat = 8, bpm = 240 } };
            Assert.That(BeatMath.BeatToSeconds(chart, 12), Is.EqualTo(5.403).Within(1e-10));
            Assert.That(BeatMath.SecondsToBeat(chart, 5.403), Is.EqualTo(12).Within(1e-10));
            Assert.That(BeatMath.BeatSecondsAt(chart, 8), Is.EqualTo(0.25));
            foreach (double beat in new[] { -4.0, 0, 7.5, 8, 12, 40 })
                Assert.That(BeatMath.SecondsToBeat(chart, BeatMath.BeatToSeconds(chart, beat)), Is.EqualTo(beat).Within(1e-10));
        }

        [Test]
        public void BeatMath_sakuya_theme_146bpm_first_beat_at_0_403()
        {
            ChartData chart = Chart(); chart.tempos[0].bpm = 146;
            Assert.That(BeatMath.BeatToSeconds(chart, 0), Is.EqualTo(0.403));
            Assert.That(BeatMath.BeatToSeconds(chart, 146), Is.EqualTo(60.403).Within(1e-10));
        }

        [Test]
        public void Judge_boundaries()
        {
            double[] deltas = { 0.08, 0.0801, 0.18, 0.1801, 0.25, 0.2501 };
            Judgement?[] expected = { Judgement.Perfect, Judgement.Good, Judgement.Good, Judgement.Miss, Judgement.Miss, null };
            for (int i = 0; i < deltas.Length; i++)
            {
                Assert.That(Judge.Of(deltas[i]), Is.EqualTo(expected[i]));
                Assert.That(Judge.Of(-deltas[i]), Is.EqualTo(expected[i]));
            }
        }

        [TestCase(700)]
        [TestCase(1400)]
        [TestCase(300)]
        [TestCase(1620)]
        public void Dish_note_close_time_is_on_beat_and_plate_reaches_note_position(double x)
        {
            RhythmSession s = Session(Dish(x: x)); Note n = s.Notes[0]; Trouble t = s.Troubles[0];
            Assert.That(n.CloseTime, Is.EqualTo(4.403).Within(1e-10));
            Assert.That(t.PlateAt(n.CloseTime).x, Is.EqualTo(n.X).Within(1));
            Assert.That(t.PlateAt(n.CloseTime).y, Is.EqualTo(n.Y).Within(1));
            Assert.That(t.PlateAt(n.CloseTime + 10).x, Is.EqualTo(t.PlateAt(n.CloseTime).x).Within(1e-6));
            Assert.That(t.PlateAt(n.CloseTime + 10).y, Is.EqualTo(t.PlateAt(n.CloseTime).y).Within(1e-6));
            Assert.That(t.PlateAt(t.StartTime - 10).x, Is.EqualTo(t.PlateAt(t.StartTime).x).Within(1e-6));
            Assert.That(t.PlateAt(t.StartTime - 10).y, Is.EqualTo(t.PlateAt(n.CloseTime - 1).y).Within(1e-6));
        }

        [TestCase(700, true, 440)]
        [TestCase(1400, false, 1660)]
        [TestCase(300, true, 120)]
        [TestCase(1620, false, 1800)]
        [TestCase(960, true, 700)]
        [TestCase(961, false, 1221)]
        public void Dish_fairy_walks_then_stumbles_two_beats_before(double x, bool left, double stumbleX)
        {
            RhythmSession s = Session(Dish(x: x)); Trouble t = s.Troubles[0];
            double stumble = BeatMath.BeatToSeconds(Chart(), 6);
            Assert.That(t.StartTime, Is.EqualTo(t.CloseTime - 3).Within(1e-10));
            Assert.That(t.FairyAt(t.StartTime).x, left ? Is.LessThan(0) : Is.GreaterThan(1920));
            Assert.That(t.FairyAt(stumble - 0.01).pose, Is.EqualTo("walk"));
            Assert.That(t.FairyAt(stumble).pose, Is.EqualTo("stumble"));
            Assert.That(t.FairyAt(stumble).x, Is.EqualTo(stumbleX).Within(1e-10));
            Assert.That(t.PlateAt(stumble).x,
                Is.EqualTo(stumbleX + (left ? 1 : -1) * RhythmConfig.FairyHandForward).Within(1e-10));
            Assert.That(t.FairyAt(stumble + 5).x, Is.EqualTo(t.FairyAt(stumble).x));
            Assert.That(t.FairyAt(t.StartTime + 1).x, Is.Not.EqualTo(t.FairyAt(t.StartTime).x));
        }

        [Test]
        public void Cirno_hold_note_is_at_tassel()
        {
            RhythmSession s = Session(Cirno()); Note n = s.Notes[0];
            Assert.That(n.Kind, Is.EqualTo(NoteKind.Hold));
            Assert.That(n.X, Is.EqualTo(344)); Assert.That(n.Y, Is.EqualTo(735));
            Assert.That(n.HoldSeconds, Is.EqualTo(1).Within(1e-10));
            Assert.That(n.AppearTime, Is.EqualTo(n.CloseTime - 2).Within(1e-10));
        }

        [Test]
        public void Tap_hit_resolves_plate_and_adds_combo()
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            s.Step(n.CloseTime, new[] { Input(n, n.CloseTime) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Hit));
            Assert.That(s.Troubles[0].State, Is.EqualTo(TroubleState.Resolved));
            Assert.That(s.Combo, Is.EqualTo(1)); Assert.That(s.MaxCombo, Is.EqualTo(1));
            Assert.That(s.Score, Is.EqualTo(300)); Assert.That(s.PerfectCount, Is.EqualTo(1));
            var events = s.TakeEvents(); Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].NoteId, Is.EqualTo(n.Id)); Assert.That(events[0].Result, Is.EqualTo(Judgement.Perfect));
            Assert.That(events[0].X, Is.EqualTo(n.X)); Assert.That(events[0].Y, Is.EqualTo(n.Y));
            Assert.That(s.TakeEvents().Count, Is.EqualTo(0));
        }

        [Test]
        public void Missed_tap_breaks_plate_and_reduces_mood_by_5()
        {
            RhythmSession s = Session(Dish(4), Dish(8));
            Note first = s.Notes[0], second = s.Notes[1];
            s.Step(first.CloseTime, new[] { Input(first, first.CloseTime) });
            Advance(s, second.CloseTime + 0.251);
            Assert.That(second.Status, Is.EqualTo(NoteStatus.Missed));
            Assert.That(s.Troubles[1].State, Is.EqualTo(TroubleState.Failed));
            Assert.That(s.Mood, Is.EqualTo(95)); Assert.That(s.Combo, Is.EqualTo(0));
            Assert.That(s.MaxCombo, Is.EqualTo(1)); Assert.That(s.MissCount, Is.EqualTo(1));
        }

        [Test]
        public void Early_press_outside_window_is_empty_tap()
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            s.Step(n.CloseTime - 0.3, new[] { Input(n, n.CloseTime - 0.3) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Pending)); Assert.That(s.TakeEvents().Count, Is.EqualTo(0));
            s.Step(n.CloseTime, new[] { Input(n, n.CloseTime) });
            Assert.That(n.Result, Is.EqualTo(Judgement.Perfect));
        }

        [TestCase(0.1)]
        [TestCase(3.0)]
        public void Input_time_is_used_even_if_step_is_late(double delay)
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            s.Step(n.CloseTime + delay, new[] { Input(n, n.CloseTime) });
            Assert.That(n.Result, Is.EqualTo(Judgement.Perfect));
        }

        [Test]
        public void Two_pointers_on_same_note_judge_once()
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            s.Step(n.CloseTime, new[] { Input(n, n.CloseTime, 1), Input(n, n.CloseTime, 2) });
            Assert.That(s.PerfectCount, Is.EqualTo(1)); Assert.That(s.TakeEvents().Count, Is.EqualTo(1));
        }

        [Test]
        public void Hold_released_early_is_miss_and_mood_minus_15()
        {
            RhythmSession s = Session(Cirno()); Note n = s.Notes[0];
            s.Step(n.CloseTime + 0.5, new[] { Input(n, n.CloseTime), Input(n, n.CloseTime + 0.5, phase: PointerPhase.Up) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Missed)); Assert.That(n.Result, Is.EqualTo(Judgement.Miss));
            Assert.That(s.Mood, Is.EqualTo(85)); Assert.That(s.Score, Is.EqualTo(0));
            Assert.That(s.Troubles[0].CurtainProgress(n.CloseTime + 0.5), Is.EqualTo(0));
        }

        [TestCase(0.0)]
        [TestCase(0.1)]
        public void Hold_kept_2_beats_closes_curtain(double downDelay)
        {
            RhythmSession s = Session(Cirno()); Note n = s.Notes[0];
            s.Step(n.CloseTime + downDelay, new[] { Input(n, n.CloseTime + downDelay) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Holding));
            var started = s.TakeEvents(); Assert.That(started.Count, Is.EqualTo(1));
            Assert.That(started[0].Kind, Is.EqualTo(JudgeEventKind.HoldStarted));
            Assert.That(started[0].NoteId, Is.EqualTo(n.Id));
            Assert.That(s.Score, Is.EqualTo(0)); Assert.That(s.Combo, Is.EqualTo(0));
            Assert.That(started[0].Result, Is.EqualTo(downDelay == 0 ? Judgement.Perfect : Judgement.Good));
            Assert.That(s.Troubles[0].CurtainProgress(n.CloseTime + 0.5), Is.EqualTo(0.5).Within(1e-10));
            s.Step(n.CloseTime + n.HoldSeconds, new[] { Input(n, n.CloseTime + n.HoldSeconds, phase: PointerPhase.Up) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Hit));
            var completed = s.TakeEvents(); Assert.That(completed.Count, Is.EqualTo(1));
            Assert.That(completed[0].Kind, Is.EqualTo(JudgeEventKind.Completed));
            Assert.That(completed[0].Result, Is.EqualTo(downDelay == 0 ? Judgement.Perfect : Judgement.Good));
            Assert.That(s.Score, Is.EqualTo(downDelay == 0 ? 300 : 200));
            Assert.That(s.GoodCount, Is.EqualTo(downDelay == 0 ? 0 : 1));
            Assert.That(s.Troubles[0].CurtainProgress(n.CloseTime + n.HoldSeconds), Is.EqualTo(1));
        }

        [Test]
        public void Hold_survives_tap_with_other_pointer()
        {
            RhythmSession s = Session(Cirno(), Dish(9)); Note hold = s.Notes[0], tap = s.Notes[1];
            s.Step(tap.CloseTime, new[] { Input(tap, tap.CloseTime, 2), Input(hold, hold.CloseTime, 1),
                Input(tap, tap.CloseTime, 2, PointerPhase.Up) });
            Assert.That(hold.Status, Is.EqualTo(NoteStatus.Holding));
            Advance(s, hold.CloseTime + hold.HoldSeconds);
            Assert.That(s.Combo, Is.EqualTo(2)); Assert.That(s.Score, Is.EqualTo(600));
        }

        [Test]
        public void Empty_tap_has_no_penalty()
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            s.Step(n.CloseTime, new[] { new PointerEvent(1, PointerPhase.Down, n.X + 131, n.Y, n.CloseTime) });
            Assert.That(s.Mood, Is.EqualTo(100)); Assert.That(s.MissCount, Is.EqualTo(0));
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Pending)); Assert.That(s.TakeEvents().Count, Is.EqualTo(0));
        }

        [Test]
        public void Mood_zero_fails_song()
        {
            RhythmSession s = Session(Cirno(4), Cirno(8), Cirno(12), Cirno(16), Cirno(20), Cirno(24), Cirno(28), Dish(32));
            Advance(s, s.Notes[6].CloseTime + 0.3);
            Assert.That(s.Mood, Is.EqualTo(0)); Assert.That(s.Failed, Is.True); Assert.That(s.MissCount, Is.EqualTo(7));
            Note n = s.Notes[7]; s.Step(n.CloseTime + 5, new[] { Input(n, n.CloseTime) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Pending)); Assert.That(s.Score, Is.EqualTo(0));
            Assert.That(s.TakeEvents().Count, Is.EqualTo(7));
        }

        [Test]
        public void Finished_after_length_beats()
        {
            RhythmSession s = Session(); Advance(s, 16.402); Assert.That(s.Finished, Is.False);
            Advance(s, 16.403); Assert.That(s.Finished, Is.True);
        }

        [Test]
        public void Chart_loaded_from_json_shape()
        {
            ChartData chart = new ChartData
            {
                tempos = new[] { new TempoPoint { beat = 0, bpm = 146 } }, offsetSeconds = 0.403, lengthBeats = 412,
                events = new[] { Dish(), new ChartEvent { beat = 64, kind = "cirno", x = 344, y = 735 } }
            };
            RhythmSession s = new RhythmSession(chart, 123);
            Assert.That(s.Seed, Is.EqualTo(123)); Assert.That(s.Notes.Count, Is.EqualTo(2)); Assert.That(s.Troubles.Count, Is.EqualTo(2));
            Assert.That(s.Notes[0].CloseTime, Is.EqualTo(0.403 + 8 * 60.0 / 146).Within(1e-10));
            Assert.That(s.Notes[1].CloseTime, Is.EqualTo(0.403 + 64 * 60.0 / 146).Within(1e-10));
            Assert.That(s.Troubles[0].StartTime, Is.EqualTo(0.403 + 2 * 60.0 / 146).Within(1e-10));
            Assert.That(s.Troubles[1].StartTime, Is.EqualTo(0.403 + 60 * 60.0 / 146).Within(1e-10));
            Assert.That(new ChartData().events, Is.Empty); Assert.That(new ChartData().tempos, Is.Empty);
            Assert.That(new ChartEvent().kind, Is.EqualTo(""));
        }

        [Test]
        public void Cirno_flight_and_frost_are_clamped()
        {
            RhythmSession s = Session(Cirno()); Trouble t = s.Troubles[0];
            Assert.That(t.CirnoAt(t.StartTime - 5), Is.EqualTo(t.CirnoAt(t.StartTime)));
            Assert.That(t.CirnoAt(t.StartTime).x, Is.LessThan(0)); Assert.That(t.CirnoAt(t.StartTime).y, Is.LessThan(0));
            Assert.That(t.CirnoAt(t.CloseTime), Is.EqualTo((175.0, 460.0)));
            Assert.That(t.CirnoAt(t.CloseTime + 5), Is.EqualTo(t.CirnoAt(t.CloseTime)));
            Assert.That(t.FrostProgress(t.CloseTime - 1), Is.EqualTo(0));
            Assert.That(t.FrostProgress(t.CloseTime + 0.5), Is.EqualTo(0.5).Within(1e-10));
            Assert.That(t.FrostProgress(t.CloseTime + 5), Is.EqualTo(1));
            Assert.That(t.CurtainProgress(t.CloseTime + 5), Is.EqualTo(0));
        }

        [Test]
        public void Timing_crosses_tempo_change_in_beats()
        {
            ChartData c = Chart(Cirno(7), Dish(10));
            c.tempos = new[] { new TempoPoint { beat = 0, bpm = 120 }, new TempoPoint { beat = 8, bpm = 240 } };
            RhythmSession s = new RhythmSession(c, 0);
            Assert.That(s.Notes[0].HoldSeconds, Is.EqualTo(0.75).Within(1e-10));
            Assert.That(s.Notes[1].AppearTime, Is.EqualTo(BeatMath.BeatToSeconds(c, 6)));
            Assert.That(s.Troubles[1].StartTime, Is.EqualTo(BeatMath.BeatToSeconds(c, 4)));
            double stumble = BeatMath.BeatToSeconds(c, 8);
            Assert.That(s.Troubles[1].FairyAt(stumble).pose, Is.EqualTo("stumble"));
        }

        [Test]
        public void Earliest_close_time_wins_even_when_chart_is_unsorted()
        {
            RhythmSession s = Session(Dish(8.25), Dish(8)); Note early = s.Notes[1];
            s.Step(early.CloseTime, new[] { Input(early, early.CloseTime) });
            Assert.That(early.Status, Is.EqualTo(NoteStatus.Hit)); Assert.That(s.Notes[0].Status, Is.EqualTo(NoteStatus.Pending));
        }

        [Test]
        public void Timeout_is_strict_and_hit_radius_is_inclusive()
        {
            RhythmSession s = Session(Dish()); Note n = s.Notes[0];
            Advance(s, n.CloseTime + 0.25); Assert.That(n.Status, Is.EqualTo(NoteStatus.Pending));
            s.Step(n.CloseTime + 0.25, new[] { new PointerEvent(1, PointerPhase.Down, n.X + 130, n.Y, n.CloseTime + 0.25) });
            Assert.That(n.Result, Is.EqualTo(Judgement.Miss)); Assert.That(s.Mood, Is.EqualTo(95));
        }

        [Test]
        public void Hold_down_in_miss_window_fails_immediately()
        {
            RhythmSession s = Session(Cirno()); Note n = s.Notes[0];
            s.Step(n.CloseTime + 0.2, new[] { Input(n, n.CloseTime + 0.2) });
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Missed)); Assert.That(s.Mood, Is.EqualTo(85));
            var events = s.TakeEvents(); Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Kind, Is.EqualTo(JudgeEventKind.Completed));
            Assert.That(events[0].Result, Is.EqualTo(Judgement.Miss));
        }

        [Test]
        public void Batched_and_incremental_steps_produce_same_combo_and_events()
        {
            RhythmSession batched = Session(Dish(4), Dish(8));
            RhythmSession incremental = Session(Dish(4), Dish(8));
            double time = batched.Notes[1].CloseTime;
            batched.Step(time, new[] { Input(batched.Notes[1], time) });
            Advance(incremental, incremental.Notes[0].CloseTime + 0.3);
            incremental.Step(time, new[] { Input(incremental.Notes[1], time) });
            Assert.That(batched.Combo, Is.EqualTo(incremental.Combo));
            Assert.That(batched.Mood, Is.EqualTo(incremental.Mood));
            var a = batched.TakeEvents(); var b = incremental.TakeEvents();
            Assert.That(a.Count, Is.EqualTo(b.Count));
            for (int i = 0; i < a.Count; i++) Assert.That(a[i].Result, Is.EqualTo(b[i].Result));
        }
    }
}
