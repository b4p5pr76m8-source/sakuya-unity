#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Game.Config;
namespace Sakuya.Tests
{
    public sealed class StrokeTests
    {
        private static void MatchTroubles(GameState actual, GameState expected)
        {
            Equal(actual.Troubles.Count, expected.Troubles.Count);
            for (int i = 0; i < expected.Troubles.Count; i++) DeepEqual(actual.Troubles[i], expected.Troubles[i]);
        }
        private static void DeepEqual(object? actual, object? expected)
        {
            if (expected == null || expected is string || expected.GetType().IsValueType) { Equal(actual, expected); return; }
            Assert.That(actual, Is.Not.Null); Equal(actual!.GetType(), expected.GetType());
            if (expected is System.Collections.IEnumerable values)
            {
                var a = ((System.Collections.IEnumerable)actual).Cast<object?>().ToArray(); var b = values.Cast<object?>().ToArray();
                Equal(a.Length, b.Length); for (int i = 0; i < b.Length; i++) DeepEqual(a[i], b[i]); return;
            }
            foreach (var p in expected.GetType().GetProperties()) DeepEqual(p.GetValue(actual), p.GetValue(expected));
        }
        private static readonly GestureFrame Idle = new GestureFrame();
        private static readonly GestureFrame Clock = new GestureFrame { Taps = new[] { new Point(Layout.Clock.X, Layout.Clock.Y) } };
        private static readonly Point Origin = new Point(300, 470);
        private static GameState Playing() { var s = GameState.CreateState(42); s.Screen = Screen.Play; return s; }
        private static GameState Update(GameState s, GestureFrame f, double dt) => WebUpdateHarness.Update(s, f, dt);
        private static GameState Stopped() => Update(Update(Playing(), Clock, 0), Idle, CutinTime);
        private static Drag D(DragPhase phase, Point position, Point? start = null, int pressId = 1) => new Drag { Phase = phase, Position = position, Start = start ?? Origin, PressId = pressId };
        private static GameState Input(GameState s, params Drag[] drags) => Update(s, new GestureFrame { Drags = drags }, 0);
        private static GameState Line(GameState s, params Point[] points) => Input(s, new[] { D(DragPhase.Start, Origin, Origin) }.Concat(points.Select(p => D(DragPhase.Move, p, Origin))).ToArray());
        private static GameState Release(GameState s) => Input(s, D(DragPhase.End, s.Stroke.Last(), Origin));
        private static GameState Finish(GameState s) => Update(s, Idle, s.Dash!.Duration);
        private static DishTrouble DishOf(GameState s) => s.Troubles.OfType<DishTrouble>().First();
        private static GameState Targets(int count = 1)
        {
            var s = Sun.UpdateSuns(Sun.SpawnSun(Dish.UpdateDishes(Dish.SpawnDish(Playing(), count), DishWarning)), SunWarning);
            foreach (var t in s.Troubles) {
                if (t is DishTrouble dish) { dish.Status = TroubleStatus.Active; foreach (var p in dish.Plates) { p.Status = PlateStatus.Flying; p.X = 200; p.Y = 350; p.Vy = 0; } }
                else if (t is SunTrouble sun) sun.Progress = 0.9;
            }
            return Update(Update(s, Clock, 0), Idle, CutinTime);
        }
        // 元テスト: 開始点だけではインクを使わず、咲夜の点を持たない
        [Test]
        public void Case01()
        {
            var state = Stopped(); var start = new Point(100, 200); var next = Input(state, D(DragPhase.Start, new Point(200, 300), start));
            Equal(next.Stroke, new[] { start }); Equal(next.Gauge, state.Gauge);
            Equal(typeof(GameState).GetProperties().Any(p => string.Equals(p.Name, "sakuya", StringComparison.OrdinalIgnoreCase)), false);
            Equal(state.Stroke, Array.Empty<Point>());
        }

