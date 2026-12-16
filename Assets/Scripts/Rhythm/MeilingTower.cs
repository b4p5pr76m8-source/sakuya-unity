#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
namespace Sakuya.Rhythm
{
    public enum MeilingPose { Hidden, Carry, Empty, Crushed }
    public enum TowerSakuyaPose { Hidden, Catch, Serve }
    public enum MeilingTowerState { Running, Supported, Collapsed }

    // All presentation timestamps use the song clock, including the frozen interval.
    public sealed class MeilingTower
    {
        private readonly ChartData chart;
        private readonly Note[] notes = new Note[RhythmConfig.TowerNoteCount];
        private readonly double[] judgedAt = Enumerable.Repeat(double.PositiveInfinity,RhythmConfig.TowerNoteCount).ToArray();
        public int Index { get; }
        public double Beat { get; }
        public int Plates { get; }
        public bool FromLeft { get; }
        public IReadOnlyList<Note> Notes { get; }
        public IReadOnlyList<(double x,double y)> PathPoints { get; }
        private readonly int[] tableIndices;
        public MeilingTowerState State { get; private set; }
        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public double CollapseTime { get; private set; } = double.PositiveInfinity;
        public double CollapseX => X(CollapseTime);
        public (double x,double y) CollapsePosition => (CollapseX,RhythmConfig.FloorY);
        public double CallTime => judgedAt[1];
        public string CallKey => "meilingTowerCall" + (Index + 1);
        public double EnterTime => At(-RhythmConfig.TowerLeadBeats);
        public double PathAppearTime => At(RhythmConfig.TowerTraceStartBeat-RhythmConfig.TowerPathLeadBeats);
        public double FreezeTime => At(RhythmConfig.TowerStopBeat);
        public double ResumeTime => At(RhythmConfig.TowerResumeBeat);
        public double SakuyaAppearTime => At(RhythmConfig.TowerCatchBeat);
        public double TransferTime => At(RhythmConfig.TowerTransferBeat);
        public double SakuyaDisappearTime => At(RhythmConfig.TowerResumeBeat + RhythmConfig.TowerServeTailBeats);
        public double MeilingDisappearTime => At(RhythmConfig.TowerResumeBeat +
            (Index == RhythmConfig.TowerLongSurpriseIndex ? RhythmConfig.TowerThirdSurpriseBeats : RhythmConfig.TowerSurpriseBeats));
        public double RubbleDisappearTime => ResumeTime;
        public bool StopStarted { get; internal set; }
        private double At(double relativeBeat) => BeatMath.BeatToSeconds(chart,Beat + relativeBeat);
        internal MeilingTower(ChartData chart,TowerSection section,int index,int firstNoteId)
        {
            this.chart = chart; Beat = section.beat; Plates = section.plates; FromLeft = section.fromLeft; Index = index;
            for (int i=0;i<notes.Length;i++)
            {
                var p = Position(i);
                notes[i] = new Note { Id = firstNoteId+i, Tower = this, TowerIndex = i,
                    Kind = NoteKind.Tap, X = p.x, Y = p.y, CloseTime = At(RhythmConfig.TowerNoteBeats[i]),
                    AppearTime = PathAppearTime };
            }
            Notes = Array.AsReadOnly(notes);
            PathPoints = Array.AsReadOnly(Enumerable.Range(0,RhythmConfig.TowerPathSegments+1)
                .Select(i => RhythmConfig.TowerPathPosition(Plates,i*RhythmConfig.TowerTraceBeats/RhythmConfig.TowerPathSegments,FromLeft)).ToArray());
            var places=Enumerable.Range(0,RhythmConfig.FeastTablePlaces.Count).OrderBy(i=>RhythmConfig.FeastTablePlaces[i].x).ToArray();
            tableIndices=Enumerable.Range(0,Plates).Select(i=>places[Plates<=1 ? places.Length/2 :
                (int)Math.Round(i*(places.Length-1.0)/(Plates-1))]).ToArray();
            Samples=samples.AsReadOnly();
        }
        public (double x,double y) Position(int index)
        {
            return TargetAt(At(RhythmConfig.TowerNoteBeats[index]));
        }
        public (double x,double y) TargetAt(double time) => RhythmConfig.TowerPathPosition(Plates,
            Math.Max(0,Math.Min(RhythmConfig.TowerTraceBeats,BeatMath.SecondsToBeat(chart,time)-Beat-RhythmConfig.TowerTraceStartBeat)),FromLeft);
        public double PathDisappearTime => Math.Min(CollapseTime,At(RhythmConfig.TowerSlowBeat)+RhythmConfig.TowerPathTailSeconds);
        public bool PathVisible(double time) => time >= PathAppearTime && time < PathDisappearTime;
        public double FoodDisappearTime => MeilingDisappearTime;
        public bool FoodVisible(double time) => State == MeilingTowerState.Supported && time >= TransferTime && time < FoodDisappearTime;
        public int FoodKind(int index) => index%RhythmConfig.TowerFoodKinds;
        // Evenly sample the table from left to right; both outer places are always used.
        public int TableIndex(int index) => tableIndices[index];
        public (double x,double y) TablePlace(int index) => RhythmConfig.FeastTablePlaces[TableIndex(index)];
        private readonly List<(double time,(double x,double y)[] points)> pointerHistory = new List<(double,(double,double)[])>();
        private readonly List<(double time,bool tracked)> samples = new List<(double,bool)>();
        public IReadOnlyList<(double time,bool tracked)> Samples { get; }
        internal void RememberPointers(double time,IEnumerable<(double x,double y)> points)
        {
            if(time<=At(RhythmConfig.TowerSlowBeat)) pointerHistory.Add((time,points.ToArray()));
        }
        public bool IsTracking(double time)
        {
            if (time < At(RhythmConfig.TowerTraceStartBeat) || time > At(RhythmConfig.TowerSlowBeat) || time >= CollapseTime) return false;
            var target = TargetAt(time);
            int lo=0, hi=pointerHistory.Count;
            while(lo<hi)
            {
                int mid=lo+(hi-lo)/2;
                if(pointerHistory[mid].time<=time) lo=mid+1; else hi=mid;
            }
            if(lo==0) return false;
            foreach(var p in pointerHistory[lo-1].points)
                if((p.x-target.x)*(p.x-target.x)+(p.y-target.y)*(p.y-target.y)
                    <=RhythmConfig.TowerTrackRadius*RhythmConfig.TowerTrackRadius+RhythmConfig.TowerDistanceToleranceSquared) return true;
            return false;
        }

