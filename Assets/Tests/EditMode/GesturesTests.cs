#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Game.Config;
namespace Sakuya.Tests
{
    public sealed class GesturesTests
    {
        private static PointerSample P(double time, double x = 100, double y = 200, int pointerId = 1) => new PointerSample(time, x, y, pointerId);
        private static Point Pos(double x = 100, double y = 200) => new Point(x, y);
        private static object D(DragPhase phase, Point start, Point position, bool cancelled = false) => new { PressId = 1, Phase = phase, Start = start, Position = position, Cancelled = cancelled, Velocity = new Point(0, 0) };
        private static void Empty(GestureFrame frame) { Match(frame, new { Pointer = (object?)null, Taps = Array.Empty<Point>(), Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>(), LongPress = false }); }
        // 元テスト: 0.25 秒未満で離した瞬間だけタップを返す
        [Test]
        public void Case01()
        {
            var input = new GestureRecognizer(); input.Press(P(0));
            Equal(input.Read(0.1).Taps, Array.Empty<Point>());
            input.Release(P(LongPressSeconds - 0.001)); Equal(input.Read(0.3).Taps, new[] { Pos() });
            Equal(input.Read(0.4).Taps, Array.Empty<Point>());
        }

        // 元テスト: ちょうど 0.25 秒から押している間は継続して true、離すと false
        [Test]
        public void Case02()
        {
            var input = new GestureRecognizer(); input.Press(P(0));
            Equal(input.Read(LongPressSeconds - 0.001).LongPress, false);
            Match(input.Read(LongPressSeconds), new { LongPress = true, Pointer = new { Start = Pos(), Position = Pos() } });
            Equal(input.Read(1).LongPress, true); input.Release(P(1));
            Match(input.Read(1), new { LongPress = false, Taps = Array.Empty<Point>() });
        }

        // 元テスト: ちょうど 0.25 秒で離した場合もタップにならない
        [Test]
        public void Case03()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Release(P(LongPressSeconds));
            Equal(input.Read(1).Taps, Array.Empty<Point>());
        }

