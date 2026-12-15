#nullable enable
using System;
namespace Sakuya.Rhythm
{
    // Logical coordinates: upper-left origin, clockwise angle from the right.
    public readonly struct FinaleKnife
    {
        public double OriginX { get; }
        public double OriginY { get; }
        public bool FacesLeft { get; }
        public int PlateIndex { get; }
        public double X { get; }
        public double Y { get; }
        public double DirectionX { get; }
        public double DirectionY { get; }
        public double AngleDegrees => Math.Atan2(DirectionY,DirectionX) * 180 / Math.PI;
        public double CreatedTime { get; }
        public double ReleaseTime { get; }
        public int SectionIndex { get; }
        public bool Automatic { get; }
        public bool Golden { get; }
        public double ImpactTime => Math.Min(ReleaseTime,CreatedTime + RhythmConfig.KnifeThrowSeconds);
        private FinaleKnife(double x, double y, double dx, double dy, double time,
            int section, double release, bool automatic, bool golden, double originX, bool facesLeft, int plateIndex)
        {
            OriginX = originX; OriginY = RhythmConfig.KnifeOriginY; FacesLeft = facesLeft; PlateIndex = plateIndex;
            X = x; Y = y; DirectionX = dx; DirectionY = dy; CreatedTime = time;
            SectionIndex = section; ReleaseTime = release; Automatic = automatic; Golden = golden;
        }

        public static FinaleKnife At(double x, double y, double time, int section,
            double releaseTime, bool automatic, bool golden, int plateIndex = -1)
        {
            bool facesLeft = x < RhythmConfig.ThrowCenterX;
            double originX = facesLeft ? 2*RhythmConfig.ThrowCenterX-RhythmConfig.KnifeOriginX : RhythmConfig.KnifeOriginX;
            double dx = x - originX, dy = y - RhythmConfig.KnifeOriginY;
            double length = Math.Sqrt(dx * dx + dy * dy);
            // A tap at the throw origin points upward, deterministically.
            if (length == 0) { dx = 0; dy = -1; } else { dx /= length; dy /= length; }
            if (plateIndex >= 0) { x -= dx*RhythmConfig.FeastKnifeBackoff; y -= dy*RhythmConfig.FeastKnifeBackoff; }
            return new FinaleKnife(x,y,dx,dy,time,section,releaseTime,automatic,golden,originX,facesLeft,plateIndex);
        }

        public (double x, double y) Position(double songTime)
        {
            double p = Motion.Clamp((songTime - CreatedTime) / RhythmConfig.KnifeThrowSeconds);
            double x = OriginX + (X - OriginX) * p;
            double y = OriginY + (Y - OriginY) * p;
            if (songTime < ReleaseTime) return (x,y);
            // A throw just before release continues from its current position without jumping.
            p = Motion.Clamp((ReleaseTime - CreatedTime) / RhythmConfig.KnifeThrowSeconds);
            x = OriginX + (X - OriginX) * p;
            y = OriginY + (Y - OriginY) * p;
            double margin = RhythmConfig.FinaleKnifeExitMargin;
            double tx = DirectionX == 0 ? double.PositiveInfinity :
                ((DirectionX > 0 ? RhythmConfig.ScreenWidth + margin : -margin) - x) / DirectionX;
            double ty = DirectionY == 0 ? double.PositiveInfinity :
                ((DirectionY > 0 ? RhythmConfig.ScreenHeight + margin : -margin) - y) / DirectionY;
            double distance = Math.Max(0,Math.Min(tx,ty));
            p = Motion.Clamp((songTime - ReleaseTime) / RhythmConfig.FinaleKnifeFlightSeconds);
            return (x + DirectionX * distance * p,y + DirectionY * distance * p);
        }
    }

    public readonly struct KnifeRelease
    {
        public int SectionIndex { get; }
        public double Time { get; }
        public int Count { get; }
        public int Bonus { get; }
        public bool IsFinale { get; }
        public KnifeRelease(int sectionIndex, double time, int count, int bonus, bool isFinale)
        { SectionIndex = sectionIndex; Time = time; Count = count; Bonus = bonus; IsFinale = isFinale; }
    }
}
