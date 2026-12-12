#nullable enable
namespace Sakuya.Game
{
    public sealed class MarisaTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Marisa;
        public double WarningRemaining { get; set; }
        public double FlightElapsed { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
    }
}
