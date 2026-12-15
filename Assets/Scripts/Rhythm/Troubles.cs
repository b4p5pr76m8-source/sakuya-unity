#nullable enable
using System;

namespace Sakuya.Rhythm
{
    public enum TroubleState { Pending, Resolved, Failed, Removed }

    public sealed class Trouble
    {
        public int Id;
        public string Kind = "";
        public double StartTime, CloseTime, BeatSeconds, TargetX, TargetY;
        public TroubleState State;
        public TimeStop? SmallRemoval { get; internal set; }
        public (double x,double y) RemovedPlateAt(double songTime)
        {
            var stop = SmallRemoval;
            if (stop == null) return PlateAt(songTime);
            var from = PlateAt(stop.StartTime);
            var nearest = RhythmConfig.TidyTablePlaces[0];
            double distance = double.PositiveInfinity;
            for (int i = 0; i < RhythmConfig.TidyTablePlaces.Count; i++)
            {
                var p = RhythmConfig.TidyTablePlaces[i];
                double dx = p.x-from.x, dy = p.y-from.y;
                double d = dx*dx+dy*dy;
                if (d < distance) { distance = d; nearest = p; }
            }
            return Motion.Arc(from,nearest,(songTime-stop.EndTime)/RhythmConfig.RemovedPlateTravelSeconds,RhythmConfig.RemovedPlateArc);
        }
        internal double StumbleTime, HoldEndTime, FrostEndTime;
        internal bool IsHolding;

        private static double Progress(double t, double start, double end) =>
            Math.Max(0, Math.Min(1, (t - start) / (end - start)));
        public bool FacesRight => TargetX <= RhythmConfig.ScreenWidth / 2;
        private double Direction => FacesRight ? 1 : -1;
        private double EntryX => FacesRight ? -RhythmConfig.FairyOffscreenMargin :
            RhythmConfig.ScreenWidth + RhythmConfig.FairyOffscreenMargin;
        private double StumbleX => Math.Max(RhythmConfig.FairyStumbleMinX,
            Math.Min(RhythmConfig.FairyStumbleMaxX, TargetX - Direction * RhythmConfig.FairyStumbleOffset));

        public (double x, string pose) FairyAt(double t)
        {
            double progress = Progress(t, StartTime, StumbleTime);
            return (EntryX + (StumbleX - EntryX) * progress, t < StumbleTime ? "walk" : "stumble");
        }

        public (double x, double y) PlateAt(double t)
        {
            double progress = Progress(t, StumbleTime, CloseTime);
            if (progress >= 1) return (TargetX, TargetY);
            double handX = StumbleX + Direction * RhythmConfig.FairyHandForward;
            double handY = RhythmConfig.FairyWalkY - RhythmConfig.FairyHandHeight;
            if (progress <= 0) return (FairyAt(t).x + Direction * RhythmConfig.FairyHandForward, handY);
            return (handX + (TargetX - handX) * progress,
                handY + (TargetY - handY) * progress -
                RhythmConfig.ParabolaScale * RhythmConfig.PlateArcHeight * progress * (1 - progress));
        }

        public (double x, double y) CirnoAt(double t)
        {
            double progress = Progress(t, StartTime, CloseTime);
            return (RhythmConfig.CirnoStartX + (RhythmConfig.WindowX + RhythmConfig.CirnoWindowOffsetX - RhythmConfig.CirnoStartX) * progress,
                RhythmConfig.CirnoStartY + (RhythmConfig.WindowY + RhythmConfig.CirnoWindowOffsetY - RhythmConfig.CirnoStartY) * progress);
        }

        public double FrostProgress(double t) => Progress(t, CloseTime, FrostEndTime);
        public double CurtainProgress(double t) => State == TroubleState.Resolved ? 1 :
            IsHolding ? Progress(t, CloseTime, HoldEndTime) : 0;
    }
}
