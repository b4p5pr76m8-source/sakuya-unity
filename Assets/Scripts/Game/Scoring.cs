#nullable enable
using System;
using System.Globalization;
using System.Linq;
namespace Sakuya.Game
{
    // reference/web/src/game/scoring.ts。
    public static class Scoring
    {
        public static GameState FinishNight(GameState state)
        {
            if (state.Screen != Screen.Play) return state;
            bool dawn = state.WorldTime >= Config.NightDuration;
            if (state.Mood > Config.Zero && !dawn) return state;
            var next = SettleStop(state).Clone();
            next.Screen = Screen.Result;
            next.Result = next.Mood == Config.Zero ? GameResult.Failure : GameResult.Success;
            next.WorldTime = Math.Min(Config.NightDuration, next.WorldTime);
            next.Stroke.Clear(); next.StrokePressId = null; next.Dash = null;
            if (dawn) next.Troubles.RemoveAll(t => t.Status == TroubleStatus.Active);
            return next;
        }
        public static string? GetHint(GameState state)
        {
            if (state.Screen != Screen.Play) return null;
            if (state.Mode == TimeMode.Stopped) return "指でなぞって、一筆で片付けよう";
            if (state.WorldTime < Config.WindHintDuration) return "時計をくるくる回してゼンマイを巻こう";
            var first = state.Troubles.FirstOrDefault(t => t.Kind == TroubleKind.Dish && t.SpawnedAt == Config.TroubleSchedule[Config.Zero].Time);
            return !state.HasStopped && first != null && (first.Status == TroubleStatus.Warning || first.Status == TroubleStatus.Active)
                ? "時計をタップで時間を止める" : null;
        }

        public static Judge JudgeImpact(double impact) => impact < Config.PerfectThreshold ? Judge.Perfect
            : impact < Config.ShoshaThreshold ? Judge.Shosha : Judge.Normal;
        public static GameState BeginStop(GameState state)
        {
            var next = state.Clone();
            next.Stroke.Clear(); next.StrokePressId = null; next.StrokeBlocked = false; next.BarrierHit = null;
            next.Dash = null; next.StopElapsed = Config.Zero; next.HasStopped = true;
            next.StopSession = new StopSession { StartedAtWorldTime = state.WorldTime };
            foreach (var t in state.Troubles.Where(t => t.Status == TroubleStatus.Active))
                next.StopSession.TimeToImpacts[t.Id] = t switch {
                    DishTrouble dish => Dish.TimeToImpact(dish),
                    SunTrouble sun => Sun.TimeToImpact(sun),
                    MarisaTrouble marisa => Marisa.TimeToImpact(marisa),
                    ChandelierTrouble chandelier => Chandelier.TimeToImpact(chandelier),
                    _ => double.PositiveInfinity };
            return next;
        }
        public static GameState SettleStop(GameState state)
        {
            var session = state.StopSession;
            if (session == null) return state;
            var next = state.Clone();
            int n = session.Resolved.Count;
            double multiplier = Config.One + Config.ComboIncrement * Math.Max(Config.Zero, n - Config.One);
            next.StopSession = null; next.Score += session.Points * multiplier;
            if (n > Config.One)
            {
                next.Log.ComboCount += Config.One; next.HappyRemaining = Config.Remilia.HappyTime;
                next.ScoreMessage = "まとめて片付け ×" + multiplier.ToString(CultureInfo.InvariantCulture);
                next.ScoreMessageRemaining = Config.ScoreMessageTime;
            }
            return next;
        }
        public static GameState ScoreResolved(GameState before, GameState after)
        {
            var next = after;
            foreach (var t in after.Troubles)
            {
                if (t.Status != TroubleStatus.Resolved || before.Troubles.FirstOrDefault(old => old.Id == t.Id)?.Status == TroubleStatus.Resolved) continue;
                next = next.Clone();
                if (t.Kind == TroubleKind.Sun) next.AyaExit = new AyaExit { Kind = AyaExitKind.Resolved, Remaining = Config.SunDraw.FadeTime };
                var session = next.Mode == TimeMode.Stopped ? next.StopSession : null;
                var judge = session == null ? Judge.Normal : JudgeImpact(session.TimeToImpacts.TryGetValue(t.Id, out var impact) ? impact : double.PositiveInfinity);
                double basePoints = t switch {
                    DishTrouble dish => dish.Source == DishSource.Meiling ? Config.MeilingScore : Config.TroubleScores.Dish,
                    SunTrouble _ => Config.TroubleScores.Sun,
                    MarisaTrouble _ => Config.TroubleScores.Marisa,
                    _ => Config.TroubleScores.Chandelier };
                double points = basePoints * (judge == Judge.Perfect ? Config.JudgeMultipliers.Perfect : judge == Judge.Shosha ? Config.JudgeMultipliers.Shosha : Config.JudgeMultipliers.Normal);
                next.Log.Judges[judge] += Config.One;
                next.ScoreMessage = judge == Judge.Perfect ? "完璧" : judge == Judge.Shosha ? "瀟洒" : "まあまあ";
                next.ScoreMessageRemaining = Config.ScoreMessageTime;
                if (session == null) next.Score += points;
                else { session.Points += points; session.Resolved.Add(new ResolvedTrouble { TroubleId = t.Id, Judge = judge }); }
            }
            return next;
        }
    }
}
