#nullable enable
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;
namespace Sakuya.Tests
{
    public sealed class SunTests
    {
        private static GameState Playing() { var s = GameState.CreateState(); s.Screen = Screen.Play; return s; }
        private static SunTrouble S(GameState s) => s.Troubles.OfType<SunTrouble>().First();
        private static GameState Active() => Sun.UpdateSuns(Sun.SpawnSun(Playing()), SunWarning);
        private static GameState Stopped() { var s = Active(); s.Mode = TimeMode.Stopped; return s; }
        // 元テスト: 前兆中はprogressが進まず、前兆終了時は0、境界の余り時間だけ開く
        [Test]
        public void WarningBoundary()
        {
            var state = Sun.SpawnSun(Playing());
            Match(S(Sun.UpdateSuns(state, SunWarning / 2)), new { Status = TroubleStatus.Warning, Progress = 0d });
            Match(S(Sun.UpdateSuns(state, SunWarning)), new { Status = TroubleStatus.Active, Progress = 0d });
            Near(S(Sun.UpdateSuns(state, SunWarning + 0.3)).Progress, 0.3 / SunOpenTime); Equal(S(state).WarningRemaining, SunWarning);
        }
        // 元テスト: progressがdtWorld / SUN_OPEN_TIMEで進み、元の状態を変更しない
        [Test]
        public void Progress()
        {
            var state = Active(); var next = Sun.UpdateSuns(state, 0.6); Near(S(next).Progress, 0.6 / SunOpenTime);
            Equal(S(state).Progress, 0d); Near(S(Sun.UpdateSuns(next, 0.3)).Progress, 0.9 / SunOpenTime);
        }
        // 元テスト: 停止中は前兆もprogressも進まない
        [Test]
        public void Stop()
        {
            var warning = Sun.SpawnSun(Playing()); warning.Mode = TimeMode.Stopped;
            foreach (var state in new[] { Stopped(), warning }) DeepEqual(S(Sun.UpdateSuns(state, 10)), S(state));
        }
        // 元テスト: 1に達するとfailed、mood -25、飛び上がる状態を持ち、再度減らない
        [Test]
        public void Fail()
        {
            var state = Active(); var next = Sun.UpdateSuns(state, SunOpenTime);
            Match(S(next), new { Status = TroubleStatus.Failed, Progress = 1d, MistressJumped = true });
            Equal(next.Mood, MoodStart - SunFailMood); Equal(Sun.UpdateSuns(next, 10).Mood, next.Mood);
            state.Mood = 1; Equal(Sun.UpdateSuns(state, SunOpenTime * 2).Mood, 0d);
        }
        // 元テスト: timeToImpactは残りworld秒。進行中以外は皿に合わせてInfinity
        [Test]
        public void Impact()
        {
            var state = Sun.UpdateSuns(Active(), 0.6); Near(Sun.TimeToImpact(S(state)), (1 - S(state).Progress) * SunOpenTime);
            Equal(Sun.TimeToImpact(S(Sun.SpawnSun(Playing()))), double.PositiveInfinity);
            Equal(Sun.TimeToImpact(S(Sun.UpdateSuns(state, SunOpenTime))), double.PositiveInfinity);
            var t = S(Active()); t.Status = TroubleStatus.Resolved; Equal(Sun.TimeToImpact(t), double.PositiveInfinity);
        }
        // 元テスト: warning/active中は2つ目を出さず、終了後は出せる
        [Test]
        public void Duplicate()
        {
            foreach (var state in new[] { Sun.SpawnSun(Playing()), Active() }) Assert.That(Sun.SpawnSun(state), Is.SameAs(state));
            var resolved = Active(); S(resolved).Status = TroubleStatus.Resolved;
            foreach (var state in new[] { Sun.UpdateSuns(Active(), SunOpenTime), resolved })
            {
                var next = Sun.SpawnSun(state); Equal(next.Troubles.Count, 2); Assert.That(next.Troubles[1].Id, Is.Not.EqualTo(S(state).Id));
                Equal(next.Troubles[1].Status, TroubleStatus.Warning);
            }
            Assert.That(Sun.SpawnSun(GameState.CreateState()).Troubles, Is.Empty);
        }
        // 元テスト: update経由で通常・停止の時間倍率が適用される
        [Test]
        public void UpdateScale()
        {
            Near(S(WebUpdateHarness.Update(Active(), new GestureFrame(), 0.1)).Progress, 0.1 * NormalScale / SunOpenTime);
            Equal(S(WebUpdateHarness.Update(Stopped(), new GestureFrame(), 0.1)).Progress, 0d);
        }
    }
}
