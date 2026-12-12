#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Chandelier
    {
        public static GameState SpawnChandelier(GameState state)
        {
            if (state.Screen != Screen.Play || state.Troubles.Exists(t => t is ChandelierTrouble c
                && (c.Status == TroubleStatus.Warning || c.Status == TroubleStatus.Active || c.RehangRemaining > Config.Zero))) return state;
            var next = state.Clone(); next.NextTroubleId += Config.One;
            next.Troubles.Add(new ChandelierTrouble { Id = $"chandelier-{next.NextTroubleId}", SpawnedAt = state.WorldTime,
                Status = TroubleStatus.Warning, WarningRemaining = Config.FlanWarning, X = Config.Chandelier.X, Y = Config.Chandelier.Y });
            return next;
        }
        public static GameState UpdateChandelier(GameState state, double dtWorld)
        {
            if (state.Screen != Screen.Play || state.Mode == TimeMode.Stopped) return state;
            var next = state.Clone();
            foreach (var t in next.Troubles)
            {
                if (!(t is ChandelierTrouble c)) continue;
                double elapsed = Math.Max(Config.Zero, dtWorld);
                if (c.Status == TroubleStatus.Warning)
                {
                    elapsed = Math.Max(Config.Zero, elapsed - c.WarningRemaining);
                    c.WarningRemaining = Math.Max(Config.Zero, c.WarningRemaining - dtWorld);
                    if (c.WarningRemaining > Config.Zero) continue;
                    c.Status = TroubleStatus.Active;
                }
                c.FlightElapsed += elapsed;
                if (c.Status == TroubleStatus.Active)
                {
                    double impact = TimeToImpact(c), fall = Math.Min(elapsed, impact);
                    c.Y += c.Vy * fall + Config.Half * Config.ChandelierGravity * fall * fall;
                    c.Vy += Config.ChandelierGravity * fall;
                    if (elapsed >= impact)
                    {
                        c.Status = TroubleStatus.Failed; c.Y = Config.Chandelier.FailY; next.ShockRemaining = Config.Remilia.ShockTime;
                        c.RehangRemaining = Config.ChandelierRehangTime; next.Mood = Math.Max(Config.Zero, next.Mood - Config.ChandelierFailMood);
                        elapsed -= fall;
                    }
                    else elapsed = Config.Zero;
                }
                if (c.Status == TroubleStatus.Failed) c.RehangRemaining = Math.Max(Config.Zero, c.RehangRemaining - elapsed);
            }
            return next;
        }

        public static double TimeToImpact(ChandelierTrouble t) => t.Status != TroubleStatus.Active ? double.PositiveInfinity
            : Math.Max(Config.Zero, (Math.Sqrt(t.Vy * t.Vy + (Config.One + Config.One) * Config.ChandelierGravity * Math.Max(Config.Zero, Config.Chandelier.FailY - t.Y)) - t.Vy) / Config.ChandelierGravity);
        public static double LoopDegrees(IReadOnlyList<Point> points, Point center)
        {
            double? previous = null;
            double total = Config.Zero;
            foreach (var p in points)
            {
                if (ViewMath.Distance(p, center) <= Config.Chandelier.DeadRadius) continue;
                double angle = JsMath.Atan2(p.Y - center.Y, p.X - center.X) / Config.FullCircle * Config.DegreesPerTurn;
                if (previous != null)
                {
                    double delta = angle - previous.Value;
                    if (delta > Config.HalfTurnDegrees) delta -= Config.DegreesPerTurn;
                    if (delta < -Config.HalfTurnDegrees) delta += Config.DegreesPerTurn;
                    total += delta;
                }
                previous = angle;
            }
            return Math.Abs(total);
        }
    }
    public sealed class ChandelierTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Chandelier;
        public double WarningRemaining { get; set; }
        public double FlightElapsed { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Vy { get; set; }
        public double RehangRemaining { get; set; }
    }
}
