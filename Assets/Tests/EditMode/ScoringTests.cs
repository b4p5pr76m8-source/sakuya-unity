#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;
namespace Sakuya.Tests
{
    public sealed class ScoringTests
    {
        private static GameState Playing(uint seed = 42) => GameState.CreateState(seed, Screen.Play);
        private static readonly GestureFrame Idle = new GestureFrame();
        private static readonly GestureFrame TapClock = new GestureFrame { Taps = new[] { new Point(Layout.Clock.X, Layout.Clock.Y) } };
        private static GameState Update(GameState s, GestureFrame f, double dt) => WebUpdateHarness.Update(s, f, dt);
        private static GameState ActiveSun() => Sun.UpdateSuns(Sun.SpawnSun(Playing()), 1);
        private static GameState ResolveAll(GameState state)
        {
            var after = state.Clone(); foreach (var t in after.Troubles) t.Status = TroubleStatus.Resolved;
            return Scoring.ScoreResolved(state, after);
        }
        private static GameState StoppedSuns(int count)
        {
            var template = ActiveSun().Troubles[0]; var s = Playing();
            for (int i = 0; i < count; i++) { var t = template.Clone(); t.Id = $"sun-{i}"; s.Troubles.Add(t); }
            return Update(s, TapClock, 0);
        }
        // 元テスト: %s秒を%sと判定する
        [TestCase(0d, Judge.Perfect), TestCase(0.349999, Judge.Perfect), TestCase(0.35, Judge.Shosha)]
        [TestCase(0.899999, Judge.Shosha), TestCase(0.9, Judge.Normal), TestCase(double.PositiveInfinity, Judge.Normal)]
        public void JudgeThreshold(double time, Judge judge) => Equal(Scoring.JudgeImpact(time), judge);
        // 元テスト: activeだけを停止開始時に記録し、直した瞬間の残り時間で判定しない
        [Test]
        public void SnapshotImpacts()
        {
            var state = ActiveSun(); var sun = (SunTrouble)state.Troubles[0]; sun.Progress = 0.9; state = Dish.SpawnDish(state, 2); var original = state;
            state = Update(state, TapClock, 0); Equal(state.StopSession!.TimeToImpacts.Keys.ToArray(), new[] { sun.Id }); Equal(original.StopSession, null);
            state = state.Clone(); ((SunTrouble)state.Troubles[0]).Progress = 0;
            var after = state.Clone(); after.Troubles[0].Status = TroubleStatus.Resolved; state = Scoring.ScoreResolved(state, after);
            Equal(state.Score, 0d); Equal(state.StopSession!.Points, 360d); Equal(state.Log.Judges[Judge.Perfect], 1);
            state.StopElapsed = CutinTime; Equal(Update(state, TapClock, 0).Score, 360d);
        }
        // 元テスト: n=%sの倍率は%s、再精算しない
        [TestCase(1, 1d), TestCase(2, 1.5), TestCase(3, 2d)]
        public void Combo(int n, double multiplier)
        {
            var state = ResolveAll(StoppedSuns(n)); Equal(state.Score, 0d); Equal(state.Log.Judges[Judge.Normal], n);
            var next = Scoring.SettleStop(state); Equal(next.Score, 120 * n * multiplier); Equal(next.Log.ComboCount, n >= 2 ? 1 : 0);
            Equal(next.ScoreMessage, n >= 2 ? "まとめて片付け ×" + multiplier.ToString(System.Globalization.CultureInfo.InvariantCulture) : "まあまあ");
            Assert.That(Scoring.SettleStop(next), Is.SameAs(next)); DeepEqual(Scoring.ScoreResolved(state, state), state);
        }
        // 元テスト: 時間が動いている間に最後の皿が割れてresolvedになるとまあまあの100点
        [Test]
        public void NormalResolve()
        {
            var state = Dish.UpdateDishes(Dish.SpawnDish(Playing(), 2), DishWarning); var dish = (DishTrouble)state.Troubles[0];
            dish.Plates[0].Status = PlateStatus.Saved; dish.Plates[1].Y = 499; dish.Plates[1].Vy = 100;
            state = Update(state, Idle, 0.1); Equal(state.Troubles[0].Status, TroubleStatus.Resolved); Equal(state.Score, 100d);
            Equal(state.Log.Judges[Judge.Normal], 1); Equal(state.Log.ComboCount, 0); Equal(Update(state, Idle, 0.1).Score, 100d);
        }
        // 元テスト: 制限時間の自動復帰でも精算する
        [Test]
        public void AutoSettle()
        {
            var state = ResolveAll(StoppedSuns(2)); state.Gauge = 0.1; var next = Update(state, Idle, CutinTime + StopPlanTime);
            Match(next, new { Mode = TimeMode.Normal, StopSession = (object?)null, Score = 360d, WorldTime = 0d }); Equal(next.Log.ComboCount, 1);
        }
        // 元テスト: 制限時間をupdateTimeだけで更新しても精算する
        [Test]
        public void TimeOnlySettle()
        {
            var state = ResolveAll(StoppedSuns(1)); state.Gauge = 0.1;
            Equal(TimeControl.UpdateTime(state, new ClockInput(0), CutinTime + StopPlanTime).Score, 120d);
        }
        // 元テスト: 夜明けは90秒で、それまではプレイが続き、到達後は時刻も更新も止まる
        [Test]
        public void Dawn()
        {
            Equal(NightDuration, 90d); var initial = Playing(); initial.WorldTime = NightDuration - FixedStep * 2;
            var before = Update(initial, Idle, FixedStep / NormalScale); Equal(before.Screen, Screen.Play);
            var dawn = Update(before, Idle, FixedStep * 2 / NormalScale);
            Match(dawn, new { WorldTime = NightDuration, Screen = Screen.Result, Result = GameResult.Success }); Assert.That(Update(dawn, Idle, 1), Is.SameAs(dawn));
        }
        // 元テスト: mood 0で即失敗し、その後の更新を止める
        [Test]
        public void ZeroMood()
        {
            var initial = Playing(); initial.Mood = 0; var state = Update(initial, Idle, 1);
            Match(state, new { Screen = Screen.Result, Result = GameResult.Failure, WorldTime = 0d }); Assert.That(Update(state, TapClock, 100), Is.SameAs(state));
        }
        // 元テスト: 皿と日光でmoodが0になったら失敗する
        [Test]
        public void TroubleFailure()
        {
            foreach (var initial in new[] { ActiveSun(), Dish.UpdateDishes(Dish.SpawnDish(Playing(), 2), DishWarning) })
            {
                initial.Mood = 1; Match(Update(initial, Idle, (SunOpenTime + FixedStep) / NormalScale), new { Screen = Screen.Result, Result = GameResult.Failure, Mood = 0d });
            }
        }
        // 元テスト: 夜明けにごきげん%sが減点されず成功する
        [TestCase(1d), TestCase(30d), TestCase(79d), TestCase(100d)]
        public void DawnMood(double mood)
        {
            var state = Playing(); state.WorldTime = NightDuration - FixedStep; state.Mood = mood; var next = Update(state, Idle, 1);
            Match(next, new { WorldTime = NightDuration, Mood = mood, Screen = Screen.Result, Result = GameResult.Success }); Assert.That(Update(next, Idle, 1), Is.SameAs(next));
        }
        // 元テスト: ごきげん0なら失敗、1なら成功。夜明けのactiveは無罰で捨てる
        [Test]
        public void DawnDiscardsActive()
        {
            foreach (int mood in new[] { 0, 1 })
            {
                var state = ActiveSun(); state.WorldTime = NightDuration; state.Mood = mood; var next = Update(state, Idle, FixedStep / NormalScale);
                Equal(next.Result, mood == 0 ? GameResult.Failure : GameResult.Success); Equal(next.Mood, (double)mood); if (mood > 0) Assert.That(next.Troubles, Is.Empty);
            }
        }
        private static readonly double FirstDishTime = TroubleSchedule.First(e => e.Kind == "dish").Time;
        private static readonly TroubleScheduleEntry OverlapSun = TroubleSchedule.First(e => e.Kind == "sun" && TroubleSchedule.Any(d => d.Kind == "dish" && d.Time == e.Time + 2));
        private static readonly TroubleScheduleEntry OverlapDish = TroubleSchedule.First(e => e.Kind == "dish" && e.Time == OverlapSun.Time + 2);
        private static readonly double OverlapStart = OverlapSun.Time - 1;
        private static readonly double OverlapElapsed = OverlapDish.Time - OverlapStart + DishWarning + FixedStep * 3;
        private static GameState ClockOnly(GameState state, double dt) { var s = state.Clone(); s.WorldTime += dt; return s; }
        // 元テスト: 同じシードなら出現位置・皿の初速を含め同じ夜、別シードなら位置が変わる
        [Test]
        public void SeededNight()
        {
            GameState Run(uint seed) => Schedule.AdvanceSchedule(Playing(seed), NightDuration, ClockOnly);
            DeepEqual(Run(42), Run(42));
            DeepNotEqual(Run(42).Troubles, Run(43).Troubles);
            foreach (var t in Run(42).Troubles.OfType<DishTrouble>()) Assert.That(t.OriginX, Is.InRange(MaidRoute.MinVisibleX, MaidRoute.MaxVisibleX));
        }
        // 元テスト: 最初の出現前は新規なし、更新で境界を越えても出現は各1回
        [Test]
        public void AllScheduledEvents()
        {
            double beforeFirst = TroubleSchedule[0].Time - FixedStep; var state = Update(Playing(), Idle, beforeFirst / NormalScale); Assert.That(state.Troubles, Is.Empty);
            double beforeDawn = NightDuration - FixedStep;
            while (state.WorldTime < beforeDawn)
            { state = state.Clone(); state.Mood = MoodStart; state = Update(state, Idle, Math.Min(1, (beforeDawn - state.WorldTime) / NormalScale)); }
            var expected = TroubleSchedule.Where(e => e.Kind != "reimu").Select(e => {
                string kind = e.Kind; int? count = e.Count;
                if (kind == "visitor")
                {
                    var v = state.VisitorOrder[e.VisitorIndex!.Value]; kind = v == Visitor.Meiling ? "dish" : v == Visitor.Marisa ? "marisa" : "chandelier";
                    count = v == Visitor.Meiling ? 8 : (int?)null;
                }
                return (e.Time, kind, count);
            }).ToArray();
            var actual = state.Troubles.Select(t => (t.SpawnedAt, t.Kind.ToString().ToLowerInvariant(), t is DishTrouble d ? (int?)d.Plates.Count : null)).ToArray();
            Equal(actual, expected); Equal(state.Troubles.Select(t => t.Id).Distinct().Count(), TroubleSchedule.Count - 2); Equal(Update(state, Idle, 1).WorldTime, NightDuration);
        }
        // 元テスト: 大きい更新と細かい更新で出現位置・初速が同じ、出現後だけ前兆が進む
        [Test]
        public void SplitSchedule()
        {
            var initial = Playing(); foreach (var m in initial.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 100; }
            initial.WorldTime = OverlapStart; var jump = Update(initial, Idle, OverlapElapsed / NormalScale); var small = initial.Clone();
            for (int i = 0; i < 77; i++) small = Update(small, Idle, OverlapElapsed / NormalScale / 77);
            var dish = jump.Troubles.OfType<DishTrouble>().First(); var smallDish = small.Troubles.OfType<DishTrouble>().First();
            Near(dish.OriginX, smallDish.OriginX); Equal(dish.Plates[0].Vx, smallDish.Plates[0].Vx); Near(dish.Plates[0].Y, smallDish.Plates[0].Y);
            Equal(jump.Troubles.Select(t => t.Status).ToArray(), new[] { TroubleStatus.Active, TroubleStatus.Active });
        }
        // 元テスト: 日光の2秒後に出る皿と日光が同時にactiveになり、同じ停止に記録される
        [Test]
        public void OverlapStop()
        {
            var initial = Playing(); initial.WorldTime = OverlapStart; var state = Update(initial, Idle, OverlapElapsed / NormalScale);
            Equal(state.Troubles.Select(t => (t.SpawnedAt, t.Status)).ToArray(), new[] { (OverlapSun.Time, TroubleStatus.Active), (OverlapDish.Time, TroubleStatus.Active) });
            Equal(Update(state, TapClock, 0).StopSession!.TimeToImpacts.Count, 2);
        }
        // 元テスト: ヒントは最初の5秒だけ、最初の皿出現から初停止またはその皿の終了まで
        [Test]
        public void Hints()
        {
            Equal(Scoring.GetHint(Playing()), "時計をくるくる回してゼンマイを巻こう"); var atHint = Playing(); atHint.WorldTime = WindHintDuration; Equal(Scoring.GetHint(atHint), null);
            var before = Update(Playing(), Idle, (FirstDishTime - FixedStep) / NormalScale); Equal(Scoring.GetHint(before), null);
            var state = Update(before, Idle, FixedStep / NormalScale); Equal(state.WorldTime, FirstDishTime);
            Match(state.Troubles[0], new { Kind = TroubleKind.Dish, SpawnedAt = FirstDishTime, Status = TroubleStatus.Warning });
            Equal(Scoring.GetHint(state), "時計をタップで時間を止める"); Equal(Scoring.GetHint(Update(state, Idle, 3 / NormalScale)), null);
            var stopped = Update(state, TapClock, 0); Equal(Scoring.GetHint(stopped), "指でなぞって、一筆で片付けよう");
            var ready = stopped.Clone(); ready.StopElapsed = CutinTime; Equal(Scoring.GetHint(Update(ready, TapClock, 0)), null);
            var early = Scoring.BeginStop(Playing()); early.Mode = TimeMode.Normal; early.WorldTime = FirstDishTime - FixedStep;
            Equal(Scoring.GetHint(Update(early, Idle, FixedStep / NormalScale)), null);
        }
    }
}
