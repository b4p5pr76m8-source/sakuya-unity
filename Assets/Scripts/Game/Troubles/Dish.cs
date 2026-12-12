#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Game
{
    public enum PlateStatus { Flying, Saved, Broken }
    public enum DishSource { Fairy, Meiling }

    // dish.ts の状態型のみ。出現・更新処理は後続の移植で実装する。
    public sealed class Plate
    {
        public string Id { get; set; } = string.Empty;
        public double X { get; set; }
        public double Y { get; set; }
        public double Vx { get; set; }
        public double Vy { get; set; }
        public Point? CaptureFrom { get; set; }
        public PlateStatus Status { get; set; }
        public int? Slot { get; set; }
        public double StoredFor { get; set; }
        public Plate Clone() => (Plate)MemberwiseClone();
    }

    public sealed class DishTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Dish;
        public DishSource Source { get; set; }
        public int? MaidIndex { get; set; }
        public double SinceTrip { get; set; }
        public double WarningRemaining { get; set; }
        public double OriginX { get; set; }
        public List<Plate> Plates { get; set; } = new List<Plate>();
        public override TroubleBase Clone()
        {
            var next = (DishTrouble)MemberwiseClone();
            next.Plates = Plates.Select(plate => plate.Clone()).ToList();
            return next;
        }
    }
}
