#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public readonly struct LoadingPetal
    {
        public double X { get; }
        public double Y { get; }
        public double AngleDegrees { get; }
        public double ScaleX { get; }
        public double ScaleY { get; }
        public double Opacity { get; }
        public int ColorIndex { get; }
        public LoadingPetal(double x,double y,double angle,double scaleX,double scaleY,double opacity,int color)
        { X = x; Y = y; AngleDegrees = angle; ScaleX = scaleX; ScaleY = scaleY; Opacity = opacity; ColorIndex = color; }
    }
    // Stateless, seeded sampling like FinaleConfetti. Petals wrap vertically and fade at both ends.
    public static class LoadingPetals
    {
        public static LoadingPetal At(int index,double time)
        {
            double S(uint stream) => FinaleConfetti.Sample(index,RhythmConfig.LoadingPetalSeed,stream);
            double travel = S(1)+(RhythmConfig.LoadingPetalFall+S(2)*RhythmConfig.LoadingPetalFallRange)*Math.Max(0,time)/(2*RhythmConfig.LoadingPetalSpreadY);
            double p = travel-Math.Floor(travel);
            double x = RhythmConfig.LoadingPetalX+(2*S(0)-1)*RhythmConfig.LoadingPetalSpreadX+RhythmConfig.LoadingPetalDrift*S(3)*Math.Max(0,time);
            double y = RhythmConfig.LoadingPetalY+(2*p-1)*RhythmConfig.LoadingPetalSpreadY;
            double size = RhythmConfig.LoadingPetalSizeMin+S(4)*RhythmConfig.LoadingPetalSizeRange;
            double flat = RhythmConfig.LoadingPetalFlatMin+S(5)*RhythmConfig.LoadingPetalFlatRange;
            double edge = Math.Min(1,Math.Min(p,1-p)/RhythmConfig.LoadingPetalEdge);
            return new LoadingPetal(x,y,S(6)*RhythmConfig.MenuFullTurn+(2*S(7)-1)*RhythmConfig.LoadingPetalTurn*time,size,size*flat,
                edge*(RhythmConfig.LoadingPetalAlphaMin+S(8)*RhythmConfig.LoadingPetalAlphaRange),
                Math.Min(RhythmConfig.LoadingPetalColors-1,(int)(S(9)*RhythmConfig.LoadingPetalColors)));
        }
    }
}
