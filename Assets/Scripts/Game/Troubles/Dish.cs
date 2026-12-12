#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Game
{
    public enum PlateStatus { Flying, Saved, Broken }
    public enum DishSource { Fairy, Meiling }

    // dish.ts の状態型。
    public static class Dish
    {
        public static GameState SpawnDish(GameState state, int count, int? maidIndex = Config.Zero, DishSource source = DishSource.Fairy, double? originX = null)
        {
            if (state.Screen != Screen.Play) return state;
            var next = state.Clone(); next.NextTroubleId += Config.One;
            if (source == DishSource.Fairy) maidIndex = Maids.SelectSpillingMaid(next, maidIndex ?? Config.Zero);
            double x = source == DishSource.Fairy ? next.Maids[maidIndex!.Value].X : originX ?? Config.Meiling.StartX;
            double spread = source == DishSource.Meiling ? Config.MeilingSpreadX : Config.DishSpreadX;
            double minSpeed = source == DishSource.Meiling ? Config.MeilingSpeedUpMin : Config.DishUpMin;
            double maxSpeed = source == DishSource.Meiling ? Config.MeilingSpeedUpMax : Config.DishUpMax;
            double y = source == DishSource.Meiling ? Config.Meiling.DishY : next.Maids[maidIndex ?? Config.Zero].Y;
            double maxUpSpeed = Math.Sqrt((Config.One + Config.One) * Config.Gravity * Math.Max(Config.Zero, y - Config.DishApexMinY));
            var t = new DishTrouble { Id = $"dish-{next.NextTroubleId}", Source = source, MaidIndex = maidIndex,
                SpawnedAt = state.WorldTime, Status = TroubleStatus.Warning, OriginX = x,
                WarningRemaining = source == DishSource.Meiling ? Config.MeilingWalkTime : Config.DishWarning };
            for (int i = Config.Zero; i < count; i += Config.One)
                t.Plates.Add(new Plate { Id = $"{t.Id}-{i}", X = x, Y = y,
                    Vx = -spread + (Config.One + Config.One) * spread * (i + Config.Half) / count + (SeededRandom.Next(next) * (Config.One + Config.One) - Config.One) * Config.DishSpreadJitter,
                    Vy = -Math.Min(maxUpSpeed, minSpeed + SeededRandom.Next(next) * (maxSpeed - minSpeed)), Status = PlateStatus.Flying });
            next.Troubles.Add(t); return next;
        }
        public static GameState SpawnMeiling(GameState state)
        {
            if (state.Screen != Screen.Play) return state;
            var next = state.Clone();
            double x = Config.Meiling.MinX + SeededRandom.Next(next) * (Config.Meiling.MaxX - Config.Meiling.MinX);
            return SpawnDish(next, Config.MeilingDishes, null, DishSource.Meiling, x);
        }
        public static double MeilingX(DishTrouble trouble) => trouble.Status == TroubleStatus.Warning
            ? trouble.OriginX + (Config.Meiling.StartX - trouble.OriginX) * trouble.WarningRemaining / Config.MeilingWalkTime
            : trouble.OriginX;

        public static double PlateTimeToImpact(Plate p)
        {
            double distance = Config.Layout.FloorY - p.Y;
            if (distance <= Config.Zero) return Config.Zero;
            double root = Math.Sqrt(p.Vy * p.Vy + (Config.One + Config.One) * Config.Gravity * distance);
            return p.Vy >= Config.Zero ? (Config.One + Config.One) * distance / (root + p.Vy) : (root - p.Vy) / Config.Gravity;
        }
        public static double TimeToImpact(DishTrouble t) => t.Status != TroubleStatus.Active ? double.PositiveInfinity
            : t.Plates.Where(p => p.Status == PlateStatus.Flying).Select(PlateTimeToImpact).DefaultIfEmpty(double.PositiveInfinity).Min();
        private static void Finish(DishTrouble t)
        {
            if (t.Status == TroubleStatus.Active && !t.Plates.Any(p => p.Status == PlateStatus.Flying))
                t.Status = t.Plates.Any(p => p.Status == PlateStatus.Saved) ? TroubleStatus.Resolved : TroubleStatus.Failed;
        }
        private static void Reflect(Plate p, double elapsed)
        {
            double x = p.X + p.Vx * elapsed, min = Config.DishRadius, max = Config.VirtualWidth - Config.DishRadius;
            while (x < min || x > max)
            {
                if (x < min) { x = min + (min - x); p.Vx = Math.Abs(p.Vx); }
                if (x > max) { x = max - (x - max); p.Vx = -Math.Abs(p.Vx); }
            }
            p.X = x;
        }
        public static GameState UpdateDishes(GameState state, double dtWorld)
        {
            if (state.Screen != Screen.Play) return state;
            dtWorld = state.Mode == TimeMode.Stopped ? Config.Zero : Math.Max(Config.Zero, dtWorld);
            var next = state.Clone();
            if (dtWorld > Config.Zero) Maids.AdvanceMaids(next, dtWorld);
            foreach (var t in next.Troubles.OfType<DishTrouble>())
            {
                double flightTime = dtWorld;
                if (t.Status == TroubleStatus.Warning)
                {
                    flightTime = Math.Max(Config.Zero, dtWorld - t.WarningRemaining);
                    t.WarningRemaining = Math.Max(Config.Zero, t.WarningRemaining - dtWorld);
                    if (t.WarningRemaining == Config.Zero) t.Status = TroubleStatus.Active;
                }
                if (t.Status != TroubleStatus.Warning) t.SinceTrip += flightTime;
                foreach (var p in t.Plates)
                {
                    if (p.Status == PlateStatus.Saved && p.Slot != null)
                    { p.StoredFor += dtWorld; if (p.StoredFor >= Config.DishStorageTime) p.Slot = null; }
                    if (t.Status != TroubleStatus.Active || p.Status != PlateStatus.Flying || next.Mode == TimeMode.Stopped || flightTime <= Config.Zero) continue;
                    double impact = PlateTimeToImpact(p), elapsed = Math.Min(flightTime, impact);
                    p.Y += p.Vy * elapsed + Config.Half * Config.Gravity * elapsed * elapsed;
                    p.Vy += Config.Gravity * elapsed; Reflect(p, elapsed);
                    if (impact <= flightTime)
                    {
                        p.Y = Config.Layout.FloorY; p.Status = PlateStatus.Broken; next.Log.BrokenDishes += Config.One;
                        next.ShockRemaining = Config.Remilia.ShockTime; next.Mood = Math.Max(Config.Zero, next.Mood - Config.DishBreakMood);
                    }
                }
                Finish(t);
            }
            return next;
        }
    }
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
