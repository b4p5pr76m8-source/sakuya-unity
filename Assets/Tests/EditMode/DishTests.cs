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
    public sealed class DishTests
    {
        private static GameState Playing() { var s = GameState.CreateState(42); s.Screen = Screen.Play; return s; }
        private static DishTrouble D(GameState s) => (DishTrouble)s.Troubles[0];
        private static GameState Active(int count = 3) => Dish.UpdateDishes(Dish.SpawnDish(Playing(), count), DishWarning);
        // 元テスト: 同じシードで同じ初速になり、元のstateは変更しない（%s枚）
        [TestCase(2), TestCase(3), TestCase(4)]
        public void SeedAndImmutability(int count)
        {
            var state = Playing(); DeepEqual(Dish.SpawnDish(state, count), Dish.SpawnDish(Playing(), count));
            Equal(state.RngSeed, Playing().RngSeed); Assert.That(state.Troubles, Is.Empty);
            Assert.That(Dish.SpawnDish(state, count).RngSeed, Is.Not.EqualTo(state.RngSeed));
        }
        // 元テスト: 横の初速は枚数に応じた基準±揺らぎで左から右へ散り、上向きの初速は範囲内（%s枚）
        [TestCase(2), TestCase(3), TestCase(4)]
        public void InitialSpeeds(int count)
        {
            foreach (uint seed in new uint[] { 1, 42, 12345, 0xffffffff })
            {
                var s = Playing(); s.RngSeed = seed; var plates = D(Dish.SpawnDish(s, count)).Plates;
                for (int i = 0; i < plates.Count; i++)
                {
                    var p = plates[i]; double basis = -DishSpreadX + 2 * DishSpreadX * (i + 0.5) / count;
                    Assert.That(p.Vx, Is.InRange(basis - DishSpreadJitter, basis + DishSpreadJitter));
                    Assert.That(-p.Vy, Is.InRange(DishUpMin, DishUpMax));
                    if (i > 0) Assert.That(p.Vx, Is.GreaterThan(plates[i - 1].Vx));
                }
                Assert.That(plates[0].Vx, Is.LessThan(0)); Assert.That(plates[count - 1].Vx, Is.GreaterThan(0));
            }
        }
        // 元テスト: 前兆中はその位置に留まり、そこから皿を出した後はspillになる
        [Test]
        public void WarningThenSpill()
        {
            var state = GameState.CreateState(42, Screen.Play); state.Maids[0].X = 100;
            state = Dish.SpawnDish(state, 3); var origin = state.Maids[0].Clone();
            state = Dish.UpdateDishes(state, DishWarning / 2); Equal(D(state).Status, TroubleStatus.Warning); DeepEqual(state.Maids[0], origin);
            state = Dish.UpdateDishes(state, DishWarning / 2); Equal(D(state).Status, TroubleStatus.Active);
            Assert.That(D(state).Plates.All(p => p.X == origin.X && p.Y == origin.Y), Is.True); Equal(state.Maids[0].Phase, MaidPhase.Spill);
            Match(Dish.UpdateDishes(state, 0.1).Maids[0], new { X = origin.X, Y = origin.Y, Phase = MaidPhase.Spill });
            var initial = GameState.CreateState(42, Screen.Play); initial.Maids[0].X = 100;
            var crossed = Dish.UpdateDishes(Dish.SpawnDish(initial, 3), DishWarning + 0.1);
            DeepEqual(crossed.Maids[0], Dish.UpdateDishes(state, 0.1).Maids[0]);
        }
        // 元テスト: 高さ%sから出る皿の初速を頂点y70で抑える
        [TestCase(110d), TestCase(160d), TestCase(380d), TestCase(450d), TestCase(70d), TestCase(60d)]
        public void ApexCap(double y)
        {
            for (uint seed = 0; seed < 30; seed++)
            {
                var initial = GameState.CreateState(seed, Screen.Play); initial.Maids[0].X = 100; initial.Maids[0].Y = y;
                foreach (var p in D(Dish.SpawnDish(initial, 5)).Plates)
                {
                    double cap = Math.Sqrt(2 * Gravity * Math.Max(0, y - DishApexMinY));
                    Assert.That(-p.Vy, Is.InRange(Math.Min(DishUpMin, cap), Math.Min(DishUpMax, cap)));
                    if (y >= DishApexMinY) Assert.That(p.Y - p.Vy * p.Vy / (2 * Gravity), Is.GreaterThanOrEqualTo(DishApexMinY - 1e-10));
                    else Equal(Math.Abs(p.Vy), 0d);
                    var apex = Dish.UpdateDishes(Dish.UpdateDishes(Dish.SpawnDish(initial, 5), DishWarning), -p.Vy / Gravity);
                    Assert.That(D(apex).Plates.Single(plate => plate.Id == p.Id).Y, Is.GreaterThanOrEqualTo(Math.Min(y, DishApexMinY) - 1e-10));
                }
                foreach (var p in D(Dish.SpawnMeiling(initial)).Plates)
                {
                    Assert.That(-p.Vy, Is.InRange(MeilingSpeedUpMin, MeilingSpeedUpMax));
                    Assert.That(p.Y - p.Vy * p.Vy / (2 * Gravity), Is.GreaterThanOrEqualTo(DishApexMinY));
                }
            }
        }
        // 元テスト: timeToImpactは放物線の床到達時刻と一致し、最短の皿を返す
        [Test]
        public void ImpactTime()
        {
            var state = Active(); var t = D(state);
            for (int i = 0; i < t.Plates.Count; i++) { t.Plates[i].Y = 250 + i * 70; t.Plates[i].Vy = -400 + i * 250; }
            foreach (var p in t.Plates) { double time = Dish.PlateTimeToImpact(p); Assert.That(p.Y + p.Vy * time + Gravity * time * time / 2, Is.EqualTo(Layout.FloorY).Within(0.5e-9)); }
            Equal(Dish.TimeToImpact(t), t.Plates.Min(Dish.PlateTimeToImpact)); var next = Dish.UpdateDishes(state, 0.1);
            Near(Dish.TimeToImpact(D(next)), Dish.TimeToImpact(t) - 0.1);
            Near(D(next).Plates[0].Y, t.Plates[0].Y + t.Plates[0].Vy * 0.1 + Gravity * 0.1 * 0.1 / 2);
        }
        // 元テスト: 床到達時刻ちょうどで割れ、保存済みと破損済みは残り時間の対象外
        [Test]
        public void ExactImpact()
        {
            var state = Active(2); D(state).Plates[0].Status = PlateStatus.Saved; var p = D(state).Plates[1]; double impact = Dish.PlateTimeToImpact(p);
            Equal(Dish.TimeToImpact(D(state)), impact); var next = Dish.UpdateDishes(state, impact);
            Equal(D(next).Plates[1].Status, PlateStatus.Broken); Equal(D(next).Status, TroubleStatus.Resolved);
            Equal(next.Mood, state.Mood - DishBreakMood); Equal(Dish.TimeToImpact(D(next)), double.PositiveInfinity);
        }
        // 元テスト: 通常時は皿もworld時間の倍率で進む
        [Test]
        public void WorldScale()
        {
            var state = Active(2); var next = WebUpdateHarness.Update(state, new GestureFrame(), 0.1); double dt = 0.1 * NormalScale; var p = D(state).Plates[0];
            Near(D(next).Plates[0].Y, p.Y + p.Vy * dt + Gravity * dt * dt / 2);
        }
        // 元テスト: 前兆境界の余り時間だけ落下する
        [Test]
        public void WarningRemainder()
        {
            var state = Dish.SpawnDish(Playing(), 2); var p = D(state).Plates[0]; var next = Dish.UpdateDishes(state, DishWarning + 0.1);
            Near(D(next).Plates[0].Y, p.Y + p.Vy * 0.1 + Gravity * 0.1 * 0.1 / 2);
        }
        // 元テスト: 停止中は位置、速度、前兆、片付け時間が進まない
        [Test]
        public void Stopped()
        {
            var state = Active(); state.Mode = TimeMode.Stopped; DeepEqual(D(Dish.UpdateDishes(state, 1)), D(state));
            var warning = Dish.SpawnDish(Playing(), 2); warning.Mode = TimeMode.Stopped; DeepEqual(D(Dish.UpdateDishes(warning, 1)), D(warning));
        }
        // 元テスト: 壁で速さを保って跳ね返る（vx=%s）
        [TestCase(-100d, DishRadius + 1, 1), TestCase(100d, VirtualWidth - DishRadius - 1, -1)]
        public void WallBounce(double vx, double x, int direction)
        {
            var state = Active(2); var p = D(state).Plates[0]; p.X = x; p.Vx = vx; double impact = Dish.TimeToImpact(D(state)); var next = Dish.UpdateDishes(state, 0.1);
            Equal(D(next).Plates[0].Vx, direction * Math.Abs(vx)); Assert.That(D(next).Plates[0].X, Is.InRange(DishRadius, VirtualWidth - DishRadius));
            Near(Dish.TimeToImpact(D(next)), impact - 0.1);
        }
        // 元テスト: 全部割れるとfailed、割れた枚数分だけmoodが減り、再度減らない
        [Test]
        public void AllBroken()
        {
            var state = Active(); var next = Dish.UpdateDishes(state, 3); Equal(D(next).Status, TroubleStatus.Failed);
            Assert.That(D(next).Plates.All(p => p.Status == PlateStatus.Broken && p.Y == Layout.FloorY), Is.True);
            Equal(next.Mood, state.Mood - 3 * DishBreakMood); Equal(Dish.UpdateDishes(next, 3).Mood, next.Mood); Equal(D(state).Status, TroubleStatus.Active);
        }
        // 元テスト: %sの皿が割れるたびに増え、保存済みや破損済みは重複しない
        [TestCase(DishSource.Fairy), TestCase(DishSource.Meiling)]
        public void BrokenLog(DishSource source)
        {
            var spawned = source == DishSource.Fairy ? Dish.SpawnDish(Playing(), 3) : Dish.SpawnMeiling(Playing());
            var state = Dish.UpdateDishes(spawned, D(spawned).WarningRemaining); var plates = D(state).Plates; plates[0].Status = PlateStatus.Saved;
            plates[1].Y = Layout.FloorY - 1; plates[1].Vy = 100; foreach (var p in plates.Skip(2)) { p.Y = 200; p.Vy = 0; }
            var first = Dish.UpdateDishes(state, 0.02); Equal(first.Log.BrokenDishes, 1); Equal(state.Log.BrokenDishes, 0);
            var all = Dish.UpdateDishes(first, 3); Equal(all.Log.BrokenDishes, plates.Count - 1); Equal(Dish.UpdateDishes(all, 3).Log.BrokenDishes, all.Log.BrokenDishes);
            first.Mode = TimeMode.Stopped; Equal(Dish.UpdateDishes(first, 3).Log.BrokenDishes, 1);
        }
    }
}
