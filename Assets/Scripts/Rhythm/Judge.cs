#nullable enable
using System;

namespace Sakuya.Rhythm
{
    public enum Judgement { Perfect, Good, Miss }

    public static class Judge
    {
        public static Judgement? Of(double deltaSeconds)
        {
            double delta = Math.Abs(deltaSeconds);
            if (delta <= RhythmConfig.PerfectWindow) return Judgement.Perfect;
            if (delta <= RhythmConfig.GoodWindow) return Judgement.Good;
            if (delta <= RhythmConfig.MissWindow) return Judgement.Miss;
            return null;
        }
    }
}
