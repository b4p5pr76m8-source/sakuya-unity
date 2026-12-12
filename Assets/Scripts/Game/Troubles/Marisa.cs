#nullable enable
using System;
namespace Sakuya.Game
{
    public static class Marisa
    {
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
