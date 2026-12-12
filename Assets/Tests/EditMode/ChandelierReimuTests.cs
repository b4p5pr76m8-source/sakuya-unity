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
    // chandelierReimu.test.ts: Effectsを直接検証する2件はタスク7に残す。
    public sealed class ChandelierReimuTests
    {
        private static Barrier[] Candidates => Config.BarrierCandidates.Select(b => new Barrier(b.A, b.B)).ToArray();
        private static GameState Play(uint seed = 42) => GameState.CreateState(seed, Screen.Play);
        private static ChandelierTrouble C(GameState s) => s.Troubles.OfType<ChandelierTrouble>().First();
        private static GameState Active() => Chandelier.UpdateChandelier(Chandelier.SpawnChandelier(Play()), Config.FlanWarning + 0.2);
        private static List<Point> Circle(GameState s, double degrees = 360) => Enumerable.Range(0, 25).Select(i =>
            new Point(C(s).X + 45 * Math.Cos(degrees * Math.PI / 180 * i / 24), C(s).Y + 45 * Math.Sin(degrees * Math.PI / 180 * i / 24))).ToList();
        private static GameState Dash(GameState s, List<Point>? points = null)
        {
            points = points ?? Circle(s); s = s.Clone(); s.Mode = TimeMode.Stopped; s = Scoring.BeginStop(s); s.Stroke = points;
            return Stroke.AdvanceStroke(Stroke.BeginDash(s), 2);
        }
        private static Drag Drag(DragPhase phase, double x, double y = 200) => new Drag
            { Phase = phase, PressId = 1, Start = new Point(100, y), Position = new Point(x, y) };
        private static GameState Drawing(bool warning = false)
        {
            var s = Reimu.SpawnReimu(Play()); s.Mode = TimeMode.Stopped; s.StopElapsed = Config.CutinTime;
            s.ReimuRemaining = warning ? Config.ReimuTime + 0.5 : Config.ReimuTime;
            s.Barriers = new List<Barrier> { Candidates[0] }; return s;
        }
        [Test] public void FallFailsOnceAndRehangsAfterEightSeconds()
        {
            var s = Chandelier.SpawnChandelier(Play());
            Equal(C(Chandelier.UpdateChandelier(s, Config.FlanWarning - 0.01)).Status, TroubleStatus.Warning);
            var start = Chandelier.UpdateChandelier(s, Config.FlanWarning);
            Match(C(start), new { Status = TroubleStatus.Active, Y = 108d, Vy = 0d });
            double impact = Chandelier.TimeToImpact(C(start));
            Near(impact, Math.Sqrt(2 * (250 - 108) / Config.ChandelierGravity));
            var fall = Chandelier.UpdateChandelier(start, 0.5);
            Near(C(fall).Y, 128); Near(Chandelier.TimeToImpact(C(fall)), impact - 0.5);
            Equal(C(Chandelier.UpdateChandelier(start, impact - 0.001)).Status, TroubleStatus.Active);
            var failed = Chandelier.UpdateChandelier(start, impact);
            Match(C(failed), new { Status = TroubleStatus.Failed, Y = 250d, RehangRemaining = 8d });
            Equal(failed.Mood, start.Mood - 20); Equal(Chandelier.TimeToImpact(C(failed)), double.PositiveInfinity);
            Assert.That(C(Chandelier.UpdateChandelier(failed, 7.99)).RehangRemaining, Is.GreaterThan(0));
            Equal(C(Chandelier.UpdateChandelier(failed, 8)).RehangRemaining, 0d);
            Equal(Chandelier.UpdateChandelier(failed, 10).Mood, failed.Mood);
            Equal(C(Chandelier.UpdateChandelier(s, Config.FlanWarning + impact + 8)).RehangRemaining, 0d);
            var stopped = fall.Clone(); stopped.Mode = TimeMode.Stopped;
            DeepEqual(Chandelier.UpdateChandelier(stopped, 10).Troubles, fall.Troubles);
        }
        [Test] public void EitherFullCircleResolvesButHalfCircleAndWarningDoNot()
        {
            var s = Active();
            foreach (double degrees in new[] { 360d, -360d })
            { var done = Dash(s, Circle(s, degrees)); Equal(C(done).Status, TroubleStatus.Resolved); Equal(done.Score, 150d); Equal(done.Log.Judges[Judge.Normal], 1); }
            Equal(C(Dash(s, Circle(s, 180))).Status, TroubleStatus.Active);
            Equal(C(Dash(Chandelier.SpawnChandelier(Play()))).Status, TroubleStatus.Warning);
            var stopped = s.Clone(); stopped.Mode = TimeMode.Stopped; stopped = Scoring.BeginStop(stopped);
            Near(stopped.StopSession!.TimeToImpacts[C(s).Id], Chandelier.TimeToImpact(C(s)));
        }
        [Test] public void DeadRadiusPointsAreSkippedAndReverseAnglesCancel()
        {
            var s = Active(); var center = new Point(C(s).X, C(s).Y); var points = Circle(s);
            Near(Chandelier.LoopDegrees(points.SelectMany(p => new[] { p, new Point(center.X + Config.Chandelier.DeadRadius, center.Y) }).ToList(), center), 360);
            Equal(Chandelier.LoopDegrees(new[] { center, center }, center), 0d);
            Near(Chandelier.LoopDegrees(points.Concat(points.AsEnumerable().Reverse()).ToList(), center), 0);
        }
        [Test] public void StopImpactDeterminesJudgeAndCombinesWithDish()
        {
            var start = Chandelier.UpdateChandelier(Chandelier.SpawnChandelier(Play()), Config.FlanWarning);
            var near = Chandelier.UpdateChandelier(start, Chandelier.TimeToImpact(C(start)) - 0.2);
            string id = C(near).Id; var s = Dish.SpawnDish(near, 1); var points = Circle(s);
            foreach (var d in s.Troubles.OfType<DishTrouble>()) { d.Status = TroubleStatus.Active; foreach (var p in d.Plates) { p.X = points[0].X; p.Y = points[0].Y; p.Vy = 0; } }
            s.Mode = TimeMode.Stopped; var stopped = Scoring.BeginStop(s);
            Near(stopped.StopSession!.TimeToImpacts[id], 0.2); stopped.Stroke = points;
            var done = Stroke.AdvanceStroke(Stroke.BeginDash(stopped), 2);
            Equal(done.Log.Judges[Judge.Perfect], 1); Equal(done.Log.ComboCount, 1); Equal(done.Log.Judges[Judge.Shosha], 1);
            Equal(done.Score, (150 * 3 + 100 * 2) * 1.5);
        }
        [Test] public void ActiveBarrierStopsFourPixelsBeforeHitAndOnlyUsesActualInk()
        {
            var initial = Drawing(); var drags = new[] { Drag(DragPhase.Start, 100), Drag(DragPhase.Move, 200), Drag(DragPhase.Move, 300) };
            var stopped = Stroke.DrawStrokeInput(initial, drags);
            Equal(stopped.Stroke.Last(), new Point(136, 200)); Near(stopped.Gauge, initial.Gauge - 36 * Config.StrokeInkPerPx);
            Equal(stopped.StrokeBlocked, true); Equal(stopped.BarrierHit, new Point(140, 200));
            DeepEqual(Stroke.DrawStrokeInput(stopped, new[] { Drag(DragPhase.Move, 90) }).Stroke, stopped.Stroke);
            Assert.That(Stroke.DrawStrokeInput(stopped, new[] { Drag(DragPhase.End, 300) }).Dash, Is.Not.Null);
            Equal(Stroke.DrawStrokeInput(Drawing(true), drags).Stroke.Last(), new Point(300, 200));
            var low = initial.Clone(); low.Gauge = 2; var shortStroke = Stroke.DrawStrokeInput(low, drags);
            Equal(shortStroke.Stroke.Last(), new Point(120, 200)); Equal(shortStroke.BarrierHit, null);
            Equal(Reimu.BarrierIntersection(new Point(140, 200), new Point(200, 200), initial.Barriers), null);
        }
        [Test] public void BarrierEndpointsDiagonalsAndNearestIntersection()
        {
            Equal(Reimu.BarrierIntersection(new Point(100, 90), new Point(200, 90), new[] { Candidates[0] }), new Point(140, 90));
            Equal(Reimu.BarrierIntersection(new Point(100, 100), new Point(300, 400), Candidates.Reverse().ToList()), new Point(140, 160));
        }
        [Test] public void SeedSelectsTwoDistinctBarriersWhichExpireOnlyInWorldTime()
        {
            foreach (uint seed in new uint[] { 1, 42, 123 })
            {
                var s = Reimu.SpawnReimu(Play(seed)); DeepEqual(s, Reimu.SpawnReimu(Play(seed)));
                Equal(s.Barriers.Count, 2); Equal(s.Barriers.Distinct().Count(), 2);
                foreach (var wall in s.Barriers) Assert.That(Candidates, Does.Contain(wall));
                var active = Reimu.UpdateReimu(s, Config.ReimuWarning); Near(active.ReimuRemaining, Config.ReimuTime);
                var stopped = active.Clone(); stopped.Mode = TimeMode.Stopped; DeepEqual(Reimu.UpdateReimu(stopped, 10), stopped);
                Equal(Reimu.UpdateReimu(active, Config.ReimuTime - 0.001).Barriers.Count, 2);
                Equal(Reimu.UpdateReimu(active, Config.ReimuTime).Barriers.Count, 0); Equal(s.Troubles.Count, 0);
            }
            Assert.That(Enumerable.Range(0, 10).Select(seed => BarrierKey(Reimu.SpawnReimu(Play((uint)seed)))).Distinct().Count(), Is.GreaterThan(1));
        }
        private static string BarrierKey(GameState s) => string.Join(";", s.Barriers.Select(b => $"{b.A.X},{b.A.Y}:{b.B.X},{b.B.Y}"));
        [Test] public void VisitorsAreScheduledAndSimulationAdvancesThem()
        {
            var initial = Play(); initial.VisitorOrder = new List<Visitor> { Visitor.Flandre, Visitor.Marisa, Visitor.Meiling, Visitor.Flandre };
            var at23 = Schedule.AdvanceSchedule(initial, 23, (s, dt) => { var n = s.Clone(); n.WorldTime += dt; return n; });
            Equal(at23.Barriers.Count, 0); Equal(C(at23).SpawnedAt, 23d);
            var state = Reimu.SpawnReimu(Active()); var next = Simulation.Step(state, new GestureFrame(), 0.1);
            Assert.That(next.ReimuRemaining, Is.LessThan(state.ReimuRemaining)); Assert.That(C(next).Y, Is.GreaterThan(C(state).Y));
        }
        [Test] public void ReimuVisitsAt33And64AndDrawsNewBarriers()
        {
            var selections = new HashSet<string>();
            GameState Advance(GameState s, double dt) { var n = Reimu.UpdateReimu(s, dt); n.WorldTime = s.WorldTime + dt; return n; }
            for (uint seed = 0; seed < 30; seed++)
            {
                var before = Schedule.AdvanceSchedule(Play(seed), 33 - 0.01, Advance); Equal(before.ReimuRemaining, 0d);
                var first = Schedule.AdvanceSchedule(before, 33, Advance);
                Equal(first.ReimuRemaining, Config.ReimuWarning + Config.ReimuTime); Equal(first.Barriers.Count, 2); Assert.That(first.Barriers[0], Is.Not.EqualTo(first.Barriers[1]));
                Assert.That(first.Barriers.All(b => Candidates.Contains(b)), Is.True);
                var expired = Schedule.AdvanceSchedule(first, 64 - 0.01, Advance); Equal(expired.Barriers.Count, 0);
                var second = Schedule.AdvanceSchedule(expired, 64, Advance);
                Equal(second.ReimuRemaining, Config.ReimuWarning + Config.ReimuTime); Equal(second.Barriers.Count, 2); Assert.That(second.Barriers[0], Is.Not.EqualTo(second.Barriers[1]));
                Assert.That(second.Barriers.All(b => Candidates.Contains(b)), Is.True); Assert.That(second.RngSeed, Is.Not.EqualTo(first.RngSeed));
                DeepEqual(Schedule.AdvanceSchedule(second, 64, Advance), second); selections.Add(BarrierKey(first) + "/" + BarrierKey(second));
            }
            Assert.That(selections.Count, Is.GreaterThan(1));
        }
        [Test] public void FlandreVisitIsSkippedUntilChandelierRehangs()
        {
            var failed = Chandelier.UpdateChandelier(Chandelier.SpawnChandelier(Play()), Config.FlanWarning + 2);
            Equal(C(failed).Status, TroubleStatus.Failed); Assert.That(C(failed).RehangRemaining, Is.GreaterThan(0));
            var pending = failed.Clone(); pending.WorldTime = 70 - 0.1; pending.VisitorOrder = new List<Visitor> { Visitor.Meiling, Visitor.Marisa, Visitor.Flandre, Visitor.Flandre };
            var skipped = Schedule.AdvanceSchedule(pending, 70, (s, dt) => { var n = Chandelier.UpdateChandelier(s, dt); n.WorldTime = s.WorldTime + dt; return n; });
            Equal(skipped.Troubles.OfType<ChandelierTrouble>().Count(), 1); Equal(skipped.NextTroubleId, failed.NextTroubleId);
            var restored = Chandelier.UpdateChandelier(skipped, C(skipped).RehangRemaining); Equal(C(restored).RehangRemaining, 0d);
            Equal(Chandelier.SpawnChandelier(restored).Troubles.OfType<ChandelierTrouble>().Count(), 2);
        }
    }
}