        // 元テスト: カットイン中は線を引けず時計でも再開しない
        [Test]
        public void Case02()
        {
            var state = Update(Playing(), Clock, 0); var before = Update(state, Idle, CutinTime - 0.01);
            Equal(Input(before, D(DragPhase.Start, Origin)).Stroke, Array.Empty<Point>()); Equal(Update(before, Clock, 0).Mode, TimeMode.Stopped);
            var ready = Update(before, Idle, 0.01); Equal(Input(ready, D(DragPhase.Start, Origin)).Stroke, new[] { Origin });
            Equal(Update(ready, Clock, 0).Mode, TimeMode.Normal);
        }

        // 元テスト: カットイン終了をまたぐ入力と、そこで始めたドラッグの続きは線にしない
        [Test]
        public void Case03()
        {
            var state = Update(Update(Playing(), Clock, 0), Idle, CutinTime - 0.01);
            var crossed = Update(state, new GestureFrame { Drags = new[] { D(DragPhase.Start, Origin), D(DragPhase.Move, new Point(200, 300)) } }, 0.01);
            Equal(crossed.Stroke, Array.Empty<Point>());
            var continued = Input(crossed, D(DragPhase.Move, new Point(100, 200)), D(DragPhase.End, new Point(100, 200)));
            Equal(continued.Stroke, Array.Empty<Point>()); Equal(continued.Dash, null);
        }

        // 元テスト: 計画時間はカットイン終了後から数える
        [Test]
        public void Case04()
        {
            var state = Update(Playing(), Clock, 0); var before = Update(state, Idle, CutinTime + StopPlanTime - 0.01);
            Equal(before.Mode, TimeMode.Stopped); Equal(Update(before, Idle, 0.02).Mode, TimeMode.Normal);
        }

        // 元テスト: 時計の中心から距離 %s で始めたドラッグは線にしない
        [TestCase(0d)]
        [TestCase(Layout.Clock.Radius)]
        public void Case05(double offset)
        {
            var state = Stopped(); var start = new Point(Layout.Clock.X - offset, Layout.Clock.Y);
            var next = Input(state, D(DragPhase.Start, start, start), D(DragPhase.Move, new Point(200, 300), start), D(DragPhase.End, new Point(200, 300), start));
            Equal(next.Stroke, Array.Empty<Point>()); Equal(next.StrokePressId, null); Equal(next.Gauge, state.Gauge); Equal(next.Dash, null);
        }

        // 元テスト: 時計の半径のすぐ外なら線を始める
        [Test]
        public void Case06()
        {
            var state = Stopped(); var start = new Point(Layout.Clock.X - Layout.Clock.Radius - 1, Layout.Clock.Y);
            Equal(Input(state, D(DragPhase.Start, start, start)).Stroke, new[] { new Point(start.X, StrokeBounds.MaxY) });
        }

        // 元テスト: 移動後の時計の上端からは線を始めず、そのすぐ外からは始める
        [Test]
        public void Case07()
        {
            var state = Stopped(); var edge = new Point(Layout.Clock.X, Layout.Clock.Y - Layout.Clock.Radius);
            Equal(Input(state, D(DragPhase.Start, edge, edge)).Stroke, Array.Empty<Point>());
            var outside = new Point(edge.X, edge.Y - 1);
            Equal(Input(state, D(DragPhase.Start, outside, outside)).Stroke, new[] { new Point(outside.X, StrokeBounds.MaxY) });
        }

        // 元テスト: 範囲外の開始点 %j を動ける範囲に押し込む
        [TestCase(-1000d, 1000d, StrokeBounds.MinX, StrokeBounds.MaxY)]
        [TestCase(1000d, -1000d, StrokeBounds.MaxX, StrokeBounds.MinY)]
        public void Case08(double x, double y, double targetX, double targetY)
        {
            var state = Stopped(); var start = new Point(x, y); var next = Input(state, D(DragPhase.Start, start, start));
            Equal(next.Stroke, new[] { new Point(targetX, targetY) }); Equal(next.Gauge, state.Gauge);
        }