        internal double NextSampleTime => State == MeilingTowerState.Running && samples.Count <
            RhythmConfig.TowerSampleCount ? At(RhythmConfig.TowerTraceStartBeat+(samples.Count+1)*RhythmConfig.TowerSampleBeats) : double.PositiveInfinity;
        internal Note? Sample(double time,out Judgement result)
        {
            samples.Add((time,IsTracking(time))); result = Judgement.Miss;
            int end=0;
            for(int index=1;index<notes.Length;index++)
            {
                int count=RhythmConfig.TowerSectionSamples(index);
                end+=count;
                if(samples.Count!=end) continue;
                int tracked=samples.Skip(end-count).Count(s => s.tracked);
                double ratio=tracked/(double)count;
                result=ratio>=RhythmConfig.TowerPerfectRatio ? Judgement.Perfect : ratio>=RhythmConfig.TowerGoodRatio ? Judgement.Good : Judgement.Miss;
                return notes[index];
            }
            return null;
        }

        // Path geometry and sampling share elapsed trace time, independent of judgement spacing.
        public int PathSampleIndex(int pointIndex) =>
            Math.Min(RhythmConfig.TowerSampleCount-1,pointIndex*RhythmConfig.TowerSampleCount/RhythmConfig.TowerPathSegments);

        internal void Judge(Note note,bool miss,double time)
        {
            judgedAt[note.TowerIndex] = time;
            if (miss) Misses++; else Hits++;
            if (Misses >= RhythmConfig.TowerCollapseMisses)
            {
                State = MeilingTowerState.Collapsed; CollapseTime = time;
                foreach (var remaining in notes) if (remaining.Status == NoteStatus.Pending) remaining.Status = NoteStatus.Removed;
            }
            else if (notes.All(n => n.Status == NoteStatus.Hit || n.Status == NoteStatus.Missed))
                State = MeilingTowerState.Supported;
        }
        public bool IsCalling(double time) => time >= CallTime && time < BeatMath.BeatToSeconds(chart,
            BeatMath.SecondsToBeat(chart,CallTime)+RhythmConfig.TowerCallBeats);
        public bool IsCrashCaption(double time) => time >= CollapseTime && time < BeatMath.BeatToSeconds(chart,
            BeatMath.SecondsToBeat(chart,CollapseTime)+RhythmConfig.TowerCallBeats);
        public bool IsSurprised(double time) => State == MeilingTowerState.Supported && time >= ResumeTime && time < MeilingDisappearTime;
        public MeilingPose PoseAt(double time)
        {
            if (time < EnterTime) return MeilingPose.Hidden;
            if (time >= CollapseTime) return time < RubbleDisappearTime ? MeilingPose.Crushed : MeilingPose.Hidden;
            if (State == MeilingTowerState.Supported && time >= TransferTime)
                return time < MeilingDisappearTime ? MeilingPose.Empty : MeilingPose.Hidden;
            return MeilingPose.Carry;
        }
        public TowerSakuyaPose SakuyaPoseAt(double time)
        {
            if (State != MeilingTowerState.Supported || time < SakuyaAppearTime || time >= SakuyaDisappearTime)
                return TowerSakuyaPose.Hidden;
            return time < TransferTime ? TowerSakuyaPose.Catch : TowerSakuyaPose.Serve;
        }
        public double X(double time)
        {
            double b = Math.Min(BeatMath.SecondsToBeat(chart,time)-Beat,RhythmConfig.TowerStopBeat);
            double x;
            if (b <= RhythmConfig.TowerSlowBeat) x = RhythmConfig.TowerStartX+RhythmConfig.TowerSpeed*(b-RhythmConfig.TowerTraceStartBeat);
            else
            {
                // Positive velocity that decays to zero: no overshoot or reversal.
                double duration = RhythmConfig.TowerStopBeat-RhythmConfig.TowerSlowBeat;
                double p = Motion.Clamp((b-RhythmConfig.TowerSlowBeat)/duration);
                double start = RhythmConfig.TowerStartX+RhythmConfig.TowerSpeed*RhythmConfig.TowerTraceBeats;
                double distance = RhythmConfig.TowerEndX-start;
                x = start+distance*(1-Math.Pow(1-p,RhythmConfig.TowerSpeed*duration/distance));
            }
            return FromLeft ? x : RhythmConfig.ScreenWidth-x;
        }
        public double Facing => FromLeft ? 1 : -1;
        public double Hop(double time)
        {
            double b = Math.Min(BeatMath.SecondsToBeat(chart,time)-Beat,RhythmConfig.TowerStopBeat);
            double duration=RhythmConfig.TowerStopBeat-RhythmConfig.TowerSlowBeat;
            double distance=RhythmConfig.TowerEndX-(RhythmConfig.TowerStartX+RhythmConfig.TowerSpeed*RhythmConfig.TowerTraceBeats);
            double p=Motion.Clamp((b-RhythmConfig.TowerSlowBeat)/duration);
            double speed=Math.Pow(1-p,RhythmConfig.TowerSpeed*duration/distance-1);
            double x=FromLeft ? X(time) : RhythmConfig.ScreenWidth-X(time);
            double phase=(x-RhythmConfig.TowerStartX)/RhythmConfig.TowerSpeed;
            return (1-Math.Cos(phase*Math.PI*2*RhythmConfig.TowerHopsPerBeat))/2*speed;
        }
        // Replay transition history instead of accumulating frame deltas, so past queries stay stable.
        public double Tilt(double time)
        {
            double start=At(RhythmConfig.TowerTraceStartBeat), end=Math.Min(time,At(RhythmConfig.TowerSlowBeat));
            if(end<start) return 0;
            double value=0, previous=start;
            bool tracking=IsTracking(start);
            int pointer=0, sample=0;
            while(pointer<pointerHistory.Count && pointerHistory[pointer].time<start) pointer++;
            while(sample<samples.Count && samples[sample].time<start) sample++;
            while(true)
            {
                double pt=pointer<pointerHistory.Count ? pointerHistory[pointer].time : double.PositiveInfinity;
                double st=sample<samples.Count ? samples[sample].time : double.PositiveInfinity;
                double at=Math.Min(pt,st);
                if(at>end) break;
                value=MoveTilt(value,tracking,BeatMath.SecondsToBeat(chart,at)-BeatMath.SecondsToBeat(chart,previous));
                previous=at; tracking=IsTracking(at);
                if(pt==at) pointer++;
                if(st==at) sample++;
            }
            value=MoveTilt(value,tracking,BeatMath.SecondsToBeat(chart,end)-BeatMath.SecondsToBeat(chart,previous));
            var wave=RhythmConfig.TowerWave(Plates);
            double small=RhythmConfig.TowerBaseTilt*Math.Cos(2*Math.PI*(BeatMath.SecondsToBeat(chart,end)-Beat-RhythmConfig.TowerTraceStartBeat)/wave.period);
            return Facing*(small+(1-small)*value);
        }
        private static double MoveTilt(double value,bool tracking,double beats) => tracking
            ? Math.Max(0,value-beats/RhythmConfig.TowerReturnTiltBeats)
            : Math.Min(1,value+beats/RhythmConfig.TowerLostTiltBeats);
    }
}
