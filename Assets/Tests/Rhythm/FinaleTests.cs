#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class FinaleTests
    {
        private static ChartEvent Item(double beat, string kind = "dish") =>
            new ChartEvent { beat = beat, kind = kind, x = 700, y = 420 };
        private static ChartData Chart(bool reverse = false) => new ChartData
        {
            tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } }, offsetSeconds = 0.403, lengthBeats = 80,
            fevers = reverse ? new[] { new FeverSection { beat = 48 }, new FeverSection { beat = 24 } } :
                new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 48 } },
            events = new[] { Item(14), Item(39.5), Item(70), Item(26,"bonus"), Item(50,"bonus") }
        };
        private static double T(ChartData c, double beat) => BeatMath.BeatToSeconds(c,beat);
        private static void Advance(RhythmSession s, double time) => s.Step(time,Array.Empty<PointerEvent>());
        private static PointerEvent Down(double time, double x = 20, double y = 30) =>
            new PointerEvent(99,PointerPhase.Down,x,y,time);
        private static void Hit(RhythmSession s, Note n, double delta = 0) =>
            s.Step(n.CloseTime + delta,new[] { Down(n.CloseTime + delta,n.X,n.Y) });
        private static Note At(RhythmSession s, NoteKind kind, int index = 0) =>
            s.Notes.Where(n => n.Kind == kind).OrderBy(n => n.CloseTime).ElementAt(index);
        private static void Trigger(RhythmSession s, ChartData c, double beat, double delta = 0) =>
            s.Step(T(c,beat)+delta,new[] { Down(T(c,beat)+delta) });
        private static RhythmSession Frozen(ChartData c, double delta = 0)
        {
            var s = new RhythmSession(c,42,1); Hit(s,At(s,NoteKind.Tap)); Trigger(s,c,24,delta); return s;
        }
        [TestCase(0,0)] [TestCase(1920,1080)] [TestCase(960,540)] [TestCase(700,420)]
        public void Every_frozen_world_down_targets_nearest_plate_without_judgement(double x, double y)
        {
            var c = Chart(); var s = Frozen(c); s.TakeEvents();
            double time = T(c,25.3);
            var feast = s.TimeStops[0].Feast!; int nearest = feast.Nearest(x,y,time);
            s.Step(time,new[] { Down(time,x,y) });
            var k = s.Knives.Last();
            Assert.That(k.PlateIndex,Is.EqualTo(nearest));
            var target = feast.AirPosition(nearest,time);
            Assert.That(Math.Sqrt((target.x-k.X)*(target.x-k.X)+(target.y-k.Y)*(target.y-k.Y)),Is.EqualTo(62).Within(1e-8)); Assert.That(k.Automatic,Is.False);
            Assert.That(s.Score,Is.EqualTo(300 + s.Knives.Count * RhythmConfig.KnifeScore));
            Assert.That(s.TakeEvents(),Is.Empty);
            Assert.That(s.Combo,Is.EqualTo(1)); Assert.That(s.MaxCombo,Is.EqualTo(1));
            Assert.That(s.Mood,Is.EqualTo(100)); Assert.That(s.Accuracy,Is.EqualTo(1));
            Assert.That(s.ChargeStreak,Is.EqualTo(0)); Assert.That(s.HasTimeStopRight,Is.False);
            Assert.That(s.ChargeEarnedCount,Is.EqualTo(1));
            Assert.That(s.PerfectCount,Is.EqualTo(1)); Assert.That(s.GoodCount,Is.EqualTo(0)); Assert.That(s.MissCount,Is.EqualTo(0));
        }
        [TestCase(-0.1)] [TestCase(0.1)]
        public void Cutin_and_outside_world_do_not_throw_even_for_early_or_late_window_press(double delta)
        {
            var c = Chart(); var s = Frozen(c,delta);
            foreach (double beat in new[] { 24.4,24.7 })
                s.Step(T(c,beat),new[] { Down(T(c,beat)) });
            Assert.That(s.Knives,Is.Empty);
            Advance(s,s.CutInEndTime+0.001);
            int count = s.Knives.Count;
            s.Step(T(c,25.3),new[] { new PointerEvent(99,PointerPhase.Up,0,0,T(c,25.3)) });
            Assert.That(s.Knives.Count,Is.EqualTo(count));
            Advance(s,T(c,34)); count = s.Knives.Count;
            s.Step(T(c,34.1),new[] { Down(T(c,34.1)) });
            Assert.That(s.Knives.Count,Is.EqualTo(count));
        }
        [Test]
        public void Without_activation_there_are_no_knives_or_release_and_bonus_never_exists()
        {
            var c = Chart(); var s = new RhythmSession(c,42);
            s.Step(T(c,27),new[] { Down(T(c,26)) }); Advance(s,T(c,60));
            Assert.That(s.Knives,Is.Empty); Assert.That(s.KnifeReleases,Is.Empty);
            Assert.That(s.Notes.Any(n => n.Kind == NoteKind.Bonus),Is.False);
            Assert.That(s.FinaleBonus,Is.EqualTo(0)); Assert.That(s.FinaleReleased,Is.False);
        }
        [Test]
        public void Cap_includes_automatic_throws_and_ignored_downs_do_not_score()
        {
            var c = Chart(); var s = Frozen(c);
            var inputs = Enumerable.Range(0,30).Select(i => Down(T(c,26.1 + i * 0.01),i,i)).ToArray();
            s.Step(T(c,32.9),inputs);
            Assert.That(s.Knives.Count,Is.EqualTo(RhythmConfig.MaxKnives));
            Assert.That(s.Knives.Count(k => k.Automatic),Is.EqualTo(1));
            Assert.That(s.Score,Is.EqualTo(300 + RhythmConfig.MaxKnives * RhythmConfig.KnifeScore));
        }
        [Test]
        public void Without_player_throws_all_twelve_plates_are_hit_before_resume()
        {
            var c = Chart(); var s = Frozen(c);
            Advance(s,T(c,33)+0.001);
            Assert.That(s.Knives.Count,Is.EqualTo(12));
            Assert.That(s.Knives.All(k => k.Automatic && k.ImpactTime < T(c,33)),Is.True);
            Assert.That(s.Knives.Select(k => k.CreatedTime),
                Is.EqualTo(RhythmConfig.FeastAutoBeats.Select(beat => T(c,25+beat))));
            Assert.That(s.Knives.Select(k => k.PlateIndex),Is.EqualTo(RhythmConfig.FeastAutoOrder));
            Assert.That(s.TimeStops[0].Feast!.HitCount,Is.EqualTo(12));
        }
        [TestCase(1)] [TestCase(5)] [TestCase(12)]
        public void Player_hits_reduce_automatic_count_to_the_twelve_plate_minimum(int manual)
        {
            var c = Chart(); var s = Frozen(c);
            s.Step(T(c,25.5),Enumerable.Range(0,manual).Select(i => Down(T(c,25.1+i*0.01))).ToArray());
            Advance(s,T(c,33));
            Assert.That(s.Knives.Count(k => k.Automatic),Is.EqualTo(12-manual));
            Assert.That(s.Knives.Select(k => k.PlateIndex).Distinct().Count(),Is.EqualTo(12));
            Assert.That(s.TimeStops[0].Feast!.HitCount,Is.EqualTo(12));
        }
        [TestCase(false,false)] [TestCase(true,false)] [TestCase(true,true)]
        public void Every_stop_releases_once_and_finale_doubles_bonus_instead_of_knives(bool previous, bool reverse)
        {
            var c = Chart(reverse); var s = new RhythmSession(c,42,1); if (previous) Hit(s,At(s,NoteKind.Tap));
            if (previous) Trigger(s,c,24);
            Hit(s,At(s,NoteKind.Tap,1)); Trigger(s,c,48);
            int before = s.Knives.Count;
            s.Step(T(c,49.2),new[] { Down(T(c,49.2)) });
            Assert.That(s.Knives.Count,Is.EqualTo(before + 1)); // Before the first automatic deadline.
            Assert.That(s.Knives.Last().Golden,Is.EqualTo(previous));
            Advance(s,T(c,57)-0.001);
            int score = s.Score, count = s.FinaleKnifeCount;
            Assert.That(s.FinaleReleased,Is.False);
            Advance(s,T(c,57)+0.001);
            int bonus = count * RhythmConfig.FinaleKnifeBonus * (previous ? 2 : 1);
            Assert.That(s.FinaleBonus,Is.EqualTo(bonus)); Assert.That(s.Score,Is.EqualTo(score + bonus));
            Assert.That(s.KnifeReleases.Count,Is.EqualTo(previous ? 2 : 1));
            var release = s.KnifeReleases.Last();
            Assert.That(release.Time,Is.EqualTo(T(c,57)).Within(1e-9));
            Assert.That(release.Count,Is.EqualTo(count)); Assert.That(release.Bonus,Is.EqualTo(bonus));
            Assert.That(release.IsFinale,Is.True);
            if (previous) { Assert.That(s.KnifeReleases[0].Bonus,Is.EqualTo(0)); Assert.That(s.KnifeReleases[0].IsFinale,Is.False); }
            Advance(s,T(c,58)); Assert.That(s.Score,Is.EqualTo(score + bonus));
        }
        [Test]
        public void Batched_and_incremental_inputs_match_all_knife_and_release_data_with_tempo_changes()
        {
            var c = Chart(true);
            c.tempos = new[] { new TempoPoint { beat = 0,bpm = 120 },new TempoPoint { beat = 26,bpm = 180 },new TempoPoint { beat = 51,bpm = 90 } };
            var batch = new RhythmSession(c,42,1); var live = new RhythmSession(c,42,1);
            var hits = batch.Notes.Where(n => n.CloseTime < T(c,60)).Select(n => Down(n.CloseTime,n.X,n.Y))
                .Concat(new[] { Down(T(c,24)), Down(T(c,48)), Down(T(c,25)), Down(T(c,26.5)), Down(T(c,28)), Down(T(c,32.99)), Down(T(c,49.4)), Down(T(c,50)), Down(T(c,56.99)) })
                .OrderBy(i => i.Time).ToArray();
            batch.Step(T(c,60),hits.Reverse().ToArray());
            foreach (var input in hits) live.Step(input.Time,new[] { input });
            Advance(live,T(c,60));
            Assert.That(batch.Knives,Is.EqualTo(live.Knives)); Assert.That(batch.KnifeReleases,Is.EqualTo(live.KnifeReleases));
            Assert.That(batch.Score,Is.EqualTo(live.Score)); Assert.That(batch.FinaleBonus,Is.EqualTo(live.FinaleBonus));
            Assert.That(batch.Mood,Is.EqualTo(live.Mood)); Assert.That(batch.ChargeStreak,Is.EqualTo(live.ChargeStreak));
        }
        [Test]
        public void Holding_song_time_during_pause_does_not_throw_or_release_again()
        {
            var c = Chart(); var s = Frozen(c);
            Advance(s,T(c,27.1));
            var knives = s.Knives.ToArray(); int score = s.Score;
            for (int i = 0; i < 10; i++) Advance(s,T(c,27.1));
            Assert.That(s.Knives,Is.EqualTo(knives)); Assert.That(s.Score,Is.EqualTo(score));
            Assert.That(s.KnifeReleases,Is.Empty);
            Advance(s,T(c,33.1));
            for (int i = 0; i < 10; i++) Advance(s,T(c,33.1));
            Assert.That(s.KnifeReleases.Count,Is.EqualTo(1));
        }
        [Test]
        public void Limit_and_automatic_position_sequence_reset_for_each_stop()
        {
            var c = Chart(); var s = Frozen(c);
            s.Step(T(c,32.9),Enumerable.Range(0,30).Select(i => Down(T(c,25.1+i*0.01))).ToArray());
            Hit(s,At(s,NoteKind.Tap,1)); Trigger(s,c,48);
            s.Step(T(c,56.9),Enumerable.Range(0,30).Select(i => Down(T(c,49.1+i*0.01))).ToArray());
            Assert.That(s.Knives.Count,Is.EqualTo(2 * RhythmConfig.MaxKnives));
            Assert.That(s.Knives[RhythmConfig.MaxKnives].PlateIndex,Is.EqualTo(s.Knives[0].PlateIndex));
            Assert.That(s.FinaleKnifeCount,Is.EqualTo(RhythmConfig.MaxKnives));
        }
        [Test]
        public void Only_immediately_previous_section_counts_for_double_bonus()
        {
            var c = Chart();
            c.fevers = new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 48 },new FeverSection { beat = 64 } };
            c.events[1].beat = 54;
            var s = Frozen(c); Hit(s,At(s,NoteKind.Tap,1));
            Trigger(s,c,64); Advance(s,T(c,73.1));
            Assert.That(s.FinaleDoubled,Is.False);
            Assert.That(s.Knives.Last().Golden,Is.False);
            Assert.That(s.FinaleBonus,Is.EqualTo(s.FinaleKnifeCount * RhythmConfig.FinaleKnifeBonus));
        }
        [Test]
        public void Single_section_is_finale_and_chart_without_sections_is_safe()
        {
            var c = Chart(); c.fevers = c.fevers.Take(1).ToArray();
            c.events = c.events.Where(e => e.kind != "bonus" || e.beat < 30).ToArray();
            var s = Frozen(c); Advance(s,T(c,33.1));
            Assert.That(s.FinaleDoubled,Is.False); Assert.That(s.FinaleReleased,Is.True);
            Assert.That(s.FinaleBonus,Is.EqualTo(s.FinaleKnifeCount * RhythmConfig.FinaleKnifeBonus));
            c.fevers = Array.Empty<FeverSection>(); c.events = new[] { Item(1) };
            s = new RhythmSession(c,42,1); Hit(s,At(s,NoteKind.Tap)); Advance(s,T(c,80));
            Assert.That(s.Knives,Is.Empty); Assert.That(s.FinaleReleased,Is.False);
        }
        [TestCase(100,100)] [TestCase(1800,900)] [TestCase(960,540)]
        public void Flight_stops_at_target_then_exits_outward_in_point_three_seconds(double x, double y)
        {
            var k = FinaleKnife.At(x,y,1,0,10,false,false);
            Assert.That(k.Position(1).x,Is.EqualTo(k.OriginX));
            Assert.That(k.Position(1).y,Is.EqualTo(k.OriginY));
            Assert.That(k.Position(1.05).x,Is.EqualTo((x + k.OriginX)/2).Within(1e-6));
            Assert.That(k.Position(1.101).x,Is.EqualTo(x).Within(1e-6));
            Assert.That(k.Position(9).y,Is.EqualTo(y).Within(1e-6));
            Assert.That(k.DirectionX * (x - k.OriginX) + k.DirectionY * (y - k.OriginY),Is.GreaterThanOrEqualTo(0));
            Assert.That(k.DirectionX*k.DirectionX+k.DirectionY*k.DirectionY,Is.EqualTo(1).Within(1e-9));
            var end = k.Position(10.301);
            Assert.That(end.x < 0 || end.x > RhythmConfig.ScreenWidth || end.y < 0 || end.y > RhythmConfig.ScreenHeight,Is.True);
        }
        [Test]
        public void Late_throw_has_no_jump_on_release()
        {
            var k = FinaleKnife.At(100,100,9.99,0,10,false,false);
            var before = k.Position(10-0.000001); var after = k.Position(10+0.000001);
            Assert.That(after.x,Is.EqualTo(before.x).Within(0.1)); Assert.That(after.y,Is.EqualTo(before.y).Within(0.1));
        }
    }
}
