#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public class TidyTests
    {
        private static ChartData Chart() => new ChartData { lengthBeats = 100,
            tempos = new[] { new TempoPoint { beat = 0,bpm = 120 } },
            events = new[] { new ChartEvent { beat = 2,kind = "dish",x = 500,y = 400 },
                new ChartEvent { beat = 90,kind = "dish",x = 1400,y = 400 } } };
        private static double T(ChartData c,double b) => BeatMath.BeatToSeconds(c,b);
        private static void Go(RhythmSession s,double t) => s.Step(t,Array.Empty<PointerEvent>());
        private static void Tap(RhythmSession s,double t,double x = 0,double y = 0) =>
            s.Step(t,new[] { new PointerEvent(9,PointerPhase.Down,x,y,t) });
        private static RhythmSession Charged(ChartData c)
        { var s = new RhythmSession(c,42,1); Tap(s,T(c,2),500,400); return s; }
        [TestCase(-0.24)] [TestCase(0)] [TestCase(0.8)] [TestCase(1)]
        public void Every_start_resumes_at_target_plus_four_and_scores_six_hundred(double delay)
        {
            var c = Chart(); var s = Charged(c); var pending = s.PendingTimeStop!;
            var before = pending.Tidy!.Position(0,T(c,3));
            Tap(s,T(c,4)+delay);
            var stop = s.TimeStops.Single();
            Assert.That(stop.Tidy!.CollectedCount,Is.Zero);
            Assert.That(s.IsCutIn(stop.StartTime),Is.False);
            Assert.That(stop.EndTime,Is.EqualTo(T(c,8)));
            Assert.That(stop.RemovalEndTime,Is.EqualTo(T(c,14)));
            var frozen = stop.Tidy.AirPosition(0,stop.StartTime);
            Assert.That(stop.Tidy.AirPosition(0,stop.StartTime+0.1),Is.EqualTo(frozen));
            Go(s,T(c,8));
            Assert.That(stop.Tidy.CollectedCount,Is.EqualTo(4)); Assert.That(s.Score,Is.EqualTo(900));
            Assert.That(s.Knives,Is.Empty); Assert.That(s.KnifeReleases,Is.Empty);
        }
        [Test]
        public void Closest_plate_multi_touch_extra_taps_and_partial_automatic_targets()
        {
            var c = Chart(); var s = Charged(c); Tap(s,T(c,4)); var tidy = s.TimeStops[0].Tidy!;
            var p = tidy.AirPosition(2,T(c,4.1)); Tap(s,T(c,4.1),p.x,p.y);
            Assert.That(tidy.Plates[2].Order,Is.Zero);
            Go(s,T(c,7)); Assert.That(tidy.CollectedCount,Is.EqualTo(1));
            Go(s,T(c,7.25)); Assert.That(tidy.Plates[0].CollectedTime,Is.EqualTo(T(c,7.25)));
            Go(s,T(c,7.5)); Assert.That(tidy.Plates[1].CollectedTime,Is.EqualTo(T(c,7.5)));
            Go(s,T(c,7.75)); Assert.That(tidy.Plates[3].CollectedTime,Is.EqualTo(T(c,7.75)));
            int score = s.Score; Tap(s,T(c,7.8)); Assert.That(s.Score,Is.EqualTo(score)); Assert.That(s.MissCount,Is.Zero);
            var other = Charged(c); Tap(other,T(c,4));
            other.Step(T(c,4.2),Enumerable.Range(0,8).Select(i => new PointerEvent(i,PointerPhase.Down,0,0,T(c,4.2))).ToArray());
            Assert.That(other.TimeStops[0].Tidy!.CollectedCount,Is.EqualTo(4)); Assert.That(other.Score,Is.EqualTo(900));
            Assert.That(other.TimeStops[0].Tidy!.Plates.Select(a => a.Order).OrderBy(a => a),Is.EqualTo(new[] {0,1,2,3}));
        }
        [Test]
        public void Batch_and_live_include_identical_tidy_history()
        {
            var c = Chart(); var a = Charged(c); var b = Charged(c);
            var inputs = new[] { new PointerEvent(1,PointerPhase.Down,0,0,T(c,4)),
                new PointerEvent(2,PointerPhase.Down,1500,470,T(c,5)), new PointerEvent(3,PointerPhase.Down,700,300,T(c,7.3)) };
            a.Step(T(c,8),inputs); foreach (var e in inputs) b.Step(e.Time,new[] { e }); Go(b,T(c,8));
            Assert.That(a.Score,Is.EqualTo(b.Score));
            for (int i = 0; i < 4; i++)
            {
                var x = a.TimeStops[0].Tidy!.Plates[i]; var y = b.TimeStops[0].Tidy!.Plates[i];
                Assert.That((x.CollectedTime,x.Order,x.Automatic,x.CatchPosition),Is.EqualTo((y.CollectedTime,y.Order,y.Automatic,y.CatchPosition)));
                Assert.That(a.TimeStops[0].Tidy!.Position(i,T(c,8)),Is.EqualTo(RhythmConfig.TidyTablePlaces[i]));
            }
        }
        [TestCase(22,false)] [TestCase(21,true)]
        public void Showcase_gap_uses_fixed_resume_and_six_beats(double showcase,bool reserved)
        {
            var c = Chart(); c.fevers = new[] { new FeverSection { beat = showcase } };
            var s = Charged(c);
            Assert.That(s.PendingTimeStop == null,Is.EqualTo(reserved));
            Assert.That(s.HasTimeStopRight,Is.True);
        }
        [Test]
        public void Failure_freezes_tidy_timeline_and_retry_has_no_old_plates()
        {
            var c = Chart();
            c.events = Enumerable.Range(0,7).Select(i => new ChartEvent { beat = 3.4,kind = "cirno" })
                .Concat(c.events).ToArray();
            var s = Charged(c); // Earn from the dish; hold notes are not judged by this pointer.
            var holds = s.Notes.Where(n => n.Kind == NoteKind.Hold).ToArray();
            foreach (var n in holds)
                s.Step(T(c,3.4),new[] { new PointerEvent(n.Id,PointerPhase.Down,n.X,n.Y,T(c,3.4)) });
            // Start a small stop after beginning the holds, then release them early.
            Tap(s,T(c,4));
            s.Step(T(c,4.1),holds.Select(n => new PointerEvent(n.Id,PointerPhase.Up,n.X,n.Y,T(c,4.1))).ToArray());
            Assert.That(s.Failed,Is.True);
            int score = s.Score; Go(s,T(c,9)); Assert.That(s.Score,Is.EqualTo(score));
            var retry = new RhythmSession(c,42,1);
            Assert.That(retry.TimeStops,Is.Empty); Assert.That(retry.PendingTimeStop,Is.Null);
            Assert.That(retry.Knives,Is.Empty); Assert.That(retry.Score,Is.Zero);
        }
        [Test]
        public void Removed_visible_dish_has_a_frozen_origin_and_arrives_at_nearest_table_place()
        {
            var c = Chart(); c.events = c.events.Concat(new[] { new ChartEvent { beat = 6,kind = "dish",x = 1500,y = 400 } }).ToArray();
            var s = Charged(c); Tap(s,T(c,4));
            var t = s.Troubles.Single(x => x.CloseTime == T(c,6));
            Assert.That(t.SmallRemoval,Is.SameAs(s.TimeStops[0]));
            Assert.That(t.RemovedPlateAt(T(c,7)),Is.EqualTo(t.PlateAt(T(c,4))));
            var origin = t.PlateAt(T(c,4));
            var target = RhythmConfig.TidyTablePlaces.OrderBy(x => (x.x-origin.x)*(x.x-origin.x)+(x.y-origin.y)*(x.y-origin.y)).First();
            var end = t.RemovedPlateAt(T(c,8)+RhythmConfig.RemovedPlateTravelSeconds);
            Assert.That(end.x,Is.EqualTo(target.x).Within(1e-7)); Assert.That(end.y,Is.EqualTo(target.y).Within(1e-7));
        }
        [Test]
        public void Preparation_launches_and_fairy_overlap_are_deterministic()
        {
            var c = Chart(); var s = Charged(c); var tidy = s.PendingTimeStop!.Tidy!;
            Assert.That(tidy.ShowLeftFairy,Is.False); Assert.That(tidy.ShowRightFairy,Is.True);
            Assert.That(tidy.LaunchTime(3),Is.EqualTo(T(c,3.5)));
            Assert.That(tidy.AirPosition(1,T(c,3)),Is.EqualTo(RhythmConfig.TidyAirPlaces[1]));
            Assert.That(tidy.Position(0,T(c,2)).y,Is.GreaterThan(700));
        }
    }
}
