#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public sealed class FeastPlate
    {
        public int Index { get; }
        public FoodKind Food => (FoodKind)(Index % RhythmConfig.TidyPlateCount);
        public double HitTime { get; internal set; } = double.PositiveInfinity;
        public double ImpactTime => HitTime+RhythmConfig.KnifeThrowSeconds;
        public int Order { get; internal set; } = -1;
        public bool Automatic { get; internal set; }
        internal FeastPlate(int index) { Index = index; }
    }
    public sealed class FeastPlates
    {
        private readonly ChartData chart;
        private readonly TimeStop stop;
        private readonly FeastPlate[] plates = new FeastPlate[RhythmConfig.FeastPlateCount];
        public IReadOnlyList<FeastPlate> Plates { get; }
        public int HitCount { get; private set; }
        public bool ShowLeftFairy { get; }
        public bool ShowRightFairy { get; }
        public double PreparationTime => BeatMath.BeatToSeconds(chart,stop.TargetBeat-RhythmConfig.FeastLeadBeats);
        public double ResumeTime => double.IsPositiveInfinity(stop.StartTime) ? double.PositiveInfinity : stop.EndTime;
        public double ArrivalTime => ResumeTime+RhythmConfig.FeastTravelSeconds;
        public double FairyEndTime => AfterResume(RhythmConfig.RecoverySmileBeats);
        public double ServeEndTime => AfterResume(RhythmConfig.FeastServeBeats);
        public double CelebrationFairyTime => ResumeTime+RhythmConfig.FinaleFairyDelaySeconds;
        public double SongEndTime => BeatMath.BeatToSeconds(chart,chart.lengthBeats);
        public double MessageEndTime => BeatMath.BeatToSeconds(chart,
            BeatMath.SecondsToBeat(chart,ArrivalTime)+RhythmConfig.FinaleTitleBeats);
        public double FadeTime => stop.IsFinale ? SongEndTime : AfterResume(RhythmConfig.TidyStayBeats);
        private double AfterResume(double beats) => double.IsPositiveInfinity(ResumeTime) ? ResumeTime :
            BeatMath.BeatToSeconds(chart,BeatMath.SecondsToBeat(chart,ResumeTime)+beats);
        public FeastPlates(ChartData chart,TimeStop stop,IReadOnlyList<Trouble> troubles)
        {
            this.chart = chart; this.stop = stop;
            for (int i = 0; i < plates.Length; i++) plates[i] = new FeastPlate(i);
            Plates = Array.AsReadOnly(plates);
            (ShowLeftFairy,ShowRightFairy) = StopPlateMotion.FairySides(troubles,PreparationTime,
                BeatMath.BeatToSeconds(chart,stop.TargetBeat+RhythmConfig.NowWindowBeats));
        }
        public double LaunchTime(int index) => BeatMath.BeatToSeconds(chart,
            stop.TargetBeat-RhythmConfig.FeastLeadBeats+index*RhythmConfig.FeastLaunchSpacingBeats);
        public double AutoTime(int step) => BeatMath.BeatToSeconds(chart,
            stop.StartBeat+RhythmConfig.FeverCutInBeats+RhythmConfig.FeastAutoBeats[step]);
        // An early activation must still finish the preparation by S, behind the cut-in.
        public (double x,double y) AirPosition(int index,double time) => StopPlateMotion.Air(
            RhythmConfig.FeastAirPlaces[index],BeatMath.SecondsToBeat(chart,Math.Min(time,Math.Max(stop.StartTime,BeatMath.BeatToSeconds(chart,stop.TargetBeat))))-
            (stop.TargetBeat-RhythmConfig.FeastLeadBeats+index*RhythmConfig.FeastLaunchSpacingBeats),
            index < RhythmConfig.FeastPlateCount/2,RhythmConfig.FeastLeftFairyX,RhythmConfig.FeastRightFairyX);
        public double DeliveryProgress(double time) => Motion.Clamp((time-ResumeTime)/RhythmConfig.FeastTravelSeconds);
        // The reference uses a quadratic control point above both ends, rather than a symmetric parabola.
        public (double x,double y) ArcPosition(int index,double progress)
        {
            var from = AirPosition(index,double.IsPositiveInfinity(ResumeTime) ?
                BeatMath.BeatToSeconds(chart,stop.TargetBeat) : ResumeTime);
            var to = RhythmConfig.FeastTablePlaces[index];
            double p = Motion.Clamp(progress), q = 1-p;
            double controlY = Math.Min(from.y,to.y)-RhythmConfig.FeastArcLift;
            return (from.x+(to.x-from.x)*p,q*q*from.y+2*q*p*controlY+p*p*to.y);
        }
        public (double x,double y) Position(int index,double time) => time < ResumeTime ? AirPosition(index,time) : ArcPosition(index,DeliveryProgress(time));
        public double Alpha(double time) => stop.IsFinale ? (time < SongEndTime ? 1 : 0) : StopPlateMotion.Alpha(time,FadeTime);
        public int Nearest(double x,double y,double time)
        {
            int nearest = -1; double distance = double.PositiveInfinity;
            for (int i = 0; i < plates.Length; i++)
            {
                if (!double.IsPositiveInfinity(plates[i].HitTime)) continue;
                double d = StopPlateMotion.DistanceSquared(AirPosition(i,time),x,y);
                if (d < distance) { nearest = i; distance = d; }
            }
            return nearest;
        }
        internal int AutomaticTarget(int step)
        {
            if (HitCount > step) return -1;
            for (int j = 0; j < RhythmConfig.FeastAutoOrder.Count; j++)
            {
                int i = RhythmConfig.FeastAutoOrder[j];
                if (double.IsPositiveInfinity(plates[i].HitTime)) return i;
            }
            return -1;
        }
        internal void Hit(int index,double time,bool automatic)
        {
            var plate = plates[index];
            plate.HitTime = time; plate.Order = HitCount++; plate.Automatic = automatic;
        }
    }
}
