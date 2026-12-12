#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
namespace Sakuya.Tests
{
    // time/stroke の元テストが通る update.ts の接続順。
    // この82件は最初の予定イベントより前で、皿と日光以外の出現もない。
    // 未移植の schedule / night / visitors を仮実装した製品APIにはしない。
    internal static class WebUpdateHarness
    {
        public static GameState Update(GameState state, GestureFrame input, double dtReal)
        {
            Assert.That(state.WorldTime + Math.Max(0, dtReal) * Config.NormalScale, Is.LessThan(Config.TroubleSchedule[0].Time), "テスト用接続は最初の予定出現前に限定する");
            Assert.That(state.Troubles.All(t => t is DishTrouble || t is SunTrouble), Is.True);
            if (state.Screen != Screen.Play) return state;
            dtReal = Math.Max(0, dtReal);
            state = state.Clone();
            state.ShockRemaining = Math.Max(0, state.ShockRemaining - dtReal);
            state.HappyRemaining = Math.Max(0, state.HappyRemaining - dtReal);
            if (state.AyaExit != null)
            { if (state.AyaExit.Remaining <= dtReal) state.AyaExit = null; else state.AyaExit.Remaining -= dtReal; }
            double messageRemaining = Math.Max(0, state.ScoreMessageRemaining - dtReal);
            var winding = Wind.WindInput(state, input, dtReal);
            var next = winding.State;
            next.ScoreMessageRemaining = messageRemaining; next.ScoreMessage = messageRemaining == 0 ? null : state.ScoreMessage;
            int taps = input.Taps.Count(p => ViewMath.Distance(p, new Point(Config.Layout.Clock.X, Config.Layout.Clock.Y)) <= Config.Layout.Clock.Radius) + winding.Taps;
            next = TimeControl.UpdateTime(next, new ClockInput(taps), dtReal);
            double dtWorld = next.WorldTime - state.WorldTime;
            // advanceSchedule は差分が0でも advanceWorld を一度呼ぶ。
            next = Scoring.ScoreResolved(next, Dish.UpdateDishes(next, dtWorld));
            next = Sun.UpdateSuns(next, dtWorld);
            if (state.Mode == TimeMode.Stopped && state.StopElapsed >= Config.CutinTime) next = Stroke.DrawStrokeInput(next, input.Drags);
            return next;
        }
    }
}
