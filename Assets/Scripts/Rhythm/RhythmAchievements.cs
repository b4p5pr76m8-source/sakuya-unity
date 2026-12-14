#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    [Flags]
    public enum NightAchievement { None = 0, Clear = 1, FullCombo = 2, RankS = 4, TwoTimeStops = 8 }
    public readonly struct AchievementDefinition
    {
        public NightAchievement Flag { get; }
        public string TextKey { get; }
        public AchievementDefinition(NightAchievement flag, string textKey) { Flag = flag; TextKey = textKey; }
    }
    public readonly struct AchievementMerge
    {
        public NightAchievement NewlyEarned { get; }
        public NightAchievement Combined { get; }
        public AchievementMerge(NightAchievement previous, NightAchievement earned)
        { NewlyEarned = earned & ~previous; Combined = previous | earned; }
    }
    public static class RhythmAchievements
    {
        public static IReadOnlyList<AchievementDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            new AchievementDefinition(NightAchievement.Clear,"achievementClear"),
            new AchievementDefinition(NightAchievement.FullCombo,"achievementFullCombo"),
            new AchievementDefinition(NightAchievement.RankS,"achievementRankS"),
            new AchievementDefinition(NightAchievement.TwoTimeStops,"achievementTimeStops")
        });
        public static NightAchievement Evaluate(RhythmSession session)
        {
            if (!session.Finished && !session.Failed) return NightAchievement.None;
            var earned = NightAchievement.None;
            if (session.Finished && !session.Failed)
            {
                earned |= NightAchievement.Clear;
                if (session.MissCount == 0) earned |= NightAchievement.FullCombo;
                if (session.FinalRank == Rank.S) earned |= NightAchievement.RankS;
            }
            if (session.TimeStopCount >= RhythmConfig.AchievementTimeStopCount) earned |= NightAchievement.TwoTimeStops;
            return earned;
        }
        public static AchievementMerge Merge(NightAchievement previous, NightAchievement earned) => new AchievementMerge(previous,earned);
    }
}
