#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Game.Config;
namespace Sakuya.Tests
{
    public sealed class TimeTests
    {
        private static readonly GestureFrame Idle = new GestureFrame();
        private static GameState Playing() { var s = GameState.CreateState(); s.Screen = Screen.Play; return s; }
        private static GameState Update(GameState s, GestureFrame f, double dt) => WebUpdateHarness.Update(s, f, dt);
        private static GameState T(GameState s, int taps, double dt) => TimeControl.UpdateTime(s, new ClockInput(taps), dt);
        private static Point P(double degrees, double radius = 40) => new Point(Layout.Clock.X + radius * Math.Cos(degrees * Math.PI / 180), Layout.Clock.Y + radius * Math.Sin(degrees * Math.PI / 180));
        private static PointerSample Sample(double time, double degrees = 0, double radius = 40) { var p = P(degrees, radius); return new PointerSample(time, p.X, p.Y); }
        private sealed class Winding
        {
            public GameState State;
            public GestureRecognizer Gestures = new GestureRecognizer();
            private double time;
            private double radius;
            public Winding(double start = 0, double radius = 40, GameState? initial = null) { State = initial ?? Playing(); this.radius = radius; Gestures.Press(Sample(0, start, radius)); }
            public GameState Move(double degrees, double dt = 0.1, double? r = null) { time += dt; Gestures.Move(Sample(time, degrees, r ?? radius)); return State = Update(State, Gestures.Read(time), dt); }
            public GameState Release(double dt = 0) { time += dt; var p = Gestures.Read(time).Pointer!.Position; Gestures.Release(new PointerSample(time, p.X, p.Y)); return State = Update(State, Gestures.Read(time), dt); }
        }
        // 元テスト: 時計は新しい中心(302,574)で、上端までタップでき、そのすぐ外は反応しない
        [Test]
        public void Case01()
        {
            Equal(new Point(Layout.Clock.X, Layout.Clock.Y), new Point(302, 574));
            var edge = new Point(Layout.Clock.X, Layout.Clock.Y - Layout.Clock.Radius);
            Equal(Update(Playing(), new GestureFrame { Taps = new[] { edge } }, 0).Mode, TimeMode.Stopped);
            Equal(Update(Playing(), new GestureFrame { Taps = new[] { new Point(edge.X, edge.Y - 1) } }, 0).Mode, TimeMode.Normal);
        }

        // 元テスト: 初期値と独立した状態を作る
        [Test]
        public void Case02()
        {
            var state = GameState.CreateState(42); var other = GameState.CreateState(42);
            Match(state, new { Screen = Screen.Title, Mode = TimeMode.Normal, Gauge = GaugeStart, Mood = MoodStart, RngSeed = 42u, Wind = (object?)null, WindDegrees = 0d });
            Assert.That(state.Troubles, Is.Not.SameAs(other.Troubles)); Assert.That(state.Log.Judges, Is.Not.SameAs(other.Log.Judges));
        }

        // 元テスト: 通常だけworld時間がNORMAL_SCALEで進み、放置ではインクが増えない
        [Test]
        public void Case03()
        {
            Equal(TimeControl.TimeScale(TimeMode.Normal), NormalScale); Equal(TimeControl.TimeScale(TimeMode.Stopped), 0d);
            Match(T(Playing(), 0, 2), new { WorldTime = 2 * NormalScale, Gauge = GaugeStart });
        }

        // 元テスト: 停止中はworld時間もインクも時間で変わらず、カットイン後のタップで再開する
        [Test]
        public void Case04()
        {
            var stopped = T(Playing(), 1, 0); Equal(T(stopped, 1, 0).Mode, TimeMode.Stopped);
            var next = T(stopped, 0, CutinTime); Match(next, new { Mode = TimeMode.Stopped, Gauge = GaugeStart, WorldTime = 0d });
            Match(T(next, 1, 0), new { Mode = TimeMode.Normal, StopSession = (object?)null });
        }

        // 元テスト: ゲージが停止の下限未満なら停止できない
        [Test]
        public void Case05()
        {
            var below = Playing(); below.Gauge = GaugeMinToStop - 0.01; Equal(T(below, 1, 0).Mode, TimeMode.Normal);
            var at = Playing(); at.Gauge = GaugeMinToStop; Equal(T(at, 1, 0).Mode, TimeMode.Stopped);
        }

