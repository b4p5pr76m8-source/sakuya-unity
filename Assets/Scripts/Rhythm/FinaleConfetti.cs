#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public readonly struct ConfettiParticle
    {
        public double X { get; }
        public double Y { get; }
        public double AngleDegrees { get; }
        public int ColorIndex { get; }
        public bool Visible { get; }
        public ConfettiParticle(double x,double y,double angle,int color,bool visible)
        { X = x; Y = y; AngleDegrees = angle; ColorIndex = color; Visible = visible; }
    }
    // Stateless sampling: no frame integration, shared random state or allocations.
    public static class FinaleConfetti
    {
        // MurmurHash3 finalizer, independently keyed by particle and value stream.
        internal static double Sample(int index,int seed,uint stream)
        {
            uint value = unchecked(((uint)seed+RhythmConfig.ConfettiSeed+(uint)index*RhythmConfig.ConfettiSeedStep)
                ^ ((stream+1)*RhythmConfig.ConfettiSeedStep));
            value = unchecked((value^(value >> 16))*RhythmConfig.ConfettiHashMultiplier1);
            value = unchecked((value^(value >> 13))*RhythmConfig.ConfettiHashMultiplier2);
            return (value^(value >> 16))/RhythmConfig.ConfettiUnit;
        }
        public static ConfettiParticle At(int index,int seed,double elapsed,double left,double top,double width,double height)
        {
            double x = Sample(index,seed,0);
            double speed = RhythmConfig.ConfettiFallMin+Sample(index,seed,2)*RhythmConfig.ConfettiFallRange;
            double span = height+RhythmConfig.ConfettiCyclePadding, cycle = span/speed;
            bool burst = index < RhythmConfig.ConfettiBurstCount;
            // Continuous particles occupy one jittered stratum each over their own full cycle.
            double delay = burst ? Sample(index,seed,1)*RhythmConfig.ConfettiDelaySeconds
                : (((index-RhythmConfig.ConfettiBurstCount)*RhythmConfig.ConfettiPhaseStride)%RhythmConfig.ConfettiContinuousCount
                    +Sample(index,seed,1))/RhythmConfig.ConfettiContinuousCount*cycle;
            double angle = Sample(index,seed,3)*RhythmConfig.ConfettiFullTurn;
            int color = (int)(Sample(index,seed,4)*RhythmConfig.ConfettiColorCount);
            double age = elapsed-delay;
            if (burst && age >= cycle)
            {
                // Wait above the viewport between later passes; never jump within the visible fall.
                double gap = Sample(index,seed,5)*RhythmConfig.ConfettiDelaySeconds;
                age = (age-cycle)%(cycle+gap)-gap;
            }
            double y = age < 0 ? -RhythmConfig.ConfettiCyclePadding : (age*speed)%span-RhythmConfig.ConfettiCyclePadding;
            return new ConfettiParticle(left+x*width+Math.Sin(age*RhythmConfig.ConfettiSwaySpeed+angle)*RhythmConfig.ConfettiSway,
                top+y,(angle+age*RhythmConfig.ConfettiTurnSpeed)%RhythmConfig.ConfettiFullTurn,color,age >= 0);
        }
    }
}
