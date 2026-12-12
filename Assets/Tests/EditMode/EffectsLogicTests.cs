#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using Sakuya.Game;
using Sakuya.Presentation;

namespace Sakuya.Tests
{
    // effects.test.ts 末尾4ケース。採点とPresentationの実時間寿命を同時に確認。
    public sealed class EffectsLogicTests
    {
        private static GameState Play() { var s = GameState.CreateState(); s.Screen = Screen.Play; return s; }
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void OneStrokeCountsEachResolvedTrouble(int count)
        {
            var template = Sun.SpawnSun(Play()).Troubles[0]; var initial = Play(); initial.Mode = TimeMode.Stopped;
            for (int i = 0; i < count; i++)
            { var t = template.Clone(); t.Id = "sun-" + i; t.Status = TroubleStatus.Active; initial.Troubles.Add(t); }
            var state = Scoring.BeginStop(initial); state.Stroke = new List<Point> { new Point(50, 150), new Point(80, 200) };
            var before = Stroke.BeginDash(state); var after = Stroke.AdvanceStroke(before, before.Dash!.Duration);
            Assert.That(after.Log.Judges[Judge.Normal], Is.EqualTo(count));
            var effects=new Effects(); effects.Observe(before,after,new GestureFrame(),before.Dash.Duration);
            Assert.That(effects.Happy,Is.EqualTo(Config.Fx.HappyTime));
            var stopped=after.Clone(); stopped.Mode=TimeMode.Stopped;
            effects.Observe(after,stopped,new GestureFrame(),.6); Assert.That(effects.Happy,Is.EqualTo(.6).Within(1e-9));
            effects.Observe(stopped,stopped,new GestureFrame(),.6); Assert.That(effects.Happy,Is.Zero);
        }
        [Test] public void ThreePlatesInOneTroubleCountAsOneJudge()
        {
            var active = Dish.SpawnDish(Play(), 3); active.Mode = TimeMode.Stopped;
            foreach (var t in active.Troubles) t.Status = TroubleStatus.Active;
            var state = Scoring.BeginStop(active); state.Stroke = new List<Point> { new Point(active.Maids[0].X, active.Maids[0].Y) };
            var before = Stroke.BeginDash(state); var after = Stroke.AdvanceStroke(before, before.Dash!.Duration);
            Assert.That(after.Log.Judges[Judge.Normal], Is.EqualTo(1));
            var effects=new Effects();effects.Observe(before,after,new GestureFrame(),0);Assert.That(effects.Happy,Is.Zero);
        }
    }
}