        // 元テスト: 短いタップは離す瞬間に停止し、長押しは何もしない
        [Test]
        public void Case06()
        {
            var gestures = new GestureRecognizer(); gestures.Press(Sample(0));
            Equal(Update(Playing(), gestures.Read(0.1), 0).Mode, TimeMode.Normal);
            gestures.Release(Sample(0.2)); Equal(Update(Playing(), gestures.Read(0.2), 0).Mode, TimeMode.Stopped);
            gestures.Press(Sample(1)); var held = Update(Playing(), gestures.Read(1 + LongPressSeconds), 1);
            Match(held, new { Mode = TimeMode.Normal, Gauge = GaugeStart, WorldTime = NormalScale });
            gestures.Release(Sample(2)); Equal(Update(held, gestures.Read(2), 0).Mode, TimeMode.Normal);
        }

        // 元テスト: %sでは時間操作しない
        [TestCase(Screen.Title)]
        [TestCase(Screen.Result)]
        public void Case07(Screen screen)
        {
            var state = Playing(); state.Screen = screen; Assert.That(T(state, 1, 1), Is.SameAs(state));
        }

        // 元テスト: 移動後の時計の上側の開始半径境界から巻ける
        [Test]
        public void Case08()
        {
            var wind = new Winding(-90, WindStartRadius); Near(wind.Move(0).WindDegrees, 90); Near(wind.State.Gauge, GaugeStart + WindPerTurn / 4);
            var outside = new Winding(-90, WindStartRadius + 1); Match(outside.Move(0), new { Wind = (object?)null, WindDegrees = 0d, Gauge = GaugeStart });
        }

        // 元テスト: 方向%sの1周でWIND_PER_TURNがたまり、world時間は通常速度
        [TestCase(1)]
        [TestCase(-1)]
        public void Case09(int direction)
        {
            var wind = new Winding(); foreach (int degrees in new[] { 90, 180, 270, 360 }) wind.Move(degrees * direction);
            Near(wind.State.Gauge, GaugeStart + WindPerTurn); Near(wind.State.WindDegrees, 360); Near(wind.State.WorldTime, 0.4 * NormalScale);
            Equal(wind.State.Mode, TimeMode.Normal); Assert.That(wind.State.Wind, Is.Not.Null);
            Match(wind.Release(), new { Mode = TimeMode.Normal, Wind = (object?)null });
        }

        // 元テスト: %s→%sの折り返しは20°
        [TestCase(170, -170)]
        [TestCase(-170, 170)]
        public void Case10(double start, double end)
        {
            var wind = new Winding(start); Near(wind.Move(end).WindDegrees, 20);
        }

        // 元テスト: 中心とデッド半径の境界は数えず、次の点の基準にもしない
        [Test]
        public void Case11()
        {
            var wind = new Winding(); wind.Move(90); wind.Move(180, 0.1, 0); wind.Move(-90, 0.1, WindDeadRadius);
            Near(wind.State.WindDegrees, 90); Near(wind.Move(180).WindDegrees, 180);
        }

        // 元テスト: 中心から始めた場合、最初の有効点は基準になるだけ
        [Test]
        public void Case12()
        {
            var wind = new Winding(0, 0); Equal(wind.Move(90, 0.1, 40).WindDegrees, 0d); Near(wind.Move(180, 0.1, 40).WindDegrees, 90);
        }

        // 元テスト: 外に出ても数え続け、開始半径ちょうどからも巻ける
        [Test]
        public void Case13()
        {
            var wind = new Winding(0, WindStartRadius); Near(wind.Move(90, 0.1, WindStartRadius * 2).WindDegrees, 90);
        }

        // 元テスト: 時計の外で押し始めたドラッグは途中で時計に入っても巻かない
        [Test]
        public void Case14()
        {
            var wind = new Winding(0, WindStartRadius + 1); wind.Move(90, 0.1, 40);
            Match(wind.Move(180, 0.1, 40), new { Wind = (object?)null, WindDegrees = 0d, Gauge = GaugeStart });
        }

        // 元テスト: 1更新の複数イベントにも共通の速度上限を適用し、超過分は持ち越さない
        [Test]
        public void Case15()
        {
            var start = P(0);
            var drags = new[] { new Drag { PressId = 1, Phase = DragPhase.Start, Start = start, Position = start } }
                .Concat(new[] { 90, 180, 270, 360 }.Select(degrees => new Drag { PressId = 1, Phase = DragPhase.Move, Start = start, Position = P(degrees) })).ToArray();
            var input = new GestureFrame { Pointer = new GesturePointer { Start = start, Position = P(360) }, Drags = drags };
            var state = Update(Playing(), input, 0.1);
            Near(state.WindDegrees, 0.1 * WindMaxTurnsPerSec * 360); Near(state.Gauge, GaugeStart + 0.1 * WindMaxTurnsPerSec * WindPerTurn);
            Equal(Update(state, new GestureFrame { Pointer = input.Pointer }, 1).Gauge, state.Gauge);
        }