        // 元テスト: 動かず同じ位置の move が来てもタップできる
        [Test]
        public void Case04()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1)); input.Release(P(0.2));
            Match(input.Read(0.2), new { Taps = new[] { Pos() }, Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>() });
        }

        // 元テスト: TAP_SLOP 以内（境界を含む）のブレはタップになる
        [Test]
        public void Case05()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.05, 100 + TapSlop / 2)); input.Move(P(0.1, 100 + TapSlop));
            Match(input.Read(0.1), new { Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>() });
            input.Release(P(0.2, 100 - TapSlop));
            Match(input.Read(0.2), new { Taps = new[] { Pos(100 - TapSlop) }, Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>() });
        }

        // 元テスト: TAP_SLOP 以内のブレで 0.25 秒以上押すと長押しになる
        [Test]
        public void Case06()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 100, 200 + TapSlop));
            Match(input.Read(LongPressSeconds), new { LongPress = true, Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>() });
            Equal(input.Read(1).LongPress, true); input.Release(P(1, 100, 200 + TapSlop));
            Match(input.Read(1), new { LongPress = false, Taps = Array.Empty<Point>(), Drags = Array.Empty<Drag>(), Swipes = Array.Empty<Swipe>() });
        }

        // 元テスト: 押した位置からの距離が TAP_SLOP を超えるとドラッグになり、戻っても長押しにならない
        [Test]
        public void Case07()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 100 + TapSlop));
            Equal(input.Read(0.1).Drags, Array.Empty<Drag>()); input.Move(P(0.2, 100 + TapSlop, 201));
            Match(input.Read(LongPressSeconds), new { LongPress = false, Drags = new[] { D(DragPhase.Start, Pos(), Pos()), D(DragPhase.Move, Pos(), Pos(100 + TapSlop, 201)) } });
            input.Move(P(0.3)); Match(input.Read(1), new { LongPress = false, Drags = new[] { new { PressId = 1, Phase = DragPhase.Move } } });
            input.Release(P(1)); Match(input.Read(1), new { LongPress = false, Taps = Array.Empty<Point>(), Swipes = Array.Empty<Swipe>(), Drags = new[] { new { PressId = 1, Phase = DragPhase.End } } });
        }

        // 元テスト: 長押し成立後でもドラッグを始めると longPress は false になる
        [Test]
        public void Case08()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); Equal(input.Read(LongPressSeconds).LongPress, true);
            input.Move(P(1, 100 + TapSlop + 1)); Equal(input.Read(1).LongPress, false);
        }

        // 元テスト: 最初の移動で開始し、移動・終了を順番に返す
        [Test]
        public void Case09()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 120, 210));
            var moving = input.Read(0.1);
            Match(moving.Drags, new[] { D(DragPhase.Start, Pos(), Pos()), D(DragPhase.Move, Pos(), Pos(120, 210)) });
            input.Move(P(0.2, 140, 220)); input.Release(P(0.3, 140, 220));
            Equal(input.Read(0.3).Drags.Select(d => d.Phase), new[] { DragPhase.Move, DragPhase.End });
            Equal(input.Read(0.4).Drags, Array.Empty<Drag>()); Equal(moving.Drags.Count, 2);
        }

        // 元テスト: %s の方向・直線距離・実時間を返す
        [TestCase(SwipeDirection.Left, 40, 200, 60)]
        [TestCase(SwipeDirection.Right, 160, 200, 60)]
        [TestCase(SwipeDirection.Up, 100, 120, 80)]
        [TestCase(SwipeDirection.Down, 100, 280, 80)]
        [TestCase(SwipeDirection.Right, 140, 230, 50)]
        [TestCase(SwipeDirection.Down, 130, 240, 50)]
        public void Case10(SwipeDirection direction, double x, double y, double distance)
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, x, y)); input.Release(P(0.4, x, y));
            var frame = input.Read(0.4);
            Match(frame.Swipes, new[] { new { PressId = 1, Start = Pos(), End = Pos(x, y), Direction = direction, Distance = distance, Duration = 0.4 } });
            Equal(frame.Taps, Array.Empty<Point>()); Equal(input.Read(0.5).Swipes, Array.Empty<Swipe>());
        }

        // 元テスト: 離すまで move がなくても開始と最終移動と終了を記録する
        [Test]
        public void Case11()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Release(P(0.1, 40, 200)); var frame = input.Read(0.1);
            Equal(frame.Drags.Select(d => d.Phase), new[] { DragPhase.Start, DragPhase.Move, DragPhase.End });
            Equal(frame.Swipes.Count, 1); Equal(frame.Taps, Array.Empty<Point>());
        }

        // 元テスト: 往復して開始点に戻った場合はタップや距離ゼロのスワイプにならない
        [Test]
        public void Case12()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 150, 200)); input.Release(P(0.2));
            Match(input.Read(0.2), new { Taps = Array.Empty<Point>(), Swipes = Array.Empty<Swipe>() });
        }

        // 元テスト: キャンセルではドラッグ終了だけを返し、長押しを解除する
        [Test]
        public void Case13()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 120, 200)); input.Read(1); input.Cancel(1);
            var frame = input.Read(2); Match(frame, new { Taps = Array.Empty<Point>(), Swipes = Array.Empty<Swipe>(), LongPress = false });
            Match(frame.Drags, new[] { D(DragPhase.End, Pos(), Pos(120), true) });
        }

        // 元テスト: 移動前のキャンセルは操作を確定しない
        [Test]
        public void Case14()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Cancel(1); input.Release(P(0.1)); Empty(input.Read(1));
        }

        // 元テスト: 処理中の指以外の開始・移動・終了・キャンセルを無視する
        [Test]
        public void Case15()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Press(P(0.01, 50, 60, 2)); input.Move(P(0.02, 10, 10, 2));
            input.Release(P(0.03, 10, 10, 2)); input.Cancel(2); input.Release(P(0.1));
            Match(input.Read(0.1), new { Taps = new[] { Pos() }, Swipes = Array.Empty<Swipe>(), Drags = Array.Empty<Drag>() });
        }

        // 元テスト: reset は押下と未消費イベントをすべて消す
        [Test]
        public void Case16()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Release(P(0.1)); input.Press(P(0.2)); input.Move(P(0.3, 150, 200));
            input.Reset(); Empty(input.Read(1)); input.Press(P(2)); input.Release(P(2.1)); Equal(input.Read(2.1).Taps.Count, 1);
        }

        // 元テスト: 何も押していないときの移動・終了を無視する
        [Test]
        public void Case17()
        {
            var input = new GestureRecognizer(); input.Move(P(0)); input.Release(P(0.1)); Empty(input.Read(1));
        }

        // 元テスト: 同じ押下のDragとSwipeは共通のpressId、次の押下・reset後は新しい連番になる
        [Test]
        public void Case18()
        {
            var input = new GestureRecognizer();
            foreach (int pressId in new[] { 1, 2, 3 }) {
                input.Press(P(pressId)); input.Release(P(pressId + 0.1, 40, 200)); var frame = input.Read(pressId + 0.1);
                Equal(frame.Drags.Select(d => d.PressId), new[] { pressId, pressId, pressId }); Equal(frame.Swipes[0].PressId, pressId);
                if (pressId == 2) input.Reset();
            }
        }

        // 元テスト: 短い押下は押した位置から計算し、start / move はゼロ
        [Test]
        public void Case19()
        {
            var input = new GestureRecognizer(); input.Press(P(1)); input.Release(P(1.05, 130, 160)); var drags = input.Read(1.05).Drags;
            Equal(drags.Take(drags.Count - 1).All(d => d.Velocity.X == 0 && d.Velocity.Y == 0), true);
            Near(drags.Last().Velocity.X, 600); Near(drags.Last().Velocity.Y, -800);
        }

        // 元テスト: 長いドラッグは0.1秒前より前の最後の記録を使い、補間しない
        [Test]
        public void Case20()
        {
            var input = new GestureRecognizer(); input.Press(P(0, 0, 0)); input.Move(P(0.5, 10, 20)); input.Move(P(0.85, 40, 50)); input.Read(0.85);
            input.Move(P(0.95, 80, 90)); input.Release(P(1, 100, 20)); var velocity = input.Read(1).Drags.Last().Velocity;
            Near(velocity.X, 60 / 0.15); Near(velocity.Y, -30 / 0.15);
        }

        // 元テスト: 境界ちょうどの記録を使う
        [Test]
        public void Case21()
        {
            var input = new GestureRecognizer(); input.Press(P(0, 0, 0)); input.Move(P(0.9, 40, 50)); input.Move(P(0.95, 80, 90)); input.Release(P(1, 100, 20));
            Near(input.Read(1).Drags.Last().Velocity.X, 600);
        }

        // 元テスト: 同位置の記録と離すまでの静止時間も含める
        [Test]
        public void Case22()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.1, 200)); input.Move(P(0.85, 200)); input.Release(P(1, 200));
            Equal(input.Read(1).Drags.Last().Velocity, new Point(0, 0));
        }

        // 元テスト: cancelled の end と経過時間ゼロの end は速度ゼロ
        [Test]
        public void Case23()
        {
            var input = new GestureRecognizer(); input.Press(P(0)); input.Move(P(0.01, 200)); input.Cancel(1);
            Match(input.Read(1).Drags.Last(), new { Cancelled = true, Velocity = new Point(0, 0) });
            input.Press(P(2)); input.Release(P(2, 200)); Equal(input.Read(2).Drags.Last().Velocity, new Point(0, 0));
        }

    }
}
