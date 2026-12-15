#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    public sealed class TidyPlate
    {
        public int Index { get; }
        public FoodKind Food => (FoodKind)Index;
        public double CollectedTime { get; internal set; } = double.PositiveInfinity;
        public int Order { get; internal set; } = -1;
        public bool Automatic { get; internal set; }
        public (double x,double y) CatchPosition { get; internal set; }
        internal TidyPlate(int index) { Index = index; }
    }

    // All paths are sampled from song time, including the pending preparation.
    public sealed class TidyPlates
    {
        private readonly ChartData chart;
        private readonly TimeStop stop;
        private readonly TidyPlate[] plates = new TidyPlate[RhythmConfig.TidyPlateCount];
        public IReadOnlyList<TidyPlate> Plates { get; }
        public bool ShowLeftFairy { get; }
        public bool ShowRightFairy { get; }
        public int CollectedCount { get; private set; }
        internal int AutoStep { get; private set; }
        public double PreparationTime => BeatMath.BeatToSeconds(chart,stop.TargetBeat-RhythmConfig.TidyLeadBeats);
        public double ResumeTime => BeatMath.BeatToSeconds(chart,stop.TargetBeat+RhythmConfig.SmallStopBeats);
        public double FairyEndTime => BeatMath.BeatToSeconds(chart,stop.TargetBeat+RhythmConfig.SmallStopBeats+RhythmConfig.RecoverySmileBeats);
        public double FadeTime => BeatMath.BeatToSeconds(chart,stop.TargetBeat+RhythmConfig.SmallStopBeats+RhythmConfig.TidyStayBeats);
        public TidyPlates(ChartData chart,TimeStop stop,IReadOnlyList<Trouble> troubles)
        {
            this.chart = chart; this.stop = stop;
            for (int i = 0; i < plates.Length; i++) plates[i] = new TidyPlate(i);
            Plates = Array.AsReadOnly(plates);
            bool left = true, right = true;
            double end = BeatMath.BeatToSeconds(chart,stop.TargetBeat+RhythmConfig.NowWindowBeats);
            foreach (var t in troubles)
            {
                // Reserve the side for the charted trouble including its possible tail;
                // future player judgements must not make the decorative fairy pop in/out.
                // Cirno occupies the left window for the hold and its punishment tail.
                if (t.State == TroubleState.Removed) continue;
                double visibleEnd = t.CloseTime + RhythmConfig.MissWindow + RhythmConfig.PunishmentSeconds +
                    (t.Kind == "cirno" ? t.BeatSeconds*RhythmConfig.HoldBeats : 0);
                if (t.StartTime > end || visibleEnd < PreparationTime) continue;
                if (t.Kind == "cirno" || t.FacesRight) left = false; else right = false;
            }
            ShowLeftFairy = left; ShowRightFairy = right;
        }
        public double LaunchTime(int index) => BeatMath.BeatToSeconds(chart,
            stop.TargetBeat-RhythmConfig.TidyLeadBeats+index*RhythmConfig.TidyLaunchSpacingBeats);
        public double AutoTime(int index) => BeatMath.BeatToSeconds(chart,
            stop.TargetBeat+RhythmConfig.SmallStopBeats-RhythmConfig.TidyAutoLeadBeats+index*RhythmConfig.TidyAutoSpacingBeats);
        public (double x,double y) AirPosition(int index,double time)
        {
            double frozenTime = Math.Min(time,stop.StartTime);
            double beat = BeatMath.SecondsToBeat(chart,frozenTime);
            double launch = stop.TargetBeat-RhythmConfig.TidyLeadBeats+index*RhythmConfig.TidyLaunchSpacingBeats;
            var target = RhythmConfig.TidyAirPlaces[index];
            if (beat < launch+RhythmConfig.TidyLaunchBeats)
            {
                bool left = index < RhythmConfig.TidyPlateCount/2;
                var hand = (left ? RhythmConfig.TidyLeftFairyX+RhythmConfig.FairyHandForward : RhythmConfig.TidyRightFairyX-RhythmConfig.FairyHandForward,
                    RhythmConfig.FloorY-RhythmConfig.FairyHandHeight);
                return Motion.Arc(hand,target,(beat-launch)/RhythmConfig.TidyLaunchBeats,RhythmConfig.TidyLaunchArc);
            }
            double drift = Motion.Float(beat-launch-RhythmConfig.TidyLaunchBeats,RhythmConfig.TidyDriftBeats)*RhythmConfig.TidyDriftPixels;
            return (target.x,target.y+drift);
        }
        public double DeliveryProgress(int index,double time)
        {
            var plate = plates[index];
            if (time < plate.CollectedTime) return 0;
            if (time >= ResumeTime) return 1;
            // The resume tableau is fixed even for the last automatic catch at a fast tempo.
            double travel = Math.Min(RhythmConfig.TidyTravelSeconds,
                Math.Max(RhythmConfig.BeatTolerance,ResumeTime-plate.CollectedTime-RhythmConfig.TidyCatchSeconds));
            return Motion.Clamp((time-plate.CollectedTime-RhythmConfig.TidyCatchSeconds)/travel);
        }
        public (double x,double y) Position(int index,double time)
        {
            var plate = plates[index];
            if (time < plate.CollectedTime) return AirPosition(index,time);
            return Motion.Arc(plate.CatchPosition,RhythmConfig.TidyTablePlaces[index],DeliveryProgress(index,time),0);
        }
        public double Alpha(double time) => 1-Motion.Clamp((time-FadeTime)/RhythmConfig.TidyFadeSeconds);
        public TidyPlate? LatestAt(double time)
        {
            TidyPlate? latest = null;
            foreach (var p in plates)
                if (p.CollectedTime <= time && (latest == null || p.Order > latest.Order)) latest = p;
            return latest;
        }
        public TidyPlate? Previous(TidyPlate plate)
        {
            foreach (var p in plates) if (p.Order == plate.Order-1 && p.Order >= 0) return p;
            return null;
        }
        internal bool CollectNearest(double x,double y,double time)
        {
            int nearest = -1; double distance = double.PositiveInfinity;
            for (int i = 0; i < plates.Length; i++)
            {
                if (!double.IsPositiveInfinity(plates[i].CollectedTime)) continue;
                var p = AirPosition(i,time); double dx = p.x-x, dy = p.y-y;
                double d = dx*dx+dy*dy;
                if (d < distance) { distance = d; nearest = i; }
            }
            return nearest >= 0 && Collect(nearest,time,false);
        }
        internal bool AdvanceAutomatic()
        {
            int step = AutoStep++;
            if (CollectedCount > step) return false;
            for (int i = 0; i < plates.Length; i++)
                if (double.IsPositiveInfinity(plates[i].CollectedTime)) return Collect(i,AutoTime(step),true);
            return false;
        }
        private bool Collect(int index,double time,bool automatic)
        {
            var p = plates[index]; p.CatchPosition = AirPosition(index,time);
            p.CollectedTime = time; p.Order = CollectedCount++; p.Automatic = automatic;
            return true;
        }
    }
}