        // 元テスト: 長さに比例して消費し、インク不足の区間を切り詰め、0では伸ばさない
        [Test]
        public void Case09()
        {
            var state = Stopped(); var drawn = Line(state, new Point(300, 370)); Equal(drawn.Gauge, state.Gauge - 100 * StrokeInkPerPx);
            var initial = state.Clone(); initial.Gauge = 5; var empty = Line(initial, new Point(300, 300)); Equal(empty.Gauge, 0d);
            Near(Stroke.StrokeLength(empty.Stroke), 5 / StrokeInkPerPx);
            Equal(Input(empty, D(DragPhase.Move, new Point(20, 90))).Stroke, empty.Stroke);
            Equal(empty.Mode, TimeMode.Stopped); Equal(state.Stroke, Array.Empty<Point>());
        }

        // 元テスト: 点を移動範囲内に押し込む
        [Test]
        public void Case10()
        {
            var next = Line(Stopped(), new Point(1000, -1000)); Equal(next.Stroke.Last(), new Point(StrokeBounds.MaxX, StrokeBounds.MinY));
        }

        // 元テスト: 離すと実時間で駆け抜け、終了時に皿と日光を一斉に直してまとめ直しになる
        [Test]
        public void Case11()
        {
            var before = Targets(); var drawn = Line(before, new Point(200, 350), new Point(70, 200)); var dash = Release(drawn);
            Near(dash.Dash!.Duration, Math.Max(DashMinTime, Math.Min(DashMaxTime, Stroke.StrokeLength(drawn.Stroke) / DashSpeed)));
            Equal(dash.Troubles.All(t => t.Status == TroubleStatus.Active), true);
            var halfway = Update(dash, Idle, dash.Dash.Duration / 2); Equal(halfway.WorldTime, before.WorldTime);
            // 元の toEqual(before.troubles) と同じく全フィールドを比較。
            MatchTroubles(halfway, before);
            var done = Update(halfway, Idle, dash.Dash.Duration / 2);
            Equal(done.Mode, TimeMode.Normal); Equal(done.Troubles.All(t => t.Status == TroubleStatus.Resolved), true);
            Equal(DishOf(done).Plates[0].Status, PlateStatus.Saved); Equal(done.Log.ComboCount, 1);
            Equal(done.Log.Judges[Judge.Perfect], 1); Equal(done.Log.Judges[Judge.Shosha], 1);
            Equal(done.Score, (100 * 2 + 120 * 3) * 1.5); Equal(done.WorldTime, before.WorldTime);
            Assert.That(Update(done, Idle, 0.01).WorldTime, Is.GreaterThan(done.WorldTime)); Equal(Update(done, Clock, 0).Stroke, Array.Empty<Point>());
        }

        // 元テスト: 線分の途中で届く皿だけ回収し、遠い皿は動き出してから落下する
        [Test]
        public void Case12()
        {
            var state = Targets(2); var plates = DishOf(state).Plates;
            plates[0].X = 250; plates[0].Y = 400 + StrokeReach; plates[1].X = 250; plates[1].Y = 400 + StrokeReach + 1;
            var done = Finish(Release(Line(state, new Point(300, 400), new Point(150, 400))));
            Equal(DishOf(done).Plates.Select(p => p.Status), new[] { PlateStatus.Saved, PlateStatus.Flying });
            Equal(DishOf(done).Status, TroubleStatus.Active); Equal(DishOf(Update(done, Idle, 1)).Status, TroubleStatus.Resolved);
        }

        // 元テスト: warning中は皿も日光も直さない
        [Test]
        public void Case13()
        {
            var state = Update(Update(Sun.SpawnSun(Dish.SpawnDish(Playing(), 1)), Clock, 0), Idle, CutinTime);
            var done = Finish(Release(Line(state, new Point(40, 440), new Point(70, 200))));
            Equal(done.Troubles.All(t => t.Status == TroubleStatus.Warning), true); Equal(DishOf(done).Plates[0].Status, PlateStatus.Flying);
        }

