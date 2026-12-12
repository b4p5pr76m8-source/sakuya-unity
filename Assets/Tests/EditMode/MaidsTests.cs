#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;
namespace Sakuya.Tests
{
    public sealed class MaidsTests
    {
        private static GameState Play() => GameState.CreateState(42, Screen.Play);
        private static DishTrouble LastDish(GameState s) => (DishTrouble)s.Troubles.Last();
        private static GameState Resting() { var s = Play(); foreach (var m in s.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 100; } return s; }
        private static GameState Serving(int count = 1)
        {
            var s = Resting(); foreach (var m in s.Maids.Take(count)) { var p = Maids.MaidServePoint(); m.X = p.X; m.Y = p.Y; m.Phase = MaidPhase.Serve; m.Remaining = MaidServeTime; } return s;
        }
        private static void Starts(GameState s)
        {
            Equal(s.Maids.Count, MaidStarts.Count);
            for (int i = 0; i < s.Maids.Count; i++) { var m = MaidStarts[i]; Match(s.Maids[i], new { m.X, m.Y, m.Direction, m.Phase, m.Remaining, m.EntrySide }); }
        }
        // 元テスト: 夜の開始状態は指定どおりで、carryは配膳点へ70px/秒で直進する
        [Test]
        public void StartAndFlight()
        {
            var state = Play(); Starts(state); Equal(state.TableDish, null); var maid = state.Maids[0]; var next = Dish.UpdateDishes(state, 0.1); var target = Maids.MaidServePoint();
            double distance = JsMath.Hypot(target.X - maid.X, target.Y - maid.Y);
            Near(next.Maids[0].X, maid.X + (target.X - maid.X) / distance * MaidFlySpeed * 0.1);
            Near(next.Maids[0].Y, maid.Y + (target.Y - maid.Y) / distance * MaidFlySpeed * 0.1); Equal(next.Maids[0].Direction, 1d); Starts(state);
        }
        // 元テスト: rest→carry→serve→leave→rest と進み、反対側へ帰る
        [Test]
        public void Cycle()
        {
            var state = Resting(); state.Maids[0].Remaining = 0.1; state = Dish.UpdateDishes(state, 0.1); var entering = state.Maids[0].Clone();
            Equal(entering.Phase, MaidPhase.Carry); Equal(entering.X, entering.EntrySide == EntrySide.Left ? MaidRoute.LeftX : MaidRoute.RightX);
            Assert.That(entering.Y, Is.InRange(MaidRoute.MinY, MaidRoute.MaxY)); var target = Maids.MaidServePoint();
            double duration = (JsMath.Hypot(entering.X - target.X, entering.Y - target.Y) - MaidTargetReach) / MaidFlySpeed;
            state = Dish.UpdateDishes(state, duration + 1e-9); Match(state.Maids[0], new { Phase = MaidPhase.Serve, target.X, target.Y, entering.Direction });
            state = Dish.UpdateDishes(state, state.Maids[0].Remaining); Equal(state.Maids[0].Phase, MaidPhase.Leave);
            Assert.That(state.TableDish!.Food, Is.EqualTo(FoodKind.Steak).Or.EqualTo(FoodKind.Cake).Or.EqualTo(FoodKind.Soup).Or.EqualTo(FoodKind.Salad));
            double exitX = entering.EntrySide == EntrySide.Left ? MaidRoute.RightX : MaidRoute.LeftX;
            state = Dish.UpdateDishes(state, Math.Abs(exitX - target.X) / MaidFlySpeed + 1e-9);
            Match(state.Maids[0], new { Phase = MaidPhase.Rest, X = exitX, target.Y }); Assert.That(state.Maids[0].Remaining, Is.InRange(MaidRestMin - 1e-9, MaidRestMax));
        }
        // 元テスト: 左右の入り口・高さ・休憩時間は同じシードで再現され、両側から入る
        [Test]
        public void SeededRoutes()
        {
            var sides = new HashSet<EntrySide>();
            for (uint seed = 0; seed < 20; seed++)
            {
                var initial = Resting(); initial.RngSeed = seed; initial.Maids[0].Remaining = 0.1; var a = Dish.UpdateDishes(initial, 0.1);
                DeepEqual(a, Dish.UpdateDishes(initial, 0.1)); sides.Add(a.Maids[0].EntrySide);
            }
            for (uint seed = 0; seed < 20; seed++)
            { var initial = Resting(); initial.RngSeed = GameState.CreateState(seed, Screen.Play).RngSeed; initial.Maids[0].Remaining = 0.1; sides.Add(Dish.UpdateDishes(initial, 0.1).Maids[0].EntrySide); }
            Equal(sides.Count, 2);
        }
        // 元テスト: すべてのcarryは、シード・配膳済みの皿によらずHEAD_SEATの上34pxへ向かう
        [Test]
        public void ServeTarget()
        {
            Equal(new Point(HeadSeat.X, HeadSeat.Y), new Point(180, 346)); Equal(MaidServeOffset, 34d);
            var target = new Point(HeadSeat.X, HeadSeat.Y - MaidServeOffset); Equal(Maids.MaidServePoint(), target);
            for (uint seed = 0; seed < 20; seed++)
            {
                var state = GameState.CreateState(seed, Screen.Play); state.TableDish = new TableDish { Food = seed % 2 != 0 ? FoodKind.Steak : (FoodKind?)null };
                foreach (var m in state.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 0.1; }
                var entering = Dish.UpdateDishes(state, 0.1);
                for (int index = 0; index < entering.Maids.Count; index++)
                {
                    var maid = entering.Maids[index]; var isolated = entering.Clone();
                    for (int i = 0; i < isolated.Maids.Count; i++) if (i != index) { isolated.Maids[i].Phase = MaidPhase.Rest; isolated.Maids[i].Remaining = 100; }
                    double duration = (JsMath.Hypot(target.X - maid.X, target.Y - maid.Y) - MaidTargetReach) / MaidFlySpeed;
                    Match(Dish.UpdateDishes(isolated, duration + 1e-9).Maids[index], new { Phase = MaidPhase.Serve, target.X, target.Y });
                }
            }
        }
        // 元テスト: serve完了で料理を置き、4world秒で空の皿になり残る
        [Test]
        public void ServeAndEat()
        {
            var state = Serving(); Equal(RemiliaEatTime, 4d); Equal(Dish.UpdateDishes(state, MaidServeTime - 0.1).TableDish, null);
            state = Dish.UpdateDishes(state, MaidServeTime); Assert.That(FoodKinds, Does.Contain(state.TableDish!.Food)); Equal(state.EatRemaining, RemiliaEatTime);
            foreach (var m in state.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 100; }
            state = Dish.UpdateDishes(state, RemiliaEatTime / 2); Assert.That(state.TableDish!.Food, Is.Not.Null);
            state = Dish.UpdateDishes(state, RemiliaEatTime / 2); DeepEqual(state.TableDish, new TableDish()); Equal(state.EatRemaining, 0d);
            DeepEqual(Dish.UpdateDishes(state, 10).TableDish, new TableDish());
        }
        // 元テスト: 前の皿（%s）を置き換え、食事を最初から。余り時間も数える
        [TestCase(FoodKind.Steak), TestCase(null)]
        public void ReplaceFood(FoodKind? food)
        {
            var state = Serving(); state.TableDish = new TableDish { Food = food }; state.EatRemaining = food == null ? 0 : 1; var snapshot = state.Clone();
            var next = Dish.UpdateDishes(state, MaidServeTime + 0.2); Assert.That(FoodKinds, Does.Contain(next.TableDish!.Food));
            Assert.That(next.TableDish, Is.Not.SameAs(state.TableDish)); Near(next.EatRemaining, RemiliaEatTime - 0.2); Equal(next.Score, state.Score); Equal(next.Mood, state.Mood); DeepEqual(state, snapshot);
        }
        // 元テスト: 同時に複数配膳しても最後の料理1枚だけが残る
        [Test]
        public void SimultaneousServing()
        {
            var next = Dish.UpdateDishes(Serving(3), MaidServeTime); Assert.That(FoodKinds, Does.Contain(next.TableDish!.Food));
            Equal(next.EatRemaining, RemiliaEatTime); Assert.That(next.Maids.All(m => m.Phase == MaidPhase.Leave), Is.True);
        }
        // 元テスト: 停止中は配膳・休憩・食事・乱数が進まない
        [Test]
        public void Stopped()
        {
            var state = Serving(); state.Mode = TimeMode.Stopped; state.TableDish = new TableDish { Food = FoodKind.Steak }; state.EatRemaining = 1;
            DeepEqual(Dish.UpdateDishes(state, 10), state);
        }
        // 元テスト: 1: 指定された妖精がcarryで画面内なら優先する
        [Test]
        public void Preferred()
        {
            var state = Play(); foreach (var m in state.Maids) { m.Phase = MaidPhase.Carry; m.X = 100; }
            Equal(LastDish(Dish.SpawnDish(state, 3, 2)).MaidIndex, 2);
        }
        // 元テスト: 2: 指定の妖精が対象外なら画面内carryの最小番号を選ぶ
        [Test]
        public void Alternative()
        {
            var state = Play(); foreach (var m in state.Maids) { m.Phase = MaidPhase.Carry; m.X = 100; } state.Maids[2].Phase = MaidPhase.Serve;
            Equal(LastDish(Dish.SpawnDish(state, 3, 2)).MaidIndex, 0);
        }
        // 元テスト: 3: 対象がいなければ指定妖精を近い端に入れる（x=%s）
        [TestCase(-40d, 20d, EntrySide.Left, 1d), TestCase(400d, 340d, EntrySide.Right, -1d)]
        public void BringToEdge(double x, double edge, EntrySide side, double direction)
        {
            var state = Resting(); state.Maids[1].X = x; var next = Dish.SpawnDish(state, 5, 1); Equal(LastDish(next).MaidIndex, 1);
            Match(next.Maids[1], new { Phase = MaidPhase.Carry, X = edge, EntrySide = side, Direction = direction });
            Assert.That(next.Maids[1].Y, Is.InRange(MaidRoute.MinY, MaidRoute.MaxY)); DeepEqual(next, Dish.SpawnDish(state, 5, 1)); Equal(state.Maids[1].Phase, MaidPhase.Rest);
        }
        // 元テスト: 同時刻の二つは別の妖精を選ぶ（指定妖精自体が重複していても除外）
        [Test]
        public void DistinctMaids()
        {
            var state = Resting(); state.Maids[1].Phase = MaidPhase.Carry; state.Maids[1].X = 100;
            state = Dish.SpawnDish(state, 2, 0); Equal(LastDish(state).MaidIndex, 1);
            state = Dish.SpawnDish(state, 3, 1); Assert.That(LastDish(state).MaidIndex, Is.Not.EqualTo(1));
        }
        // 元テスト: 前兆は停止し、その位置からn枚出てspillを1秒続けてleaveになる
        [Test]
        public void SpillCycle()
        {
            var state = Play(); state.Maids[0].X = 140; state.Maids[0].Y = 200; state = Dish.SpawnDish(state, 5, 0); var origin = state.Maids[0].Clone();
            state = Dish.UpdateDishes(state, DishWarning / 2); DeepEqual(state.Maids[0], origin); state = Dish.UpdateDishes(state, DishWarning / 2);
            Match(state.Maids[0], new { Phase = MaidPhase.Spill, Remaining = MaidSpillTime, origin.X, origin.Y, origin.Direction });
            Equal(LastDish(state).Status, TroubleStatus.Active); Equal(LastDish(state).Plates.Count, 5);
            foreach (var p in LastDish(state).Plates) Match(p, new { origin.X, origin.Y });
            state = Dish.UpdateDishes(state, MaidSpillTime); Match(state.Maids[0], new { Phase = MaidPhase.Leave, origin.X, origin.Y });
            state = Dish.UpdateDishes(state, 0.1); Assert.That(state.Maids[0].X, Is.GreaterThan(origin.X)); Equal(state.TableDish, null);
        }
    }
}