        // 元テスト: 実時間が0なら数えず、満タン以上にはならず、角度は満タンでも記録する
        [Test]
        public void Case16()
        {
            var initial = Playing(); initial.Gauge = GaugeMax - 1; var wind = new Winding(0, 40, initial);
            Equal(wind.Move(90, 0).Gauge, GaugeMax - 1); Equal(wind.Move(180).Gauge, GaugeMax); Equal(wind.Move(270).Gauge, GaugeMax);
            Near(wind.State.WindDegrees, 180);
        }

        // 元テスト: 30°以上巻いた短押しは離しても停止しない
        [Test]
        public void Case17()
        {
            var wind = new Winding(0, 50); wind.Move(30, 0.05); Equal(wind.Release(0.05).Mode, TimeMode.Normal);
        }

        // 元テスト: 30°未満の短い時計ドラッグは離すと停止する
        [Test]
        public void Case18()
        {
            var wind = new Winding(0, 50); wind.Move(20, 0.05); Assert.That(wind.State.Wind, Is.Not.Null); Equal(wind.Release(0.05).Mode, TimeMode.Stopped);
        }

        // 元テスト: 巻いた合計で判定し、元の位置に戻ってもタップにしない
        [Test]
        public void Case19()
        {
            var wind = new Winding(0, 50); wind.Move(20, 0.05); wind.Move(0, 0.05); Equal(wind.Release(0.05).Mode, TimeMode.Normal);
        }

        // 元テスト: 停止中には巻けず、その押下は自動再開後も巻けず、線にもならない
        [Test]
        public void Case20()
        {
            var initial = Playing(); initial.Mode = TimeMode.Stopped; initial.StopElapsed = CutinTime; var wind = new Winding(0, 40, initial);
            Match(wind.Move(90), new { Wind = (object?)null, Gauge = GaugeStart, Stroke = Array.Empty<Point>() });
            wind.Move(180, StopPlanTime); Equal(wind.State.Mode, TimeMode.Normal); Equal(wind.Move(270).Gauge, GaugeStart);
        }

        // 元テスト: 停止中の押下を動かさず持ち続け、再開してからドラッグしても巻けない
        [Test]
        public void Case21()
        {
            var gestures = new GestureRecognizer(); gestures.Press(Sample(0)); var stopped = Playing(); stopped.Mode = TimeMode.Stopped; stopped.StopElapsed = CutinTime;
            var resumed = Update(stopped, gestures.Read(StopPlanTime), StopPlanTime); Equal(resumed.Mode, TimeMode.Normal);
            gestures.Move(Sample(StopPlanTime + 0.1, 90));
            Match(Update(resumed, gestures.Read(StopPlanTime + 0.1), 0.1), new { Wind = (object?)null, WindDegrees = 0d, Gauge = GaugeStart });
        }

        // 元テスト: 30°未満でも長いドラッグとキャンセルはタップにしない
        [Test]
        public void Case22()
        {
            var wind = new Winding(0, 50); wind.Move(20, 0.1); Equal(wind.Release(LongPressSeconds).Mode, TimeMode.Normal);
            var cancelled = new Winding(0, 50); cancelled.Move(20, 0.05); cancelled.Gestures.Cancel(1);
            Equal(Update(cancelled.State, cancelled.Gestures.Read(0.1), 0).Mode, TimeMode.Normal);
        }

        // 元テスト: 別の押下IDを無視し、キャンセルとリセットで巻く表示を消し、停止しない
        [Test]
        public void Case23()
        {
            var wind = new Winding(); wind.Move(90); var start = P(0);
            var other = new Drag { PressId = 2, Phase = DragPhase.Move, Start = start, Position = P(180) };
            Equal(Update(wind.State, new GestureFrame { Pointer = new GesturePointer { Start = start, Position = start }, Drags = new[] { other } }, 0.1).Gauge, wind.State.Gauge);
            wind.Gestures.Cancel(1); Match(Update(wind.State, wind.Gestures.Read(1), 0), new { Mode = TimeMode.Normal, Wind = (object?)null });
            wind.Gestures.Reset(); Equal(Update(wind.State, wind.Gestures.Read(1), 0).Wind, null);
        }

    }
}
