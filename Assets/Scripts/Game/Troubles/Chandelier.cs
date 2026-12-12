#nullable enable
namespace Sakuya.Game
{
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
