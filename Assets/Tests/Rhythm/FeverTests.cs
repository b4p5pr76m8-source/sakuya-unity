#nullable enable
using System;
using System.Linq;
using NUnit.Framework;

namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class FeverTests
    {
        private const double Epsilon = 1e-9;
        private static ChartEvent Item(double beat, string kind = "dish") =>
            new ChartEvent { beat = beat, kind = kind, x = 700, y = 420 };
        private static ChartData Chart(params ChartEvent[] extra) => new ChartData
        {
            tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } },
            offsetSeconds = 0.403, lengthBeats = 80,
            fevers = new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 48 } },
            events = Enumerable.Range(1, 6).Select(i => Item(i)).Concat(extra).ToArray()
        };
        private static double Time(ChartData chart, double beat) => BeatMath.BeatToSeconds(chart, beat);
        private static void Advance(RhythmSession s, double time) => s.Step(time, Array.Empty<PointerEvent>());
        private static PointerEvent Input(Note note, double delta = 0) =>
            new PointerEvent(note.Id, PointerPhase.Down, note.X, note.Y, note.CloseTime + delta);
        private static void Hit(RhythmSession s, Note n, double delta = 0) =>
            s.Step(n.CloseTime + delta, new[] { Input(n, delta) });
        private static Note Watch(RhythmSession s, int index = 0) => s.Notes.Where(n => n.Kind == NoteKind.Watch).ElementAt(index);
        private static void Fill(RhythmSession s)
        {
            foreach (Note note in s.Notes.Take(6)) Hit(s, note);
        }
        private static RhythmSession Frozen(ChartData c)
        {
            var s = new RhythmSession(c, 42); Fill(s); Hit(s, Watch(s)); return s;
        }

        [Test]
        public void Charge_fills_by_perfect_and_good_and_caps_at_N()
        {
            var s = new RhythmSession(Chart(Item(17)), 42);
            foreach (Note n in s.Notes.Where(n => n.Kind == NoteKind.Tap)) Hit(s, n, n.Id % 2 == 0 ? 0 : 0.1);
            Assert.That(s.GoodCount, Is.GreaterThan(0));
            Assert.That(s.ChargeStreak, Is.EqualTo(6));
        }

        [Test]
        public void Custom_N_requires_consecutive_normals_and_preserves_earned_right_on_miss()
        {
            var s = new RhythmSession(Chart(Item(7),Item(8),Item(9)),42,3);
            Hit(s,s.Notes[0]); Hit(s,s.Notes[1],0.1);
            Assert.That(s.HasTimeStopRight,Is.False);
            Advance(s,s.Notes[2].CloseTime+0.3);
            Assert.That(s.ChargeStreak,Is.EqualTo(0));
            Hit(s,s.Notes[3]); Hit(s,s.Notes[4],0.1);
            Assert.That(s.HasTimeStopRight,Is.False);
            Hit(s,s.Notes[5]);
            Assert.That(s.HasTimeStopRight,Is.True);
            Assert.That(s.ChargeEarnedCount,Is.EqualTo(1));
            Assert.That(s.LastChargeTime,Is.EqualTo(s.Notes[5].CloseTime).Within(Epsilon));
            Advance(s,s.Notes[6].CloseTime+0.3);
            Assert.That(s.ChargeStreak,Is.EqualTo(0));
            Assert.That(s.HasTimeStopRight,Is.True);
            Hit(s,s.Notes[7]); Hit(s,s.Notes[8]);
            Assert.That(s.ChargeEarnedCount,Is.EqualTo(1));
            Hit(s,Watch(s));
            Assert.That(s.HasTimeStopRight,Is.False);
            Assert.That(s.ChargeStreak,Is.EqualTo(0));
        }

        [Test]
        public void Watch_never_appears_without_right_and_N_must_be_positive()
        {
            var s = new RhythmSession(Chart(),42);
            foreach (var n in s.Notes.Take(5)) Hit(s,n);
            Advance(s,Watch(s).AppearTime);
            Assert.That(s.HasTimeStopRight,Is.False);
            Assert.That(Watch(s).Status,Is.EqualTo(NoteStatus.Removed));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RhythmSession(Chart(),42,0));
            Assert.That(NightCatalog.All[0].ChargeCombo,Is.EqualTo(RhythmConfig.DefaultChargeCombo));
        }

        [TestCase(0,100)]
        [TestCase(1,100)]
        [TestCase(8,90)]
        [TestCase(14,60)]
        public void Recovery_occurs_once_at_S_plus_9_and_caps_at_initial_mood(int misses,int expected)
        {
            ChartData c = Chart(Enumerable.Range(0,misses).Select(i => Item(7+i)).ToArray());
            var s = new RhythmSession(c,42); Fill(s);
            Advance(s,Time(c,21)); Hit(s,Watch(s));
            int before = s.Mood;
            Advance(s,Time(c,33)-0.001);
            Assert.That(s.Mood,Is.EqualTo(before));
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(0));
            Advance(s,Time(c,33));
            Assert.That(s.Mood,Is.EqualTo(expected));
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(1));
            Assert.That(s.IsRecoverySmile(Time(c,33)),Is.True);
            Assert.That(s.IsRecoverySmile(Time(c,34)),Is.False);
            Assert.That(s.LastRecoveryTime,Is.EqualTo(Time(c,33)).Within(Epsilon));
            Advance(s,Time(c,40));
            Assert.That(s.Mood,Is.EqualTo(expected));
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(1));
        }

        [Test]
        public void Pinch_enters_once_then_recovers_and_can_enter_again_in_late_or_incremental_steps()
        {
            ChartData c = Chart(Enumerable.Range(0,14).Select(i => Item(7+i))
                .Concat(Enumerable.Range(0,6).Select(i => Item(34+i))).ToArray());
            var s = new RhythmSession(c,42); Fill(s); Advance(s,Time(c,21));
            Assert.That(s.IsPinch,Is.True);
            Assert.That(s.PinchEntryCount,Is.EqualTo(1));
            Advance(s,Time(c,22)); Assert.That(s.PinchEntryCount,Is.EqualTo(1));
            Hit(s,Watch(s)); Advance(s,Time(c,33));
            Assert.That(s.IsPinch,Is.False);
            Advance(s,Time(c,40));
            Assert.That(s.IsPinch,Is.True);
            Assert.That(s.PinchEntryCount,Is.EqualTo(2));
            Assert.That(s.LastPinchTime,Is.EqualTo(Time(c,39)+RhythmConfig.MissWindow).Within(Epsilon));
            var batch = new RhythmSession(c,42); Fill(batch); Hit(batch,Watch(batch));
            Advance(batch,Time(c,40));
            Assert.That(batch.Mood,Is.EqualTo(s.Mood));
            Assert.That(batch.PinchEntryCount,Is.EqualTo(s.PinchEntryCount));
            Assert.That(batch.MoodRecoveryCount,Is.EqualTo(1));
        }

        [TestCase(-0.1)]
        [TestCase(0.1)]
        public void Cutin_starts_at_actual_hit_and_anticipation_requires_right(double delta)
        {
            ChartData c = Chart(); var s = new RhythmSession(c,42);
            Assert.That(s.IsAnticipating(Time(c,16)),Is.False);
            Fill(s);
            Assert.That(s.IsAnticipating(Time(c,15.9)),Is.False);
            Assert.That(s.IsAnticipating(Time(c,16)),Is.True);
            Assert.That(s.AnticipationProgress(Time(c,20)),Is.EqualTo(0.5).Within(Epsilon));
            Hit(s,Watch(s),delta);
            double hit = Time(c,24)+delta;
            Assert.That(s.IsCutIn(hit),Is.True);
            Assert.That(s.IsCutIn(Time(c,25)+0.001),Is.False);
            Assert.That(s.IsAnticipating(hit),Is.False);
            Assert.That(s.CutInEndTime,Is.EqualTo(Time(c,25)).Within(Epsilon));
        }

        [Test]
        public void Watch_appears_when_charge_full_four_beats_before()
        {
            var s = new RhythmSession(Chart(), 42); Note w = Watch(s);
            Assert.That(w.Status, Is.EqualTo(NoteStatus.Waiting));
            Assert.That(w.TroubleId, Is.EqualTo(-1));
            Assert.That(w.X, Is.EqualTo(960).Within(Epsilon));
            Assert.That(w.Y, Is.EqualTo(480).Within(Epsilon));
            Fill(s); Advance(s, w.AppearTime - 0.001);
            Assert.That(w.Status, Is.EqualTo(NoteStatus.Waiting));
            Assert.That(w.AppearTime, Is.EqualTo(w.CloseTime - 2).Within(Epsilon));
            Advance(s, w.AppearTime); Assert.That(w.Status, Is.EqualTo(NoteStatus.Pending));
        }

        [Test]
        public void Watch_removed_when_charge_fills_inside_last_four_beats()
        {
            ChartData c = Chart(Item(26, "bonus")); c.events[5].beat = 21;
            var s = new RhythmSession(c, 42); Fill(s);
            Assert.That(s.ChargeStreak, Is.EqualTo(6));
            Assert.That(Watch(s).Status, Is.EqualTo(NoteStatus.Removed));
            Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Bonus), Is.False);
        }

        [Test]
        public void Hitting_watch_freezes_for_9_beats_and_resets_charge()
        {
            ChartData c = Chart(); RhythmSession s = Frozen(c);
            Assert.That(s.ChargeStreak, Is.EqualTo(0));
            Assert.That(s.IsFrozen(Time(c, 24)), Is.True);
            Assert.That(s.IsFrozen(Time(c, 32.9)), Is.True);
            Assert.That(s.IsFrozen(Time(c, 33)), Is.False);
            Assert.That(s.IsFrozen(Time(c, 23.9)), Is.False);
            Assert.That(s.WorldTime(Time(c, 32.9)), Is.EqualTo(Time(c, 24)).Within(Epsilon));
            Assert.That(s.WorldTime(Time(c, 33)), Is.EqualTo(Time(c, 33)).Within(Epsilon));
            Assert.That(s.ActiveFeverAt(Time(c, 25)), Is.SameAs(c.fevers[0]));
            Assert.That(s.ActiveFeverAt(Time(c, 33)), Is.Null);
            Assert.That(s.Combo, Is.EqualTo(6)); Assert.That(s.Score, Is.EqualTo(1800));
            Assert.That(s.PerfectCount, Is.EqualTo(6)); Assert.That(s.TakeEvents().Count, Is.EqualTo(7));
        }

        [Test]
        public void Hitting_watch_removes_normal_notes_in_section_and_never_creates_bonus()
        {
            ChartData c = Chart(Item(25), Item(27, "cirno"), Item(26, "bonus"));
            RhythmSession s = Frozen(c);
            foreach (Note n in s.Notes.Skip(6).Take(2))
            {
                Assert.That(n.Status, Is.EqualTo(NoteStatus.Removed));
                Assert.That(s.Troubles[n.TroubleId].State, Is.EqualTo(TroubleState.Removed));
            }
            Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Bonus), Is.False);
            Advance(s, Time(c, 34));
            Assert.That(s.MissCount, Is.EqualTo(0)); Assert.That(s.Mood, Is.EqualTo(100));
        }

        [Test]
        public void Normal_notes_after_section_keep_original_close_times()
        {
            ChartData c = Chart(Item(39)); RhythmSession s = Frozen(c); Note n = s.Notes[6];
            Assert.That(n.CloseTime, Is.EqualTo(Time(c, 39)).Within(Epsilon)); Hit(s, n);
            Assert.That(n.Status, Is.EqualTo(NoteStatus.Hit));
        }

        [TestCase(-0.2)]
        [TestCase(0.2)]
        [TestCase(0.3)]
        public void Missing_watch_keeps_charge_full_and_normal_notes_play_and_bonus_removed(double delta)
        {
            ChartData c = Chart(Item(26), Item(27, "bonus")); var s = new RhythmSession(c, 42); Fill(s);
            Hit(s, Watch(s), delta);
            Assert.That(s.IsFrozen(Time(c, 26)), Is.False); Assert.That(s.ChargeStreak, Is.EqualTo(6));
            Assert.That(s.HasTimeStopRight,Is.True);
            Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Bonus), Is.False);
            Hit(s, s.Notes[6]); Assert.That(s.PerfectCount, Is.EqualTo(7));
            Assert.That(s.Mood, Is.EqualTo(100)); Assert.That(s.MissCount, Is.EqualTo(0));
            Advance(s,Time(c,34));
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(0));
        }

        [Test]
        public void Watch_retries_at_next_section_after_miss()
        {
            ChartData c = Chart(Item(50, "bonus")); var s = new RhythmSession(c, 42); Fill(s);
            Advance(s, Watch(s).CloseTime + 0.3); Hit(s, Watch(s, 1));
            Assert.That(s.IsFrozen(Time(c, 48)), Is.True);
            Assert.That(s.ChargeStreak, Is.EqualTo(0)); Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Bonus), Is.False);
        }

        [TestCase(23.5)]
        [TestCase(33)]
        public void Bonus_outside_any_section_throws(double beat)
        {
            Assert.Throws<ArgumentException>(() => new RhythmSession(Chart(Item(beat, "bonus")), 42));
        }

        [Test]
        public void Accuracy_counts_only_normal_notes()
        {
            ChartData c = Chart(Item(25), Item(26, "bonus"), Item(39), Item(40)); RhythmSession s = Frozen(c);
            Hit(s, s.Notes[7], 0.1); Advance(s, Time(c, 41));
            Assert.That(s.Accuracy, Is.EqualTo(6.6 / 8).Within(Epsilon));
            Assert.That(s.FinalRank, Is.Null);
            Assert.That(new RhythmSession(Chart(), 42).Accuracy, Is.EqualTo(0).Within(Epsilon));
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
            var s = new RhythmSession(c, 42);
            s.Step(Time(c, c.lengthBeats), s.Notes.Select((n, i) => Input(n, i < perfect ? 0 : 0.1)).ToArray());
            Assert.That(s.GoodCount, Is.EqualTo(good));
            Assert.That(s.Accuracy, Is.EqualTo(accuracy).Within(Epsilon)); Assert.That(s.FinalRank, Is.EqualTo(rank));
        }

        [Test]
        public void Failed_song_has_no_rank()
        {
            int missCount = (int)Math.Ceiling((double)RhythmConfig.InitialMood / RhythmConfig.CirnoMissPenalty);
            ChartData c = Chart();
            c.events = Enumerable.Range(1, missCount).Select(i => Item(i * 4, "cirno")).ToArray();
            c.lengthBeats = Math.Max(c.lengthBeats, missCount * 4 + 4);
            var s = new RhythmSession(c, 42); Advance(s, Time(c, c.lengthBeats));
            Assert.That(s.Finished, Is.True); Assert.That(s.Failed, Is.True); Assert.That(s.FinalRank, Is.Null);
        }

        [TestCase(19.5, true)]
        [TestCase(20.0, false)]
        public void Charge_is_checked_before_equal_time_input(double lastBeat, bool appears)
        {
            ChartData c = Chart(); c.events[5].beat = lastBeat;
            var batch = new RhythmSession(c, 42); var incremental = new RhythmSession(c, 42);
            PointerEvent[] inputs = batch.Notes.Take(6).Select(n => Input(n)).ToArray();
            batch.Step(Time(c, 21), inputs);
            foreach (PointerEvent input in inputs) incremental.Step(input.Time, new[] { input });
            Advance(incremental, Time(c, 21));
            Assert.That(Watch(batch).Status, Is.EqualTo(appears ? NoteStatus.Pending : NoteStatus.Removed));
            Assert.That(Watch(incremental).Status, Is.EqualTo(Watch(batch).Status));
            Assert.That(batch.ChargeStreak, Is.EqualTo(6));
        }

        [TestCase(18.0, true)]
        [TestCase(18.5, false)]
        public void Charge_from_hold_completion_is_processed_at_its_song_time(double holdBeat, bool appears)
        {
            ChartData c = Chart(); c.events[5] = Item(holdBeat, "cirno");
            var s = new RhythmSession(c, 42); Fill(s);
            Assert.That(s.ChargeStreak, Is.EqualTo(5));
            Advance(s, Time(c, 21));
            Assert.That(s.ChargeStreak, Is.EqualTo(6));
            Assert.That(Watch(s).Status, Is.EqualTo(appears ? NoteStatus.Pending : NoteStatus.Removed));
        }

        [Test]
        public void Earlier_misses_are_processed_before_watch_appearance_even_in_late_step()
        {
            int missCount = (int)Math.Ceiling((double)RhythmConfig.InitialMood / RhythmConfig.CirnoMissPenalty);
            ChartData c = Chart();
            c.events = c.events.Concat(Enumerable.Range(0, missCount).Select(i => Item(17 + i * 0.5, "cirno"))).ToArray();
            // Keep every miss deadline before the watch appears, with the charge already full.
            int extraBeats = (int)Math.Ceiling(missCount * 0.5);
            foreach (FeverSection fever in c.fevers) fever.beat += extraBeats;
            c.lengthBeats += extraBeats;
            var batch = new RhythmSession(c, 42); var incremental = new RhythmSession(c, 42);
            Fill(batch); Fill(incremental);
            Assert.That(batch.ChargeStreak, Is.EqualTo(RhythmConfig.DefaultChargeCombo));
            double lateTime = Watch(batch).AppearTime + 0.5;
            Advance(batch, lateTime);
            foreach (Note note in incremental.Notes.Skip(6).Take(missCount)) Advance(incremental, note.CloseTime + 0.3);
            Advance(incremental, lateTime);
            Assert.That(batch.Failed, Is.True);
            Assert.That(incremental.Failed, Is.True);
            Assert.That(Watch(batch).Status, Is.EqualTo(NoteStatus.Waiting));
            Assert.That(batch.MissCount, Is.EqualTo(missCount));
            Assert.That(batch.MissCount, Is.EqualTo(incremental.MissCount));
            Assert.That(Watch(batch).Status, Is.EqualTo(Watch(incremental).Status));
        }

        [TestCase(-0.1)]
        [TestCase(0.1)]
        public void Good_watch_uses_fixed_section_times_and_large_inclusive_hit_radius(double delta)
        {
            ChartData c = Chart(); var s = new RhythmSession(c, 42); Fill(s); Note w = Watch(s);
            var input = new PointerEvent(99, PointerPhase.Down, w.X + 170, w.Y, w.CloseTime + delta);
            s.Step(input.Time, new[] { input });
            Assert.That(w.Result, Is.EqualTo(Judgement.Good));
            Assert.That(s.IsFrozen(Time(c, 24)), Is.True);
            Assert.That(s.WorldTime(Time(c, 28)), Is.EqualTo(Time(c, 24)).Within(Epsilon));
            Assert.That(s.GoodCount, Is.EqualTo(0)); Assert.That(s.Score, Is.EqualTo(1800));
        }

        [Test]
        public void Watch_radius_excludes_points_outside()
        {
            var s = new RhythmSession(Chart(),42); Fill(s); Note w = Watch(s);
            s.Step(w.CloseTime,new[] { new PointerEvent(99,PointerPhase.Down,w.X + 170.01,w.Y,w.CloseTime) });
            Assert.That(w.Status,Is.EqualTo(NoteStatus.Pending)); Hit(s,w);
            Assert.That(w.Status,Is.EqualTo(NoteStatus.Hit));
        }

        [Test]
        public void Fever_times_follow_tempo_changes_and_unsorted_sections()
        {
            ChartData c = Chart(Item(26, "bonus"));
            c.fevers = c.fevers.Reverse().ToArray();
            c.tempos = new[] { new TempoPoint { beat = 0, bpm = 120 },
                new TempoPoint { beat = 22, bpm = 180 }, new TempoPoint { beat = 27, bpm = 90 } };
            var s = new RhythmSession(c, 42); Fill(s); Note w = Watch(s, 1); Hit(s, w);
            Assert.That(w.AppearTime, Is.EqualTo(Time(c, 20)).Within(Epsilon));
            Assert.That(s.CutInEndTime, Is.EqualTo(Time(c, 25)).Within(Epsilon));
            Assert.That(s.IsFrozen(Time(c, 32.9)), Is.True);
            Assert.That(s.IsFrozen(Time(c, 33)), Is.False);
            Assert.That(s.WorldTime(Time(c, 29)), Is.EqualTo(Time(c, 24)).Within(Epsilon));
            Advance(s,Time(c,33)-0.001);
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(0));
            Advance(s,Time(c,33));
            Assert.That(s.LastRecoveryTime,Is.EqualTo(Time(c,33)).Within(Epsilon));
            Assert.That(s.MoodRecoveryCount,Is.EqualTo(1));
        }

        [Test]
        public void Bonus_before_normal_event_does_not_break_trouble_lookup_and_unknown_kind_throws()
        {
            ChartData c = Chart(Item(26, "bonus"), Item(39)); RhythmSession s = Frozen(c); Hit(s, s.Notes[6]);
            Assert.That(s.Notes[6].TroubleId, Is.EqualTo(6));
            Assert.That(s.Troubles[6].State, Is.EqualTo(TroubleState.Resolved));
            Assert.Throws<ArgumentException>(() => new RhythmSession(Chart(Item(25, "unknown")), 42));
        }

        [Test]
        public void Batched_and_incremental_steps_give_same_fever_result()
        {
            ChartData c = Chart(Item(25), Item(26, "bonus"), Item(39));
            var batch = new RhythmSession(c, 42); var incremental = new RhythmSession(c, 42);
            PointerEvent[] inputs = batch.Notes.Take(6).Select(n => Input(n))
                .Concat(new[] { Input(Watch(batch)), new PointerEvent(99,PointerPhase.Down,50,50,Time(c,26)), Input(batch.Notes[7], 0.1) }).ToArray();
            batch.Step(Time(c, 41), inputs.Reverse().ToArray());
            foreach (PointerEvent input in inputs) incremental.Step(input.Time, new[] { input });
            Advance(incremental, Time(c, 41));
            Assert.That(batch.ChargeStreak, Is.EqualTo(incremental.ChargeStreak));
            Assert.That(batch.Score, Is.EqualTo(incremental.Score));
            Assert.That(batch.IsFrozen(Time(c, 27)), Is.EqualTo(incremental.IsFrozen(Time(c, 27))));
            Assert.That(batch.Notes.Select(n => n.Status), Is.EqualTo(incremental.Notes.Select(n => n.Status)));
            Assert.That(batch.TakeEvents().Select(e => e.Result), Is.EqualTo(incremental.TakeEvents().Select(e => e.Result)));
        }
    }
}
