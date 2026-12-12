#nullable enable
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;
namespace Sakuya.Tests
{
    public sealed class ScreensTests
    {
        private static readonly Point Start = new Point(ScreenButtons.Start.X, ScreenButtons.Start.Y);
        private static readonly Point Retry = new Point(ScreenButtons.Retry.X, ScreenButtons.Retry.Y);
        private static readonly Point Title = new Point(ScreenButtons.Title.X, ScreenButtons.Title.Y);
        private static readonly double Ready = 10 + ResultInputDelay;
        private static GestureFrame Tap(Point p) => new GestureFrame { Taps = new[] { p } };
        private static GameState Result() { var s = GameState.CreateState(42); s.Screen = Screen.Result; s.Result = GameResult.Success; s.ResultShownAt = 10; return s; }
        private static GameState Update(GameState s, GestureFrame f, double dt, double now)
            => Screens.UpdateScreens(s, f, dt, now, WebUpdateHarness.Update);
        // 元テスト: タイトルは動かず、はじめるで同じシードの新しい夜を開始する
        [Test]
        public void StartNight()
        {
            var state = GameState.CreateState(42); Assert.That(Update(state, new GestureFrame(), 100, 100), Is.SameAs(state));
            DeepEqual(Update(state, Tap(Start), FixedStep, 100), GameState.CreateState(42, Screen.Play));
        }
        // 元テスト: プレイ終了で表示時刻を記録し、そのフレームのタップを持ち越さない
        [Test]
        public void FinishFrame()
        {
            var state = GameState.CreateState(42); state.Screen = Screen.Play; state.WorldTime = NightDuration;
            Match(Update(state, Tap(Retry), FixedStep, 10), new { Screen = Screen.Result, Result = GameResult.Success, ResultShownAt = 10d });
        }
        // 元テスト: 遅延中はボタンを受け付けず、待機中も集計を変えない
        [TestCase(false), TestCase(true)]
        public void Delay(bool title)
        { var state = Result(); Assert.That(Update(state, Tap(title ? Title : Retry), FixedStep, Ready - 0.001), Is.SameAs(state)); }
        // 元テスト: 遅延の境界からもう一夜でシードを1回だけ進め、全状態を初期化する
        [Test]
        public void RetryBoundary()
        {
            var state = Result(); var original = state.Clone(); uint expectedSeed = unchecked(42u * 1664525u + 1013904223u);
            var next = Update(state, Tap(Retry), FixedStep, Ready); DeepEqual(next, GameState.CreateState(expectedSeed, Screen.Play));
            Assert.That(next.RngSeed, Is.Not.EqualTo(state.RngSeed)); DeepEqual(state, original);
        }
        // 元テスト: 遅延後タイトルへ戻り、はじめるから再開できる
        [Test]
        public void ReturnToTitle()
        {
            var title = Update(Result(), Tap(Title), FixedStep, Ready); DeepEqual(title, GameState.CreateState(42));
            Equal(Update(title, Tap(Start), FixedStep, Ready).Screen, Screen.Play);
        }
        // 元テスト: ボタン外のタップとドラッグ・スワイプ・長押しは無視する
        [TestCase(false), TestCase(true)]
        public void IgnoreOtherInput(bool result)
        {
            var state = result ? Result() : GameState.CreateState(); Assert.That(Update(state, Tap(new Point(0, 0)), FixedStep, Ready), Is.SameAs(state));
            var recognizer = new GestureRecognizer(); var b = state.Screen == Screen.Title ? Start : Retry;
            recognizer.Press(new PointerSample(0, b.X, b.Y)); recognizer.Release(new PointerSample(0.1, b.X + 100, b.Y));
            Assert.That(Update(state, recognizer.Read(0.1), FixedStep, Ready), Is.SameAs(state));
            recognizer.Press(new PointerSample(1, b.X, b.Y)); Assert.That(Update(state, recognizer.Read(2), FixedStep, Ready), Is.SameAs(state));
        }
    }
}
