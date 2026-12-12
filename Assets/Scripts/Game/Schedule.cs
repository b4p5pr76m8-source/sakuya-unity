#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Schedule
    {
        public static GameState AdvanceSchedule(GameState state, double targetTime, Func<GameState, double, GameState> advance)
        {
            double previousTime = state.WorldTime;
            var next = state;
            foreach (var e in Config.TroubleSchedule)
            {
                if (e.Time <= previousTime || e.Time > targetTime) continue;
                next = advance(next, e.Time - next.WorldTime);
                if (next.Screen != Screen.Play) return next;
                next = next.Clone(); next.WorldTime = e.Time;
                if (e.Kind == "dish") next = Dish.SpawnDish(next, e.Count!.Value, e.MaidIndex);
                else if (e.Kind == "sun") next = Sun.SpawnSun(next);
                else if (e.Kind == "reimu") next = Reimu.SpawnReimu(next);
                else switch (next.VisitorOrder[e.VisitorIndex!.Value])
                {
                    case Visitor.Meiling: next = Dish.SpawnMeiling(next); break;
                    case Visitor.Marisa: next = Marisa.SpawnMarisa(next); break;
                    case Visitor.Flandre: next = Chandelier.SpawnChandelier(next); break;
                }
            }
            return advance(next, Math.Max(Config.Zero, targetTime - next.WorldTime));
        }
    }
}
