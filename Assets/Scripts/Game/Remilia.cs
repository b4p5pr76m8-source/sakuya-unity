#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Remilia
    {
        public static string RemiliaExpression(GameState state)
        {
            if (state.ShockRemaining > Config.Zero) return "shock";
            if (state.EatRemaining > Config.Zero)
            {
                double bite = Math.Floor((Config.RemiliaEatTime - state.EatRemaining) / Config.Remilia.EatInterval);
                return bite % (Config.One + Config.One) == Config.Zero ? "eat" : "idle";
            }
            if (state.HappyRemaining > Config.Zero) return "happy";
            return state.Mood < Config.Remilia.GrumpyMood ? "grumpy" : "idle";
        }
        public static double RemiliaJump(GameState state)
        {
            double elapsed = Config.Remilia.ShockTime - state.ShockRemaining;
            return state.ShockRemaining > Config.Zero && elapsed < Config.Remilia.JumpTime
                ? JsMath.Sin(elapsed / Config.Remilia.JumpTime * Config.FullCircle * Config.Half) * Config.Remilia.JumpHeight : Config.Zero;
        }
    }
}
