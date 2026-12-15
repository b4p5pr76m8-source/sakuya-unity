#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class FeverTests
    {
        private const double Epsilon = 1e-7;
        private static ChartEvent Item(double beat, string kind = "dish") => new ChartEvent { beat = beat,kind = kind,x = 700,y = 420 };
        private static ChartData Chart(params ChartEvent[] extra) => new ChartData
        {
            tempos = new[] { new TempoPoint { beat = 0,bpm = 120 } }, offsetSeconds = 0.403,lengthBeats = 100,
            events = Enumerable.Range(1,6).Select(i => Item(i)).Concat(extra).Concat(new[] { Item(90) }).ToArray()
        };
        private static double Time(ChartData c, double beat) => BeatMath.BeatToSeconds(c,beat);
        private static void Advance(RhythmSession s, double time) => s.Step(time,Array.Empty<PointerEvent>());
        private static PointerEvent Input(Note n, double delta = 0) => new PointerEvent(n.Id,PointerPhase.Down,n.X,n.Y,n.CloseTime+delta);
        private static void Hit(RhythmSession s, Note n, double delta = 0) => s.Step(n.CloseTime+delta,new[] { Input(n,delta) });
        private static void Fill(RhythmSession s) { foreach (var n in s.Notes.Take(6)) Hit(s,n); }
        private static void Tap(RhythmSession s, double time, double x = 0, double y = 0) =>
            s.Step(time,new[] { new PointerEvent(99,PointerPhase.Down,x,y,time) });

        [TestCase(0,8)] [TestCase(0.1,12)]
        public void Small_target_is_first_bar_at_least_two_beats_after_charge(double delta, double expected)
        {
            var c = Chart(); var s = new RhythmSession(c,42);
            foreach (var n in s.Notes.Take(5)) Hit(s,n);
            Hit(s,s.Notes[5],delta);
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Small));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(expected));
            Assert.That(s.PendingTimeStop.TargetBeat % 4,Is.Zero);
            Assert.That(s.PendingTimeStop.TargetBeat-BeatMath.SecondsToBeat(c,s.LastChargeTime),Is.GreaterThanOrEqualTo(2-Epsilon));
            Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Watch),Is.False);
            Assert.That(s.ChargeStreak,Is.EqualTo(6));
        }
        [Test]
        public void Near_showcase_reserves_right_and_eligibility_is_eight_beats_before()
        {
            var c = Chart(); c.fevers = new[] { new FeverSection { beat = 24 } };
            var s = new RhythmSession(c,42); Fill(s);
            Assert.That(s.PendingTimeStop,Is.Null);
            Advance(s,Time(c,16));
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Large));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(24));
            Assert.That(s.AnticipationProgress(Time(c,20)),Is.EqualTo(0.5).Within(Epsilon));
            Tap(s,Time(c,24));
            Assert.That(s.TimeStops.Single().Kind,Is.EqualTo(TimeStopKind.Large));
        }
        [TestCase(16.03)]
        [TestCase(17)]
        [TestCase(22)]
        [TestCase(16 - RhythmConfig.BeatTolerance / 2)]
        [TestCase(22 + RhythmConfig.BeatTolerance / 2)]
        public void Right_earned_with_enough_lead_schedules_current_showcase(double chargeBeat)
        {
            var c = Chart(); c.events[5].beat = chargeBeat;
            c.fevers = new[] { new FeverSection { beat = 24 },new FeverSection { beat = 56 } };
            var s = new RhythmSession(c,42); Fill(s);
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Large));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(24));
            Tap(s,Time(c,24));
            Assert.That(s.TimeStops.Single().Kind,Is.EqualTo(TimeStopKind.Large));
            Assert.That(s.TimeStops.Single().StartBeat,Is.EqualTo(24).Within(Epsilon));
        }
        [TestCase(23)]
        [TestCase(22 + RhythmConfig.BeatTolerance * 2)]
        public void Right_earned_too_late_skips_showcase_and_starts_small_on_later_bar(double chargeBeat)
        {
            var c = Chart(); c.events[5].beat = chargeBeat;
            c.fevers = new[] { new FeverSection { beat = 24 },new FeverSection { beat = 56 } };
            var s = new RhythmSession(c,42); Fill(s);
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Small));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(28));
            Advance(s,Time(c,24)); Assert.That(s.TimeStops,Is.Empty);
            Tap(s,Time(c,28));
            Assert.That(s.TimeStops.Single().Kind,Is.EqualTo(TimeStopKind.Small));
            Assert.That(s.TimeStops.Single().StartBeat,Is.EqualTo(28).Within(Epsilon));
        }
        [Test]
        public void Showcase_too_near_last_note_falls_back_to_small_after_showcase()
        {
            var c = Chart(); c.events[5].beat = 20; c.events[6].beat = 28;
            c.fevers = new[] { new FeverSection { beat = 27 } };
            var s = new RhythmSession(c,42); Fill(s);
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Small));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(28));
            Advance(s,Time(c,27)); Assert.That(s.TimeStops,Is.Empty);
            Tap(s,Time(c,28));
            Assert.That(s.TimeStops.Single().Kind,Is.EqualTo(TimeStopKind.Small));
        }
        [TestCase(-0.24,0,0)] [TestCase(0.7,1920,1080)] [TestCase(0,700,420)]
        public void Anywhere_in_window_starts_immediately_and_consumes_down(double delta, double x, double y)
        {
            var c = Chart(Item(8+delta*2)); var s = new RhythmSession(c,42); Fill(s); s.TakeEvents();
            double time = Time(c,8)+delta;
            Assert.That(s.IsNowWindow(time),Is.True); Tap(s,time,x,y);
            Assert.That(s.LastTimeStopTime,Is.EqualTo(time)); Assert.That(s.TimeStopCount,Is.EqualTo(1));
            Assert.That(s.Knives,Is.Empty); Assert.That(s.TakeEvents(),Is.Empty);
            Assert.That(s.PerfectCount,Is.EqualTo(6)); Assert.That(s.HasTimeStopRight,Is.False);
            Assert.That(s.ChargeStreak,Is.Zero);
        }
        [Test]
        public void No_down_starts_at_exact_window_end_and_pause_does_not_repeat()
        {
            var c = Chart(); var s = new RhythmSession(c,42); Fill(s);
            Advance(s,Time(c,10)-0.001); Assert.That(s.TimeStopCount,Is.Zero);
            Advance(s,Time(c,10)); Assert.That(s.LastTimeStopTime,Is.EqualTo(Time(c,10)).Within(Epsilon));
            for (int i=0;i<10;i++) Advance(s,Time(c,10));
            Assert.That(s.TimeStopCount,Is.EqualTo(1));
        }
        [Test]
        public void Removal_is_inclusive_actual_start_to_end_plus_six_and_keeps_finished_and_active_hold()
        {
            var c = Chart(Item(7.4,"cirno"),Item(8),Item(13,"cirno"),Item(18),Item(18.1),Item(7.6));
            var s = new RhythmSession(c,42); Fill(s);
            Hit(s,s.Notes[6]); // Hold already in progress when the window opens.
            Hit(s,s.Notes[11],-0.1); // Judged just before window, stays judged.
            Tap(s,Time(c,8));
            Assert.That(s.Notes[6].Status,Is.EqualTo(NoteStatus.Holding));
            Assert.That(s.Notes[11].Status,Is.EqualTo(NoteStatus.Hit));
            foreach (var n in s.Notes.Skip(7).Take(3)) Assert.That(n.Status,Is.EqualTo(NoteStatus.Removed));
            Assert.That(s.Notes[10].Status,Is.EqualTo(NoteStatus.Pending));
            Advance(s,Time(c,10)); Assert.That(s.Notes[6].Status,Is.EqualTo(NoteStatus.Hit));
            Hit(s,s.Notes[10]); Assert.That(s.Notes[10].CloseTime,Is.EqualTo(Time(c,18.1)));
        }
        [TestCase(false,4,15,0)] [TestCase(true,8,30,16)]
        public void Length_recovery_and_knife_cap_follow_kind_and_actual_start(bool large, int beats, int recovery, int cap)
        {
            var c = Chart(Item(7)); if (large) c.fevers = new[] { new FeverSection { beat = 24 } };
            var s = new RhythmSession(c,42); Fill(s); Advance(s,Time(c,7.6));
            double start = Time(c,large ? 24 : 8)+0.1; Tap(s,start);
            var stop = s.TimeStops.Single(); int before = s.Mood;
            Assert.That(before,Is.EqualTo(95));
            Assert.That(stop.CutInEndTime-start,Is.EqualTo(large ? 0.5 : 0).Within(Epsilon));
            Assert.That(stop.EndTime,Is.EqualTo(large ? start+(beats+1)*0.5 : Time(c,12)).Within(Epsilon));
            s.Step(stop.EndTime-0.01,Enumerable.Range(0,30).Select(i => new PointerEvent(i,PointerPhase.Down,30,40,stop.CutInEndTime+0.01+i*0.005)).ToArray());
            Assert.That(s.Knives.Count,Is.EqualTo(cap)); Assert.That(s.Mood,Is.EqualTo(before));
            Advance(s,stop.EndTime+0.001);
            Assert.That(s.LastRecoveryAmount,Is.EqualTo(recovery)); Assert.That(s.Mood,Is.EqualTo(100));
            if (large) Assert.That(s.KnifeReleases.Single().Count,Is.EqualTo(cap));
            else { Assert.That(s.KnifeReleases,Is.Empty); Assert.That(stop.Tidy!.CollectedCount,Is.EqualTo(4)); }
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(1));
        }
        [Test]
        public void Right_survives_miss_and_custom_charge_requires_consecutive_successes()
        {
            var c = Chart(); c.fevers = new[] { new FeverSection { beat = 24 } };
            var s = new RhythmSession(c,42,3); Hit(s,s.Notes[0]);
            Advance(s,s.Notes[1].CloseTime+0.3); Assert.That(s.ChargeStreak,Is.Zero);
            foreach (var n in s.Notes.Skip(2).Take(3)) Hit(s,n,0.1);
            Assert.That(s.HasTimeStopRight,Is.True);
            Advance(s,s.Notes[5].CloseTime+0.3); Assert.That(s.HasTimeStopRight,Is.True);
            Assert.That(s.ChargeStreak,Is.Zero); Assert.That(s.ChargeEarnedCount,Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RhythmSession(c,42,0));
        }
        [Test]
        public void No_time_stop_can_start_after_last_normal_note()
        {
            var c = Chart(); c.events = c.events.Take(6).ToArray(); c.fevers = new[] { new FeverSection { beat = 24 } };
            var s = new RhythmSession(c,42); Fill(s); Advance(s,Time(c,90));
            Assert.That(s.TimeStops,Is.Empty); Assert.That(s.Knives,Is.Empty);
        }
        [Test]
        public void Charge_at_showcase_eligibility_timestamp_counts_for_large_stop()
        {
            var c = Chart(); c.events[5].beat = 16;
            c.fevers = new[] { new FeverSection { beat = 24 } };
            var s = new RhythmSession(c,42); Fill(s);
            Assert.That(s.PendingTimeStop!.Kind,Is.EqualTo(TimeStopKind.Large));
            Assert.That(s.PendingTimeStop.TargetBeat,Is.EqualTo(24));
        }
        [Test]
        public void Charge_from_an_ongoing_hold_does_not_overlap_the_current_stop()
        {
            var c = Chart(); c.events = new[] { Item(1),Item(3,"cirno"),Item(90) };
            var s = new RhythmSession(c,42,1); Hit(s,s.Notes[0]); Hit(s,s.Notes[1]);
            Tap(s,Time(c,4)); Advance(s,Time(c,5.1));
            Assert.That(s.Notes[1].Status,Is.EqualTo(NoteStatus.Hit));
            Assert.That(s.HasTimeStopRight,Is.True);
            Assert.That(s.PendingTimeStop!.TargetBeat,Is.EqualTo(12));
            Advance(s,Time(c,20));
            Assert.That(s.TimeStopCount,Is.EqualTo(2));
            Assert.That(s.TimeStops[1].StartTime,Is.GreaterThan(s.TimeStops[0].EndTime));
        }
        [Test]
        public void Multiple_stops_keep_world_clock_continuous_and_new_troubles_on_song_clock()
        {
            var c = Chart(Item(24),Item(25),Item(26),Item(27),Item(28),Item(29),Item(50));
            var s = new RhythmSession(c,42); Fill(s); Advance(s,Time(c,20));
            foreach (var n in s.Notes.Skip(6).Take(6)) Hit(s,n);
            Advance(s,Time(c,40)); Assert.That(s.TimeStopCount,Is.EqualTo(2));
            foreach (var stop in s.TimeStops)
            {
                Assert.That(s.WorldTime(stop.EndTime+0.001)-s.WorldTime(stop.EndTime-0.001),Is.EqualTo(0.001).Within(Epsilon));
                Assert.That(s.TroubleTime(stop.EndTime+0.001),Is.EqualTo(stop.EndTime+0.001));
            }
            Hit(s,s.Notes[12]); Assert.That(s.Notes[12].Status,Is.EqualTo(NoteStatus.Hit));
        }
        [TestCase(false,45)] [TestCase(true,60)]
        public void Recovery_adds_kind_amount_below_cap_and_pinch_can_reenter(bool large, int expected)
        {
            var c = Chart();
            c.events = Enumerable.Range(1,20).Select(i => Item(i))
                .Concat(Enumerable.Range(70,6).Select(i => Item(i))).Concat(new[] { Item(90) }).ToArray();
            if (large) c.fevers = new[] { new FeverSection { beat = 40 } };
            var s = new RhythmSession(c,42);
            Advance(s,Time(c,14.6));
            Assert.That(s.Mood,Is.EqualTo(30)); Assert.That(s.PinchEntryCount,Is.EqualTo(1));
            foreach (var n in s.Notes.Skip(14).Take(6)) Hit(s,n);
            Advance(s,Time(c,60)); Assert.That(s.Mood,Is.EqualTo(expected));
            Assert.That(s.IsPinch,Is.False);
            Advance(s,Time(c,76)); Assert.That(s.IsPinch,Is.True);
            Assert.That(s.PinchEntryCount,Is.EqualTo(2));
        }
        [Test]
        public void Automatic_small_tidy_uses_four_quarter_beats_and_late_frame_uses_actual_schedule()
        {
            var c = Chart(); var s = new RhythmSession(c,42); Fill(s);
            Advance(s,Time(c,20));
            Assert.That(s.TimeStops.Single().StartBeat,Is.EqualTo(10).Within(Epsilon));
            Assert.That(s.Knives,Is.Empty);
            var tidy = s.TimeStops.Single().Tidy!;
            Assert.That(tidy.Plates.All(p => p.Automatic),Is.True);
            Assert.That(tidy.Plates.Select(p => p.CollectedTime),Is.EqualTo(Enumerable.Range(0,4).Select(i => Time(c,11+i*0.25))));
            Assert.That(s.KnifeReleases,Is.Empty); Assert.That(s.FinaleBonus,Is.Zero);
        }
        [Test]
        public void Mixed_small_and_large_stops_are_identical_for_batched_and_incremental_inputs()
        {
            var c = Chart(Enumerable.Range(54,6).Select(b => Item(b)).ToArray());
            c.fevers = new[] { new FeverSection { beat = 80 } };
            c.tempos = new[] { new TempoPoint { beat = 0,bpm = 120 },new TempoPoint { beat = 12,bpm = 180 },new TempoPoint { beat = 82,bpm = 90 } };
            var batch = new RhythmSession(c,42); var live = new RhythmSession(c,42);
            var inputs = batch.Notes.Where(n => n.CloseTime < Time(c,90)).Select(n => Input(n))
                .Concat(new[] {8.6,10.2,80.4,82.3}.Select(b => new PointerEvent(99,PointerPhase.Down,0,0,Time(c,b))))
                .OrderBy(e => e.Time).ToArray();
            batch.Step(Time(c,99),inputs.Reverse().ToArray());
            foreach (var input in inputs) live.Step(input.Time,new[] { input });
            Advance(live,Time(c,99));
            Assert.That(batch.TimeStops.Select(f => f.Kind),Is.EqualTo(new[] { TimeStopKind.Small,TimeStopKind.Large }));
            Assert.That(batch.TimeStops.Select(f => f.StartTime),Is.EqualTo(live.TimeStops.Select(f => f.StartTime)));
            Assert.That(batch.Notes.Select(n => n.Status),Is.EqualTo(live.Notes.Select(n => n.Status)));
            Assert.That(batch.Knives,Is.EqualTo(live.Knives)); Assert.That(batch.KnifeReleases,Is.EqualTo(live.KnifeReleases));
            Assert.That(batch.TakeEvents(),Is.EqualTo(live.TakeEvents())); Assert.That(batch.Score,Is.EqualTo(live.Score));
            Assert.That(batch.Mood,Is.EqualTo(live.Mood)); Assert.That(batch.Accuracy,Is.EqualTo(live.Accuracy));
            Assert.That(batch.FinaleBonus,Is.EqualTo(live.FinaleBonus)); Assert.That(batch.ChargeStreak,Is.EqualTo(live.ChargeStreak));
        }
        [TestCase(4000, 3500, 500, 0.95, Rank.S)]
        [TestCase(4000, 3499, 501, 0.9499, Rank.A)]
        [TestCase(8, 5, 3, 0.85, Rank.A)]
        [TestCase(4, 1, 3, 0.70, Rank.B)]
        [TestCase(4000, 999, 3001, 0.6999, Rank.C)]
        public void Rank_thresholds(int count, int perfect, int good, double accuracy, Rank rank)
        {
            var c = new ChartData
            {
                tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } }, lengthBeats = count + 2,
                events = Enumerable.Range(1, count).Select(i => Item(i)).ToArray()
            };
            var s = new RhythmSession(c, 42,count + 1);
            s.Step(Time(c, c.lengthBeats), s.Notes.Select((n, i) => Input(n, i < perfect ? 0 : 0.1)).ToArray());
            Assert.That(s.GoodCount, Is.EqualTo(good));
            Assert.That(s.Accuracy, Is.EqualTo(accuracy).Within(Epsilon)); Assert.That(s.FinalRank, Is.EqualTo(rank));
        }

    }
}
