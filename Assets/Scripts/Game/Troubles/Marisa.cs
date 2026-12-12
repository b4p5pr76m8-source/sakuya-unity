#nullable enable
using System;
namespace Sakuya.Game
{
    public static class Marisa
    {
        public static GameState SpawnMarisa(GameState state)
        {
            if (state.Screen != Screen.Play) return state;
            var next = state.Clone(); next.NextTroubleId += Config.One;
            next.Troubles.Add(new MarisaTrouble { Id = $"marisa-{next.NextTroubleId}", SpawnedAt = state.WorldTime,
                Status = TroubleStatus.Warning, WarningRemaining = Config.MarisaWarning, X = Config.Marisa.StartX, Y = Config.Marisa.StartY });
            return next;
        }
        public static GameState UpdateMarisa(GameState state, double dtWorld)
        {
            if (state.Screen != Screen.Play || state.Mode == TimeMode.Stopped) return state;
            var next = state.Clone();
            foreach (var t in next.Troubles)
            {
                if (!(t is MarisaTrouble m) || (m.Status != TroubleStatus.Warning && m.Status != TroubleStatus.Active)) continue;
                double elapsed = Math.Max(Config.Zero, dtWorld);
                if (m.Status == TroubleStatus.Warning)
                {
                    elapsed = Math.Max(Config.Zero, elapsed - m.WarningRemaining);
                    m.WarningRemaining = Math.Max(Config.Zero, m.WarningRemaining - Math.Max(Config.Zero, dtWorld));
                    if (m.WarningRemaining > Config.Zero) continue;
                    m.Status = TroubleStatus.Active;
                }
                m.FlightElapsed += Math.Min(elapsed, TimeToImpact(m));
                m.X = Math.Min(Config.Marisa.EscapeX, Config.Marisa.StartX + m.FlightElapsed * Config.MarisaSpeed);
                m.Y = Config.Marisa.StartY + (Config.Marisa.EndY - Config.Marisa.StartY) * (m.X - Config.Marisa.StartX) / (Config.Marisa.EndX - Config.Marisa.StartX)
                    + Config.Marisa.Amplitude * JsMath.Sin(Config.FullCircle * m.FlightElapsed / Config.Marisa.Period);
                if (m.X >= Config.Marisa.EscapeX)
                { m.Status = TroubleStatus.Failed; next.ShockRemaining = Config.Remilia.ShockTime; next.Mood = Math.Max(Config.Zero, next.Mood - Config.MarisaEscapeMood); }
            }
            return next;
        }

        public static double TimeToImpact(MarisaTrouble t) => t.Status == TroubleStatus.Active
            ? Math.Max(Config.Zero, (Config.Marisa.EscapeX - t.X) / Config.MarisaSpeed) : double.PositiveInfinity;
    }
    public sealed class MarisaTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Marisa;
        public double WarningRemaining { get; set; }
        public double FlightElapsed { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
    }
}
