#nullable enable
using System;
using System.Linq;
namespace Sakuya.Game
{
    public static class Sun
    {
        public static double TimeToImpact(SunTrouble t) => t.Status == TroubleStatus.Active
            ? (Config.One - t.Progress) * Config.SunOpenTime : double.PositiveInfinity;
        public static GameState SpawnSun(GameState state)
        {
            if (state.Screen != Screen.Play || state.Troubles.OfType<SunTrouble>().Any(t => t.Status == TroubleStatus.Warning || t.Status == TroubleStatus.Active)) return state;
            var next = state.Clone(); next.NextTroubleId += Config.One;
            next.Troubles.Add(new SunTrouble { Id = $"sun-{next.NextTroubleId}", SpawnedAt = state.WorldTime,
                Status = TroubleStatus.Warning, WarningRemaining = Config.SunWarning });
            return next;
        }
        public static GameState UpdateSuns(GameState state, double dtWorld)
        {
            if (state.Screen != Screen.Play) return state;
            dtWorld = state.Mode == TimeMode.Stopped ? Config.Zero : Math.Max(Config.Zero, dtWorld);
            var next = state.Clone();
            foreach (var t in next.Troubles.OfType<SunTrouble>())
            {
                double openTime = dtWorld;
                if (t.Status == TroubleStatus.Warning)
                {
                    openTime = Math.Max(Config.Zero, dtWorld - t.WarningRemaining);
                    t.WarningRemaining = Math.Max(Config.Zero, t.WarningRemaining - dtWorld);
                    if (t.WarningRemaining == Config.Zero) t.Status = TroubleStatus.Active;
                }
                if (t.Status != TroubleStatus.Active) continue;
                t.Progress = Math.Min(Config.One, t.Progress + openTime / Config.SunOpenTime);
                if (t.Progress == Config.One)
                {
                    t.Status = TroubleStatus.Failed; next.ShockRemaining = Config.Remilia.ShockTime; t.MistressJumped = true;
                    next.AyaExit = new AyaExit { Kind = AyaExitKind.Failed, Remaining = Config.SunDraw.FlashTime + Config.SunDraw.FadeTime };
                    next.Mood = Math.Max(Config.Zero, next.Mood - Config.SunFailMood);
                }
            }
            return next;
        }
    }
    public sealed class SunTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Sun;
        public double WarningRemaining { get; set; }
        public double Progress { get; set; }
        // 失敗時の記録（ブラウザ版との互換性のため維持）。
        public bool MistressJumped { get; set; }
    }
}
