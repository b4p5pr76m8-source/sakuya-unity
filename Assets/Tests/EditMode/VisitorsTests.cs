#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;

namespace Sakuya.Tests
{
    // visitors.test.ts: 最後のEffects専用1件とperfectTimingの描画側のassertだけ残す。
    public sealed class VisitorsTests
    {
        private static GameState Play(uint seed = 42) => GameState.CreateState(seed, Screen.Play);
        private static DishTrouble D(GameState s) => (DishTrouble)s.Troubles[0];
        private static MarisaTrouble M(GameState s) => (MarisaTrouble)s.Troubles[0];
        private static GameState ClockOnly(GameState s, double dt)
        { var n = s.Clone(); n.WorldTime += dt; foreach (var t in n.Troubles.OfType<SunTrouble>()) t.Status = TroubleStatus.Resolved; return n; }
        private static GameState DashAt(GameState s, double offset = 0)
        {
            var t = M(s); var n = s.Clone(); n.Mode = TimeMode.Stopped; n.StopElapsed = Config.CutinTime; n = Scoring.BeginStop(n);
            n.Stroke = new List<Point> { new Point(t.X - 30, t.Y + offset), new Point(t.X + 30, t.Y + offset) };
            return Stroke.AdvanceStroke(Stroke.BeginDash(n), 2);
        }
        [Test] public void FairyDishesFollowScheduleAndSelectedMaids()
        {
            var s = Schedule.AdvanceSchedule(Play(), Config.NightDuration, ClockOnly);
            var dishes = s.Troubles.OfType<DishTrouble>().Where(t => t.Source == DishSource.Fairy).ToList();
            Equal(dishes.Select(t => new[] { t.SpawnedAt, (double)t.Plates.Count }).ToArray(), Config.TroubleSchedule.Where(e => e.Kind == "dish").Select(e => new[] { e.Time, (double)e.Count!.Value }).ToArray());
            foreach (double time in new[] { 36d, 52d, 66d, 79d }) Equal(dishes.Where(t => t.SpawnedAt == time).Select(t => t.MaidIndex).Distinct().Count(), 2);
            var at36 = Schedule.AdvanceSchedule(Play(), 36, ClockOnly);
            foreach (var t in at36.Troubles.OfType<DishTrouble>().Where(t => t.SpawnedAt == 36)) Equal(t.OriginX, at36.Maids[t.MaidIndex!.Value].X);
            Equal(s.Troubles.OfType<SunTrouble>().Select(t => t.SpawnedAt).ToArray(), new[] { 18d, 28d, 44d, 60d, 74d });
            DeepEqual(Schedule.AdvanceSchedule(s, Config.NightDuration, ClockOnly), s);
        }
        [Test] public void VisitorOrderShufflesThreeThenAvoidsImmediateRepeat()
        {
            DeepEqual(Play(), Play());
            Assert.That(Enumerable.Range(0, 10).Select(seed => string.Join(",", Play((uint)seed).VisitorOrder)).Distinct().Count(), Is.GreaterThan(1));
            var title = GameState.CreateState(42); Equal(title.RngSeed, 42u); Assert.That(Play().RngSeed, Is.Not.EqualTo(title.RngSeed));
            for (uint seed = 0; seed < 100; seed++)
            {
                var initial = Play(seed); Equal(initial.VisitorOrder.Count, 4);
                Assert.That(initial.VisitorOrder.Take(3), Is.EquivalentTo(new[] { Visitor.Flandre, Visitor.Marisa, Visitor.Meiling }));
                Assert.That(initial.VisitorOrder[3], Is.Not.EqualTo(initial.VisitorOrder[2]));
                var s = Schedule.AdvanceSchedule(initial, Config.NightDuration, (state, dt) =>
                { var n = ClockOnly(state, dt); foreach (var t in n.Troubles) t.Status = TroubleStatus.Resolved; return n; });
                var times = new[] { 23d, 39d, 55d, 70d };
                for (int i = 0; i < times.Length; i++)
                {
                    var spawned = s.Troubles.Where(t => t.SpawnedAt == times[i]).ToList();
                    switch (initial.VisitorOrder[i])
                    {
                        case Visitor.Meiling: Match(spawned[0], new { Kind = TroubleKind.Dish, Source = DishSource.Meiling, MaidIndex = (int?)null }); break;
                        case Visitor.Marisa: Equal(spawned[0].Kind, TroubleKind.Marisa); break;
                        case Visitor.Flandre: Equal(spawned[0].Kind, TroubleKind.Chandelier); break;
                        default: Equal(spawned.Count, 0); break;
                    }
                }
                Equal(s.Troubles.OfType<MarisaTrouble>().Count(), initial.VisitorOrder.Count(v => v == Visitor.Marisa));
                Equal(s.Troubles.OfType<DishTrouble>().Count(t => t.Source == DishSource.Meiling), initial.VisitorOrder.Count(v => v == Visitor.Meiling));
            }
            Equal(Config.TroubleSchedule.Where(e => e.Kind == "visitor").Select(e => e.Time).ToArray(), new[] { 23d, 39d, 55d, 70d });
        }
        [Test] public void MeilingWalksTwoWorldSecondsAndDropsEightPlates()
        {
            var initial = Dish.SpawnMeiling(Play()); var t = D(initial);
            Match(t, new { Source = DishSource.Meiling, MaidIndex = (int?)null, WarningRemaining = 2d });
            Equal(t.Plates.Count, 8); Equal(Dish.MeilingX(t), 400d); Assert.That(t.OriginX, Is.InRange(120d, 240d));
            for (int i = 0; i < t.Plates.Count; i++)
            {
                var p = t.Plates[i]; Equal(p.X, t.OriginX); Equal(p.Y, 440d); Assert.That(-p.Vy, Is.InRange(360d, 540d));
                Assert.That(Math.Abs(p.Vx - (-300 + 600 * (i + 0.5) / 8)), Is.LessThanOrEqualTo(50));
            }
            var half = Dish.UpdateDishes(initial, Config.MeilingWalkTime / 2); Equal(D(half).Status, TroubleStatus.Warning);
            Near(Dish.MeilingX(D(half)), (Config.Meiling.StartX + t.OriginX) / 2);
            var active = Dish.UpdateDishes(half, Config.MeilingWalkTime / 2); Equal(D(active).Status, TroubleStatus.Active); DeepEqual(D(active).Plates, t.Plates); Equal(D(active).SinceTrip, 0d);
            var later = Dish.UpdateDishes(active, 0.2); Near(D(later).SinceTrip, 0.2);
            var stopped = later.Clone(); stopped.Mode = TimeMode.Stopped; DeepEqual(Dish.UpdateDishes(stopped, 1).Troubles, later.Troubles);
            DeepEqual(initial, Dish.SpawnMeiling(Play()));
        }
        [Test] public void MeilingScoresTwoHundredOnce()
        {
            var before = Dish.UpdateDishes(Dish.SpawnMeiling(Play()), Config.MeilingWalkTime);
            var resolved = before.Clone(); D(resolved).Status = TroubleStatus.Resolved;
            var after = Scoring.ScoreResolved(before, resolved);
            Equal(after.Score, 200d); Equal(after.Log.Judges[Judge.Normal], 1); Equal(Scoring.ScoreResolved(after, after).Score, 200d);
        }
        [Test] public void MarisaWarnsThenFliesAlongWavingLine()
        {
            var s = Marisa.SpawnMarisa(Play()); Equal(Marisa.TimeToImpact(M(s)), double.PositiveInfinity);
            Equal(M(Marisa.UpdateMarisa(s, 0.5)).Status, TroubleStatus.Warning);
            var active = Marisa.UpdateMarisa(s, Config.MarisaWarning); Match(M(active), new { Status = TroubleStatus.Active, X = 70d, Y = 200d });
            var next = Marisa.UpdateMarisa(active, 0.2); Near(M(next).X, 98);
            Near(M(next).Y, 200 - 50d * 28 / 330 + 18 * JsMath.Sin(Config.FullCircle * 0.2 / 0.8)); Near(Marisa.TimeToImpact(M(next)), (380d - 98) / 140);
            var stopped = next.Clone(); stopped.Mode = TimeMode.Stopped; DeepEqual(Marisa.UpdateMarisa(stopped, 1).Troubles, next.Troubles);
            var crossed = M(Marisa.UpdateMarisa(s, Config.MarisaWarning + 0.2)); Near(crossed.X, M(next).X); Near(crossed.Y, M(next).Y); Near(crossed.FlightElapsed, M(next).FlightElapsed);
            Near(M(Simulation.Step(active, new GestureFrame(), 0.2 / Config.NormalScale)).X, 98);
        }
        [Test] public void MarisaEscapeFailsAndReducesMoodOnce()
        {
            var active = Marisa.UpdateMarisa(Marisa.SpawnMarisa(Play()), Config.MarisaWarning);
            double impact = Marisa.TimeToImpact(M(active)); var before = Marisa.UpdateMarisa(active, impact - 0.01); Equal(M(before).Status, TroubleStatus.Active);
            var failed = Marisa.UpdateMarisa(before, 0.02); Match(M(failed), new { Status = TroubleStatus.Failed, X = 380d }); Equal(failed.Mood, active.Mood - 12);
            Equal(Marisa.UpdateMarisa(failed, 10).Mood, failed.Mood); Equal(Marisa.TimeToImpact(M(failed)), double.PositiveInfinity);
        }
        [Test] public void MarisaResolvesWithinReachOnlyAfterDash()
        {
            var active = Marisa.UpdateMarisa(Marisa.SpawnMarisa(Play()), Config.MarisaWarning + 0.5);
            var resolved = DashAt(active, Config.MarisaReach); Equal(M(resolved).Status, TroubleStatus.Resolved); Equal(resolved.Score, 150d); Equal(resolved.Log.Judges[Judge.Normal], 1); Equal(resolved.Mode, TimeMode.Normal);
            var missed = DashAt(active, Config.MarisaReach + 0.01); DeepEqual(M(missed), M(active)); Equal(missed.Score, 0d);
            Equal(M(DashAt(Marisa.SpawnMarisa(Play()))).Status, TroubleStatus.Warning); Equal(M(active).Status, TroubleStatus.Active);
        }
        [Test] public void MarisaStopImpactScoresPerfectAndCombinesWithOtherTroubles()
        {
            var active = Marisa.UpdateMarisa(Marisa.SpawnMarisa(Play()), Config.MarisaWarning + (Config.Marisa.EscapeX - Config.Marisa.StartX) / Config.MarisaSpeed - 0.2);
            var t = M(active); active = Dish.SpawnDish(active, 1);
            foreach (var d in active.Troubles.OfType<DishTrouble>()) { d.Status = TroubleStatus.Active; foreach (var p in d.Plates) { p.X = t.X; p.Y = t.Y; } }
            active.Mode = TimeMode.Stopped; var stopped = Scoring.BeginStop(active); Near(stopped.StopSession!.TimeToImpacts[t.Id], 0.2);
            stopped.Stroke = new List<Point> { new Point(t.X, t.Y) }; var done = Stroke.AdvanceStroke(Stroke.BeginDash(stopped), 2);
            Equal(M(done).Status, TroubleStatus.Resolved); Equal(done.Log.Judges[Judge.Perfect], 1); Equal(done.Log.Judges[Judge.Normal], 1); Equal(done.Log.ComboCount, 1); Equal(done.Score, (150 * 3 + 100) * 1.5);
        }
    }
}
