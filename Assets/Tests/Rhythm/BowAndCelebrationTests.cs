#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public class BowAndCelebrationTests
    {
        private static ChartEvent Dish(double beat) => new ChartEvent { beat = beat,kind = "dish",x = 700,y = 400 };
        private static ChartData Chart() => new ChartData
        {
            tempos = new[] { new TempoPoint { bpm = 120 } }, lengthBeats = 80,
            fevers = new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 48 } },
            events = new[] { Dish(14),Dish(40),Dish(70) }
        };
        private static double T(ChartData c,double beat) => BeatMath.BeatToSeconds(c,beat);
        private static void Go(RhythmSession s,double t) => s.Step(t,Array.Empty<PointerEvent>());
        private static void Down(RhythmSession s,double t,double x = 0,double y = 0) =>
            s.Step(t,new[] { new PointerEvent(1,PointerPhase.Down,x,y,t) });
        private static void Hit(RhythmSession s,int i) => Down(s,s.Notes[i].CloseTime,s.Notes[i].X,s.Notes[i].Y);
        [Test]
        public void Pending_identity_and_finale_plate_lifetime_do_not_depend_on_previous_success()
        {
            var c = Chart(); var s = new RhythmSession(c,42,1);
            Hit(s,0); Go(s,T(c,22)); Assert.That(s.PendingTimeStop!.IsFinale,Is.False);
            Down(s,T(c,24)); Go(s,T(c,38));
            Assert.That(s.TimeStops[0].Feast!.Alpha(T(c,38)),Is.Zero);
            Assert.That(s.Knives.All(k => !k.Golden),Is.True);
            Hit(s,1); Go(s,T(c,46)); Assert.That(s.PendingTimeStop!.IsFinale,Is.True);
            var f = s.PendingTimeStop.Feast!;
            Down(s,T(c,48)); Go(s,T(c,58));
            Assert.That(f.CelebrationFairyTime,Is.EqualTo(T(c,57)+0.4));
            Assert.That(f.MessageEndTime,Is.EqualTo(f.ArrivalTime+T(c,4)).Within(1e-9));
            Assert.That(f.Alpha(T(c,79.999)),Is.EqualTo(1)); Assert.That(f.Alpha(T(c,80)),Is.Zero);
            for (int i = 0; i < 12; i++)
                Assert.That(f.Position(i,T(c,79)),Is.EqualTo(RhythmConfig.FeastTablePlaces[i]));
        }
        [Test]
        public void Clear_without_any_showcase_bows_six_beats_before_unchanged_finish()
        {
            var c = Chart(); var s = new RhythmSession(c,42);
            Go(s,T(c,74)); Assert.That(s.TimeStopCount,Is.Zero);
            Assert.That(s.BowStartTime,Is.EqualTo(T(c,74))); Assert.That(s.IsBowing(T(c,74)),Is.True);
            Go(s,T(c,80)-0.001); Assert.That(s.Finished,Is.False);
            Go(s,T(c,80)); Assert.That(s.Finished,Is.True); Assert.That(s.IsBowing(T(c,80)),Is.False);
        }
        [Test]
        public void Failure_never_bows()
        {
            var c = Chart(); c.events = Enumerable.Range(0,20).Select(i => Dish(i+1)).ToArray();
            var s = new RhythmSession(c,42); Go(s,T(c,74));
            Assert.That(s.Failed,Is.True); Assert.That(s.BowStartTime,Is.EqualTo(double.PositiveInfinity));
            Assert.That(s.IsBowing(T(c,79)),Is.False);
        }
        [TestCase(false)] [TestCase(true)]
        public void Last_note_window_and_full_hold_delay_the_bow(bool hold)
        {
            var c = Chart(); c.fevers = Array.Empty<FeverSection>();
            c.events = new[] { new ChartEvent { beat = 77,kind = hold ? "cirno" : "dish",x = 700,y = 400 } };
            var s = new RhythmSession(c,42);
            Hit(s,0);
            double expected = hold ? T(c,79) : T(c,77)+RhythmConfig.MissWindow;
            Assert.That(s.BowStartTime,Is.EqualTo(expected));
            Go(s,expected-0.001); Assert.That(s.IsBowing(expected-0.001),Is.False);
            Go(s,expected); Assert.That(s.IsBowing(expected),Is.True);
        }
        [Test]
        public void Pending_and_active_stops_block_bow_then_latest_resume_plus_two_beats_wins()
        {
            var c = Chart(); c.lengthBeats = 59; c.events = new[] { Dish(40),Dish(50) };
            var s = new RhythmSession(c,42,1); Hit(s,0);
            Assert.That(s.PendingTimeStop!.IsFinale,Is.True);
            Assert.That(s.BowStartTime,Is.EqualTo(double.PositiveInfinity));
            Down(s,T(c,48)); Assert.That(s.BowStartTime,Is.EqualTo(double.PositiveInfinity));
            Go(s,T(c,57));
            // Resume + two beats reaches the song end, leaving no time to bow.
            Assert.That(s.BowStartTime,Is.EqualTo(double.PositiveInfinity));
        }
        [Test]
        public void Latest_resume_can_delay_bow_without_changing_finish_time()
        {
            var c = Chart(); c.lengthBeats = 60;
            c.events = new[] { Dish(40),Dish(50) }; // last note removed by finale
            var s = new RhythmSession(c,42,1); Hit(s,0);
            Down(s,T(c,48)); Go(s,T(c,57));
            Assert.That(s.BowStartTime,Is.EqualTo(T(c,59)));
            Assert.That(s.IsBowing(T(c,58.999)),Is.False);
            Assert.That(s.IsBowing(T(c,59)),Is.True);
            Go(s,T(c,60)-0.001); Assert.That(s.Finished,Is.False);
            Go(s,T(c,60)); Assert.That(s.Finished,Is.True);
        }
        [Test]
        public void Final_inclusive_note_window_is_judged_before_bowing()
        {
            var c = Chart(); c.fevers = Array.Empty<FeverSection>(); c.events = new[] { Dish(77) };
            var s = new RhythmSession(c,42);
            double deadline = T(c,77)+RhythmConfig.MissWindow;
            Go(s,deadline); Assert.That(s.IsBowing(deadline),Is.False);
            Down(s,deadline,700,400);
            Assert.That(s.MissCount,Is.EqualTo(1)); Assert.That(s.TakeEvents().Count,Is.EqualTo(1));
            Assert.That(s.IsBowing(deadline),Is.True);
            int mood = s.Mood; Go(s,deadline+0.1); Assert.That(s.Mood,Is.EqualTo(mood));
        }
        [Test]
        public void Bow_inputs_change_no_score_judgement_charge_or_timeline_data()
        {
            var c = Chart(); var s = new RhythmSession(c,42); Go(s,T(c,74)); s.TakeEvents();
            var before = (s.Score,s.Mood,s.Combo,s.MaxCombo,s.Accuracy,s.ChargeStreak,s.HasTimeStopRight,
                s.TimeStopCount,s.FinaleBonus,s.MissCount,s.PerfectCount,s.GoodCount,s.ChargeEarnedCount);
            s.Step(T(c,78),new[] { new PointerEvent(1,PointerPhase.Down,700,400,T(c,74)),
                new PointerEvent(1,PointerPhase.Up,700,400,T(c,75)),new PointerEvent(2,PointerPhase.Down,960,480,T(c,77)) });
            Assert.That((s.Score,s.Mood,s.Combo,s.MaxCombo,s.Accuracy,s.ChargeStreak,s.HasTimeStopRight,
                s.TimeStopCount,s.FinaleBonus,s.MissCount,s.PerfectCount,s.GoodCount,s.ChargeEarnedCount),Is.EqualTo(before));
            Assert.That(s.TakeEvents(),Is.Empty); Assert.That(s.Knives,Is.Empty); Assert.That(s.KnifeReleases,Is.Empty);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(42)] [TestCase(43)] [TestCase(123)]
        public void Confetti_keeps_upper_columns_and_then_all_twelve_cells_filled(int seed)
        {
            Assert.That(RhythmConfig.ConfettiBurstCount,Is.EqualTo(80));
            Assert.That(RhythmConfig.ConfettiContinuousCount,Is.EqualTo(100));
            Assert.That(RhythmConfig.ConfettiCount,Is.EqualTo(180));
            foreach (double time in new[] { 1,1.5,2,2.5,3,4,5,6 })
            {
                var particles = Enumerable.Range(0,RhythmConfig.ConfettiCount)
                    .Select(i => FinaleConfetti.At(i,seed,time,0,0,1920,1080)).ToArray();
                for (int i = 0; i < particles.Length; i++)
                {
                    FinaleConfetti.At(i,seed,time+20,0,0,1920,1080);
                    Assert.That(FinaleConfetti.At(i,seed,time,0,0,1920,1080),Is.EqualTo(particles[i]));
                }
                for (int row = 0; row < (time >= 2.5 ? 3 : 1); row++)
                for (int column = 0; column < 4; column++)
                    Assert.That(particles.Count(p => p.Visible && p.X >= column*480 && p.X < (column+1)*480
                        && p.Y >= row*360 && p.Y < (row+1)*360),Is.GreaterThanOrEqualTo(time >= 2.5 ? 3 : 2),
                        $"Seed {seed}, time {time}, cell {column},{row}");
            }
        }
        [TestCase(0)] [TestCase(1)] [TestCase(42)] [TestCase(43)] [TestCase(123)]
        public void Confetti_horizontal_position_is_not_correlated_with_delay_or_speed(int seed)
        {
            var x = new double[RhythmConfig.ConfettiCount];
            var delay = new double[x.Length]; var speed = new double[x.Length];
            for (int i = 0; i < x.Length; i++)
            {
                // Measure the first emission and velocity through the public sampler.
                double t = 0;
                while (!FinaleConfetti.At(i,seed,t,0,0,1920,1080).Visible && t < 5) t += 0.001;
                Assert.That(t,Is.LessThan(5));
                var first = FinaleConfetti.At(i,seed,t,0,0,1920,1080);
                var next = FinaleConfetti.At(i,seed,t+0.001,0,0,1920,1080);
                x[i] = first.X; delay[i] = t; speed[i] = (next.Y-first.Y)/0.001;
                Assert.That(speed[i],Is.InRange(260-1e-6,460+1e-6));
                if (i < RhythmConfig.ConfettiBurstCount) Assert.That(t,Is.LessThanOrEqualTo(1.201));
                else Assert.That(t,Is.LessThanOrEqualTo(1120/speed[i]+0.001));
            }
            Assert.That(Math.Abs(Correlation(x,delay)),Is.LessThan(0.25));
            Assert.That(Math.Abs(Correlation(x,speed)),Is.LessThan(0.25));
        }
        private static double Correlation(double[] a,double[] b)
        {
            double meanA = a.Average(), meanB = b.Average(), covariance = 0, varianceA = 0, varianceB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                double da = a[i]-meanA, db = b[i]-meanB;
                covariance += da*db; varianceA += da*da; varianceB += db*db;
            }
            return covariance/Math.Sqrt(varianceA*varianceB);
        }
        [Test]
        public void Confetti_is_repeatable_seeded_continuous_and_starts_above_the_viewport()
        {
            for (int i = 0; i < RhythmConfig.ConfettiCount; i++)
            {
                var first = FinaleConfetti.At(i,42,0,-210,0,2340,1080);
                Assert.That(first.Visible,Is.False); Assert.That(first.Y,Is.LessThan(0));
                var sample = FinaleConfetti.At(i,42,15,-210,0,2340,1080);
                FinaleConfetti.At(i,42,99,-210,0,2340,1080);
                Assert.That(FinaleConfetti.At(i,42,15,-210,0,2340,1080),Is.EqualTo(sample));
                Assert.That(sample.ColorIndex,Is.InRange(0,4));
                var next = FinaleConfetti.At(i,42,15.001,-210,0,2340,1080);
                if (sample.Visible && next.Visible && next.Y >= sample.Y) Assert.That(next.Y-sample.Y,Is.InRange(0.26,0.46));
            }
            var a = Enumerable.Range(0,RhythmConfig.ConfettiCount).Select(i => FinaleConfetti.At(i,42,20,-210,0,2340,1080)).ToArray();
            Assert.That(a.Min(p => p.X),Is.LessThan(0)); Assert.That(a.Max(p => p.X),Is.GreaterThan(1920));
            Assert.That(a.Select(p => p.ColorIndex).Distinct().Count(),Is.EqualTo(5));
            Assert.That(FinaleConfetti.At(0,43,20,0,0,1920,1080),Is.Not.EqualTo(FinaleConfetti.At(0,42,20,0,0,1920,1080)));
            for (double time = 1; time < 45; time += 0.25)
                Assert.That(Enumerable.Range(0,RhythmConfig.ConfettiCount).Any(i => { var p = FinaleConfetti.At(i,42,time,0,0,1920,1080); return p.Visible && p.Y >= 0 && p.Y < 1080; }),Is.True);
        }
    }
}