        // 元テスト: 制限時間で線なしなら再開、線ありならその場から駆け抜ける
        [Test]
        public void Case14()
        {
            var state = Stopped(); var before = Update(state, Idle, StopPlanTime - 0.01); Equal(before.Mode, TimeMode.Stopped);
            Equal(Update(before, Idle, 0.02).Mode, TimeMode.Normal); var drawn = Line(state, new Point(200, 300));
            var timed = Update(drawn, Idle, StopPlanTime); Equal(timed.Dash?.Elapsed, 0d); Equal(timed.Stroke, drawn.Stroke);
        }

        // 元テスト: 停止中のタップは線なしなら再開し、線ありと駆け抜け中は無視する
        [Test]
        public void Case15()
        {
            Equal(Update(Stopped(), Clock, 0).Mode, TimeMode.Normal); var drawn = Line(Stopped(), new Point(200, 300));
            Equal(Update(drawn, Clock, 0).Stroke, drawn.Stroke); var dash = Release(drawn);
            Match(Update(dash, Clock, 0).Dash, new { dash.Dash!.Elapsed, dash.Dash.Duration });
        }

        // 元テスト: 停止中は時間でインクを消費せず、棚の4スロットを超えて保存できる
        [Test]
        public void Case16()
        {
            var state = Targets(7); Equal(Update(state, Idle, 1).Gauge, state.Gauge);
            var done = Finish(Release(Line(state, new Point(200, 350)))); Equal(DishOf(done).Plates.All(p => p.Status == PlateStatus.Saved), true);
            Equal(DishOf(done).Plates.Count(p => p.Slot != null), Layout.Slots.Count);
            Equal(DishOf(Dish.UpdateDishes(done, DishStorageTime)).Plates.All(p => p.Slot == null), true);
        }

        // 元テスト: カーテンは線分と四角の交差で判定する（端点が外でも通る）
        [Test]
        public void Case17()
        {
            Equal(Stroke.StrokeCrossesCurtain(new[] { new Point(20, 200), new Point(200, 200) }), true);
            Equal(Stroke.StrokeCrossesCurtain(new[] { new Point(20, 310), new Point(200, 310) }), false);
            Equal(Stroke.StrokeCrossesCurtain(new[] { new Point(26, 304) }), true);
        }

        // 元テスト: 駆け抜け時間の下限と上限を守る
        [Test]
        public void Case18()
        {
            Equal(Release(Line(Stopped(), new Point(290, 470))).Dash?.Duration, DashMinTime);
            var state = Stopped(); state.Gauge = 100; var longLine = Line(state, new Point(20, 90), new Point(340, 500), new Point(20, 90));
            Equal(Release(longLine).Dash?.Duration, DashMaxTime);
        }

        // 元テスト: 棚がすでに満杯でも残りの皿を全て保存する
        [Test]
        public void Case19()
        {
            var state = Targets(7);
            for (int i = 0; i < Layout.Slots.Count; i++) { var p = DishOf(state).Plates[i]; p.X = Layout.Slots[i].X; p.Y = Layout.Slots[i].Y; p.Status = PlateStatus.Saved; p.Slot = i; }
            var done = Finish(Release(Line(state, new Point(200, 350)))); Equal(DishOf(done).Status, TroubleStatus.Resolved);
            Equal(DishOf(done).Plates.All(p => p.Status == PlateStatus.Saved), true); Equal(DishOf(done).Plates.Count(p => p.Slot != null), Layout.Slots.Count);
        }

        // 元テスト: 通常中は線を引けない
        [Test]
        public void Case20()
        {
            var state = Playing(); Equal(Line(state, new Point(200, 350)).Stroke, Array.Empty<Point>());
        }

        // 元テスト: 実際のジェスチャーから始点・move・releaseを接続する
        [Test]
        public void Case21()
        {
            var gestures = new GestureRecognizer(); gestures.Press(new PointerSample(0, Origin.X, Origin.Y)); gestures.Move(new PointerSample(0.1, 200, 350));
            var state = Update(Stopped(), gestures.Read(0.1), 0); Equal(state.Stroke, new[] { Origin, new Point(200, 350) });
            gestures.Release(new PointerSample(0.2, 200, 350)); Assert.That(Update(state, gestures.Read(0.2), 0).Dash, Is.Not.Null);
        }

    }
}
