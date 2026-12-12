#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
namespace Sakuya.Tests
{
    // reference/web/src/game/update.ts のテスト専用接続。Simulation.Step はタスク4。
    // 対象テストの有限な夜・既知のトラブル型に限定する。製品APIからは参照しない。
    internal static class WebUpdateHarness
    {
        public static GameState Update(GameState state, GestureFrame input, double dtReal)
        {
            Assert.That(double.IsNaN(dtReal) || double.IsInfinity(dtReal), Is.False);
            Assert.That(state.WorldTime, Is.InRange(0d, Config.NightDuration));
            Assert.That(state.Troubles.All(t => t is DishTrouble || t is SunTrouble || t is MarisaTrouble || t is ChandelierTrouble), Is.True);
            if (state.Screen != Screen.Play) return state;
            if (state.Mood == 0) return Scoring.FinishNight(state);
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
            double targetTime = next.WorldTime;
            next.WorldTime = state.WorldTime;
            next = Schedule.AdvanceSchedule(next, targetTime, AdvanceWorld);
            if (next.Screen != Screen.Play) return next;
            next = Scoring.FinishNight(next);
            if (next.Screen != Screen.Play) return next;
            if (state.Mode == TimeMode.Stopped && state.StopElapsed >= Config.CutinTime) next = Stroke.DrawStrokeInput(next, input.Drags);
            return Scoring.FinishNight(next);
        }
        private static GameState AdvanceWorld(GameState state, double dtWorld)
        {
            var next = state.Clone(); next.WorldTime += dtWorld;
            next = Scoring.ScoreResolved(next, Dish.UpdateDishes(next, dtWorld));
            if (next.Mood == 0) return Scoring.FinishNight(next);
            next = Reimu.UpdateReimu(Chandelier.UpdateChandelier(next, dtWorld), dtWorld);
            if (next.Mood == 0) return Scoring.FinishNight(next);
            next = Marisa.UpdateMarisa(next, dtWorld);
            if (next.Mood == 0) return Scoring.FinishNight(next);
            next = Sun.UpdateSuns(next, dtWorld);
            return next.Mood == 0 ? Scoring.FinishNight(next) : next;
        }
    }
}
