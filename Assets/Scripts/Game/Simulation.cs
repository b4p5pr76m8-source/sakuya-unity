#nullable enable
using System;
using System.Linq;
namespace Sakuya.Game
{
    // reference/web/src/game/update.ts の1ステップ更新。
    public static class Simulation
    {
        public static GameState Step(GameState state, GestureFrame input, double dtReal)
        {
            if (state.Screen != Screen.Play) return state;
            if (state.Mood == Config.Zero) return Scoring.FinishNight(state);
            dtReal = Math.Max(Config.Zero, dtReal);
            state = state.Clone();
            state.ShockRemaining = Math.Max(Config.Zero, state.ShockRemaining - dtReal);
            state.HappyRemaining = Math.Max(Config.Zero, state.HappyRemaining - dtReal);
            if (state.AyaExit != null)
            { if (state.AyaExit.Remaining <= dtReal) state.AyaExit = null; else state.AyaExit.Remaining -= dtReal; }
            double messageRemaining = Math.Max(Config.Zero, state.ScoreMessageRemaining - dtReal);
            var winding = Wind.WindInput(state, input, dtReal);
            var next = winding.State;
            next.ScoreMessageRemaining = messageRemaining; next.ScoreMessage = messageRemaining == Config.Zero ? null : state.ScoreMessage;
            int taps = input.Taps.Count(p => ViewMath.Distance(p, new Point(Config.Layout.Clock.X, Config.Layout.Clock.Y)) <= Config.Layout.Clock.Radius) + winding.Taps;
            next = TimeControl.UpdateTime(next, new ClockInput(taps), dtReal);
            double targetTime = next.WorldTime;
            next.WorldTime = state.WorldTime;
            next = Schedule.AdvanceSchedule(next, targetTime, AdvanceWorld);
            if (next.Screen != Screen.Play) return next;
            next = Scoring.FinishNight(next);
            if (next.Screen != Screen.Play) return next;
            // カットイン終了をまたぐステップの入力も、受付前の入力として捨てる。
            if (state.Mode == TimeMode.Stopped && state.StopElapsed >= Config.CutinTime) next = Stroke.DrawStrokeInput(next, input.Drags);
            return Scoring.FinishNight(next);
        }
        private static GameState AdvanceWorld(GameState state, double dtWorld)
        {
            var next = state.Clone(); next.WorldTime += dtWorld;
            next = Scoring.ScoreResolved(next, Dish.UpdateDishes(next, dtWorld));
            if (next.Mood == Config.Zero) return Scoring.FinishNight(next);
            next = Reimu.UpdateReimu(Chandelier.UpdateChandelier(next, dtWorld), dtWorld);
            if (next.Mood == Config.Zero) return Scoring.FinishNight(next);
            next = Marisa.UpdateMarisa(next, dtWorld);
            if (next.Mood == Config.Zero) return Scoring.FinishNight(next);
            next = Sun.UpdateSuns(next, dtWorld);
            return next.Mood == Config.Zero ? Scoring.FinishNight(next) : next;
        }
    }
}
