#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public class FeastTests
    {
        private static ChartData Chart(double chargeBeat = 14) => new ChartData
        {
            lengthBeats = 80, offsetSeconds = 0.403,
            tempos = new[] { new TempoPoint { beat = 0,bpm = 120 } },
            fevers = new[] { new FeverSection { beat = 24 } },
            events = new[] { new ChartEvent { beat = chargeBeat,kind = "dish",x = 700,y = 420 },
                new ChartEvent { beat = 70,kind = "dish",x = 1400,y = 420 } }
        };
        private static double T(ChartData c,double beat) => BeatMath.BeatToSeconds(c,beat);
        private static PointerEvent Down(double time,double x = 0,double y = 0,int id = 1) =>
            new PointerEvent(id,PointerPhase.Down,x,y,time);
        private static void Go(RhythmSession s,double time) => s.Step(time,Array.Empty<PointerEvent>());
        private static RhythmSession Charged(ChartData c)
        {
            var s = new RhythmSession(c,42,1); var n = s.Notes[0];
            s.Step(n.CloseTime,new[] { Down(n.CloseTime,n.X,n.Y) }); return s;
        }
        private static RhythmSession Frozen(ChartData c,double delta = 0)
        { var s = Charged(c); double start = T(c,24)+delta; s.Step(start,new[] { Down(start) }); return s; }

        [TestCase(14)] [TestCase(18)] [TestCase(22)]
        public void Both_scheduling_paths_create_plates_while_pending(double chargeBeat)
        {
            var c = Chart(chargeBeat); var s = Charged(c); Go(s,T(c,22));
            var stop = s.PendingTimeStop!;
            Assert.That(stop.Kind,Is.EqualTo(TimeStopKind.Large));
            Assert.That(stop.TargetBeat,Is.EqualTo(24)); Assert.That(stop.Feast,Is.Not.Null);
            var f = stop.Feast!;
            Assert.That(f.Plates.Count,Is.EqualTo(12));
            Assert.That(f.PreparationTime,Is.EqualTo(T(c,22)));
            Assert.That(f.LaunchTime(11),Is.EqualTo(T(c,23.375)));
            var hand = f.Position(0,f.LaunchTime(0));
            Assert.That(hand.x,Is.EqualTo(RhythmConfig.FeastLeftFairyX+RhythmConfig.FairyHandForward));
            for (int i = 0; i < 12; i++)
            {
                var p = f.AirPosition(i,T(c,24));
                Assert.That(p.x,Is.EqualTo(RhythmConfig.FeastAirPlaces[i].x));
                Assert.That(p.y,Is.EqualTo(RhythmConfig.FeastAirPlaces[i].y).Within(RhythmConfig.TidyDriftPixels));
                Assert.That(f.Plates[i].Food,Is.EqualTo((FoodKind)(i%4)));
            }
        }
        [TestCase(-0.24)] [TestCase(0)] [TestCase(0.4)] [TestCase(1)]
        public void All_plates_finish_preparing_by_S_and_arrive_point_three_seconds_after_resume(double delay)
        {
            var c = Chart(); c.fevers = new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 60 } };
            var s = Frozen(c,delay); var stop = s.TimeStops.Single(); var f = stop.Feast!;
            for (int i = 0; i < 12; i++)
            {
                Assert.That(f.AirPosition(i,T(c,24)).x,Is.EqualTo(RhythmConfig.FeastAirPlaces[i].x));
                var frozen = f.AirPosition(i,stop.CutInEndTime);
                Assert.That(f.AirPosition(i,stop.EndTime),Is.EqualTo(frozen));
                Assert.That(f.Position(i,stop.EndTime),Is.EqualTo(frozen));
                var end = f.Position(i,stop.EndTime+0.3);
                Assert.That(end.x,Is.EqualTo(RhythmConfig.FeastTablePlaces[i].x).Within(1e-8));
                Assert.That(end.y,Is.EqualTo(RhythmConfig.FeastTablePlaces[i].y).Within(1e-8));
                var mid = f.ArcPosition(i,0.5);
                Assert.That(mid.y,Is.LessThan((frozen.y+end.y)/2));
            }
            Assert.That(f.DeliveryProgress(stop.EndTime+0.3),Is.EqualTo(1).Within(1e-8));
            Assert.That(f.ServeEndTime,Is.EqualTo(T(c,BeatMath.SecondsToBeat(c,stop.EndTime)+2)));
            Assert.That(f.FairyEndTime,Is.EqualTo(T(c,BeatMath.SecondsToBeat(c,stop.EndTime)+1)));
            Assert.That(f.Alpha(f.FadeTime),Is.EqualTo(1));
            Assert.That(f.Alpha(f.FadeTime+0.1),Is.EqualTo(0.5).Within(1e-8));
            Assert.That(f.Alpha(f.FadeTime+0.201),Is.Zero);
        }
        [Test]
        public void Multiple_fingers_reserve_distinct_plates_at_throw_time_and_cap_at_sixteen()
        {
            var c = Chart(); var s = Frozen(c); var f = s.TimeStops[0].Feast!;
            double time = T(c,25.1); var p = f.AirPosition(9,time);
            s.Step(time,Enumerable.Range(0,12).Select(i => Down(time,p.x,p.y,i)).ToArray());
            Assert.That(s.Knives[0].PlateIndex,Is.EqualTo(9));
            Assert.That(s.Knives.Select(k => k.PlateIndex).Distinct().Count(),Is.EqualTo(12));
            Assert.That(f.HitCount,Is.EqualTo(12));
            Assert.That(f.Plates.All(x => x.HitTime == time && x.ImpactTime == time+0.1 && !x.Automatic),Is.True);
            Assert.That(f.Plates.Select(x => x.Order).OrderBy(x => x),Is.EqualTo(Enumerable.Range(0,12)));
            s.Step(time+0.01,Enumerable.Range(0,4).Select(i => Down(time+0.01,15+i,30,i)).ToArray());
            Assert.That(s.Knives.Count,Is.EqualTo(16));
            Assert.That(s.Knives.Skip(12).All(k => k.PlateIndex == -1),Is.True);
            Assert.That(s.Knives.Skip(12).Select(k => k.X),Is.EqualTo(new[] {15.0,16,17,18}));
            int score = s.Score;
            s.Step(time+0.02,new[] { Down(time+0.02) });
            Assert.That(s.Knives.Count,Is.EqualTo(16)); Assert.That(s.Score,Is.EqualTo(score));
            Go(s,T(c,32.9)); Assert.That(s.Score,Is.EqualTo(score));
        }
        [Test]
        public void Activation_press_and_every_cutin_press_are_consumed()
        {
            var c = Chart(); var s = Charged(c); double start = T(c,24);
            s.Step(start,new[] { Down(start),Down(start,id: 2) });
            s.Step(start+0.2,new[] { Down(start+0.2) }); Assert.That(s.Knives,Is.Empty);
            s.Step(T(c,25),new[] { Down(T(c,25)) }); Assert.That(s.Knives.Count,Is.EqualTo(1));
            Assert.That(s.Knives[0].Automatic,Is.False);
        }
        [TestCase(250,400,true)] [TestCase(1670,400,false)] [TestCase(960,540,false)]
        public void Knife_leaves_the_correct_mirrored_hand_and_stops_sixty_two_pixels_short(double x,double y,bool left)
        {
            var k = FinaleKnife.At(x,y,1,0,10,false,false,0);
            double handX = left ? 1024-900 : 900;
            Assert.That(k.FacesLeft,Is.EqualTo(left));
            Assert.That(k.OriginX,Is.EqualTo(960+(handX-512)*470/1024));
            Assert.That(k.OriginY,Is.EqualTo(520+(530.0-512)*470/1024));
            Assert.That(k.Position(1),Is.EqualTo((k.OriginX,k.OriginY)));
            Assert.That(k.Position(1.1).x,Is.EqualTo(k.X).Within(1e-8));
            double dx = x-k.X,dy = y-k.Y;
            Assert.That(Math.Sqrt(dx*dx+dy*dy),Is.EqualTo(62).Within(1e-8));
            Assert.That(dx*k.DirectionY-dy*k.DirectionX,Is.EqualTo(0).Within(1e-8));
        }
        [TestCase(false)] [TestCase(true)]
        public void Automatic_deadline_ties_and_tempo_changes_are_identical_in_batches(bool manualAtDeadline)
        {
            var c = Chart(); c.tempos = new[] { new TempoPoint { beat = 0,bpm = 120 },new TempoPoint { beat = 27,bpm = 180 } };
            var a = Frozen(c); var b = Frozen(c);
            double time = T(c,manualAtDeadline ? 26 : 25.2);
            var inputs = new[] { Down(time,430,270),Down(time,430,270,2),Down(T(c,31.25),1500,500) };
            a.Step(T(c,34),inputs); foreach (var input in inputs) b.Step(input.Time,new[] { input }); Go(b,T(c,34));
            Assert.That(a.Knives,Is.EqualTo(b.Knives)); Assert.That(a.Score,Is.EqualTo(b.Score));
            Assert.That(a.KnifeReleases,Is.EqualTo(b.KnifeReleases));
            var af = a.TimeStops[0].Feast!; var bf = b.TimeStops[0].Feast!;
            Assert.That(af.HitCount,Is.EqualTo(12));
            for (int i = 0; i < 12; i++)
            {
                var x = af.Plates[i]; var y = bf.Plates[i];
                Assert.That((x.HitTime,x.Order,x.Automatic),Is.EqualTo((y.HitTime,y.Order,y.Automatic)));
            }
        }
        [Test]
        public void Visible_removed_dish_uses_the_small_stop_cleanup_path_and_large_smile_lasts_two_beats()
        {
            var c = Chart(); c.events = c.events.Concat(new[] { new ChartEvent { beat = 26,kind = "dish",x = 1500,y = 400 } }).ToArray();
            var s = Frozen(c); var stop = s.TimeStops.Single(); var t = s.Troubles.Single(x => x.CloseTime == T(c,26));
            Assert.That(t.SmallRemoval,Is.SameAs(stop));
            Assert.That(t.RemovedPlateAt(stop.EndTime),Is.EqualTo(t.PlateAt(stop.StartTime)));
            var origin = t.PlateAt(stop.StartTime);
            var target = RhythmConfig.TidyTablePlaces.OrderBy(p => (p.x-origin.x)*(p.x-origin.x)+(p.y-origin.y)*(p.y-origin.y)).First();
            var end = t.RemovedPlateAt(stop.EndTime+0.3);
            Assert.That(end.x,Is.EqualTo(target.x).Within(1e-8)); Assert.That(end.y,Is.EqualTo(target.y).Within(1e-8));
            Go(s,stop.EndTime);
            Assert.That(s.IsRecoverySmile(stop.EndTime+0.99),Is.True);
            Assert.That(s.IsRecoverySmile(stop.EndTime+1),Is.False);
            Assert.That(s.LastRecoveryAmount,Is.EqualTo(30));
        }
        [TestCase(300,false,true)] [TestCase(1600,true,false)]
        public void Decorative_fairies_reserve_both_figures_on_the_trouble_side(double x,bool left,bool right)
        {
            var c = Chart(); c.events = c.events.Concat(new[] { new ChartEvent { beat = 25,kind = "dish",x = x,y = 400 } }).ToArray();
            var s = Charged(c); Go(s,T(c,22)); var f = s.PendingTimeStop!.Feast!;
            Assert.That(f.ShowLeftFairy,Is.EqualTo(left)); Assert.That(f.ShowRightFairy,Is.EqualTo(right));
        }
    }
}
