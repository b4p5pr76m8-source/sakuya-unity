#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal static class NightAchievementStore
    {
        public static NightAchievement Load(string nightId) =>
            (NightAchievement)PlayerPrefs.GetInt(RhythmUnityConfig.AchievementKeyPrefix+nightId,0);
        public static AchievementMerge Record(string nightId, NightAchievement earned)
        {
            AchievementMerge merged = RhythmAchievements.Merge(Load(nightId),earned);
            PlayerPrefs.SetInt(RhythmUnityConfig.AchievementKeyPrefix+nightId,(int)merged.Combined);
            PlayerPrefs.Save();
            return merged;
        }
    }
}
