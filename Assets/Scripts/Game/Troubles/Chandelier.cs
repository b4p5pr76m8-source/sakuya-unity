#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Chandelier
    {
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
