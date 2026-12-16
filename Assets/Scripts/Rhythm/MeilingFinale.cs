#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
namespace Sakuya.Rhythm
{
    public enum FinalePose { Hidden, Carry, Trip, KungFu, Empty }
    public enum FinaleEventKind { Now, Caught, SelfCaught, AllCaught, Climax }
    public readonly struct FinaleEvent
    {
        public FinaleEventKind Kind { get; }
        public double Time { get; }
        // Food for catches, technique for AllCaught, otherwise -1.
        public int Index { get; }
        public FinaleEvent(FinaleEventKind kind,double time,int index = -1) { Kind = kind; Time = time; Index = index; }
    }
    public enum FinaleFoodPlace { Carried, Air, Waiting, Path, Stack, Table, Gone }
    public readonly struct FinaleFoodFrame
    {
        public FinaleFoodPlace Place { get; }
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Alpha { get; }
        // 0: (X,Y) is the middle of the food; 1: it is the bottom of the plate in a stack.
        public double Stacked { get; }
        public double Served { get; }
        internal FinaleFoodFrame(FinaleFoodPlace place,(double x,double y) p,double width,double alpha,double stacked,double served = 0)
        { Place = place; X = p.x; Y = p.y; Width = width; Alpha = alpha; Stacked = stacked; Served = served; }
    }
    public sealed class FinaleFood
    {
        public int Index { get; }
        public int Technique => Index/RhythmConfig.KungFuFoodsPerTechnique;
        public int Slot => Index%RhythmConfig.KungFuFoodsPerTechnique;
        public (double x,double y) AirPlace { get; internal set; }
        public (double x,double y) PathPlace { get; internal set; }
        public double PassTime { get; internal set; }
        public double CatchTime { get; internal set; } = double.PositiveInfinity;
        public bool Supported { get; internal set; }
        public int Order { get; internal set; } = -1;
        public int Stack => Order%RhythmConfig.KungFuStackCount;
        public int Level => Order/RhythmConfig.KungFuStackCount;
        // Fist, hat and foot, left to right. Only the first four of each reach the table.
        public int TablePlace => Level >= RhythmConfig.KungFuServedPerStack ? -1 :
            (RhythmConfig.KungFuStackCount-1-Stack)*RhythmConfig.KungFuServedPerStack+Level;
        internal double PassBeat, ReadyBeat = double.NaN;
        internal FinaleFood(int index) { Index = index; }
    }
    public sealed class FinaleTechnique
    {
        private readonly List<bool> samples = new List<bool>();
        private readonly (double x,double y)[] points;
        public int Index { get; }
        public IReadOnlyList<(double x,double y)> PathPoints { get; }
        // Every eighth beat, for painting the traced part of the path.
        public IReadOnlyList<bool> Samples { get; }
        public int SampleCount { get; }
        public double PathAppearTime { get; }
        public double StartTime { get; }
        public double EndTime { get; }
        public double PathDisappearTime => EndTime+RhythmConfig.KungFuPathTailSeconds;
        public double NameEndTime { get; }
        public double AllCaughtTime { get; internal set; } = double.PositiveInfinity;
        public string NameKey => "kungFu"+(Index+1);
        internal double StartBeat { get; }
        internal double EndBeat { get; }
        internal int Ticks;
        internal int TickCount { get; }
        internal FinaleTechnique(ChartData chart,double beat,int index)
        {
            Index = index;
            StartBeat = beat+RhythmConfig.KungFuStartBeats[index]; EndBeat = beat+RhythmConfig.KungFuEndBeats[index];
            TickCount = (int)Math.Round((EndBeat-StartBeat)*RhythmConfig.KungFuTicksPerBeat);
            SampleCount = TickCount/RhythmConfig.KungFuTicksPerSample;
            StartTime = BeatMath.BeatToSeconds(chart,StartBeat); EndTime = BeatMath.BeatToSeconds(chart,EndBeat);
            PathAppearTime = BeatMath.BeatToSeconds(chart,StartBeat-RhythmConfig.KungFuPathLeadBeats);
            NameEndTime = BeatMath.BeatToSeconds(chart,StartBeat+RhythmConfig.KungFuNameTailBeats);
            points = EvenPoints(index); PathPoints = Array.AsReadOnly(points); Samples = samples.AsReadOnly();
        }
        // Equal distances along the curve, so a constant share of time is a constant speed.
        private static (double x,double y)[] EvenPoints(int technique)
        {
            int steps = RhythmConfig.KungFuCurveSteps, count = RhythmConfig.TowerPathSegments;
            var curve = Enumerable.Range(0,steps+1).Select(i => RhythmConfig.KungFuCurve(technique,i/(double)steps)).ToArray();
            var length = new double[steps+1];
            for (int i = 1; i <= steps; i++) length[i] = length[i-1]+Math.Sqrt(
                (curve[i].x-curve[i-1].x)*(curve[i].x-curve[i-1].x)+(curve[i].y-curve[i-1].y)*(curve[i].y-curve[i-1].y));
            var result = new (double x,double y)[count+1];
            int at = 1;
            for (int i = 0; i <= count; i++)
            {
                double wanted = length[steps]*i/count;
                while (at < steps && length[at] < wanted) at++;
                double p = Motion.Clamp((wanted-length[at-1])/(length[at]-length[at-1]));
                result[i] = (curve[at-1].x+(curve[at].x-curve[at-1].x)*p,curve[at-1].y+(curve[at].y-curve[at-1].y)*p);
            }
            return result;
        }
        public (double x,double y) PointAt(double progress)
        {
            double at = Motion.Clamp(progress)*(points.Length-1);
            int i = Math.Min(points.Length-2,(int)at);
            return MeilingFinale.Mix(points[i],points[i+1],at-i);
        }
        public int SampleIndex(int point) => Math.Min(SampleCount-1,point*SampleCount/(points.Length-1));
        internal void Record(bool tracked) => samples.Add(tracked);
    }

    // Meiling catches all sixteen plates with her kung-fu. Only the pointer history, the press
    // and the catches are state; every picture is a function of song time.
    public sealed class MeilingFinale
    {
        private readonly ChartData chart;
        private readonly List<(double time,(double x,double y)[] points)> pointers = new List<(double,(double,double)[])>();
        private readonly FinaleTechnique[] techniques;
        private readonly FinaleFood[] foods;
        private readonly (double x,double y)[] table;
        private int caughtCount;
        public double Beat { get; }
        public IReadOnlyList<FinaleTechnique> Techniques { get; }
        public IReadOnlyList<FinaleFood> Foods { get; }
        public double EnterTime { get; }
        public double TripTime { get; }
        public double WatchPopTime { get; }
        public double NowTime { get; }
        public double AutoTime { get; }
        public double PressTime { get; private set; } = double.PositiveInfinity;
        public bool IsPressed => !double.IsPositiveInfinity(PressTime);
        public double StageTime { get; }
        public double ClimaxTime { get; }
        public double TitleEndTime { get; }
        public double ServeTime { get; }
        public double ServeArrivalTime => ServeTime+RhythmConfig.KungFuServeSeconds;
        public double BowTime { get; }
        public double SongEndTime { get; }
        public bool Climaxed { get; private set; }
        public int SupportedCount => foods.Count(f => f.Supported);
        public int Bonus { get; internal set; }
        private double At(double relative) => BeatMath.BeatToSeconds(chart,Beat+relative);
        private double BeatAt(double time) => BeatMath.SecondsToBeat(chart,time)-Beat;
        internal static (double x,double y) Mix((double x,double y) a,(double x,double y) b,double p) => (a.x+(b.x-a.x)*p,a.y+(b.y-a.y)*p);

        internal MeilingFinale(ChartData chart)
        {
            this.chart = chart; Beat = chart.meilingFinale!.beat;
            EnterTime = At(-RhythmConfig.MeilingFinaleLeadBeats); TripTime = At(RhythmConfig.KungFuTripBeat);
            WatchPopTime = At(RhythmConfig.KungFuWatchFullBeat); NowTime = At(0); AutoTime = At(RhythmConfig.KungFuAutoBeat);
            StageTime = At(RhythmConfig.KungFuStageBeat); ClimaxTime = At(RhythmConfig.KungFuClimaxBeat);
            TitleEndTime = At(RhythmConfig.KungFuClimaxBeat+RhythmConfig.KungFuTitleBeats);
            ServeTime = At(RhythmConfig.KungFuServeBeat);
            SongEndTime = BeatMath.BeatToSeconds(chart,chart.lengthBeats);
            BowTime = BeatMath.BeatToSeconds(chart,chart.lengthBeats-RhythmConfig.MeilingBowBeats);
            techniques = Enumerable.Range(0,RhythmConfig.KungFuTechniqueCount).Select(i => new FinaleTechnique(chart,Beat,i)).ToArray();
            foods = Enumerable.Range(0,RhythmConfig.KungFuFoodCount).Select(i => new FinaleFood(i)).ToArray();
            foreach (var food in foods)
            {
                var t = techniques[food.Technique]; double place = RhythmConfig.KungFuFoodPlaces[food.Slot];
                food.PathPlace = t.PointAt(place);
                food.PassBeat = t.StartBeat+(t.EndBeat-t.StartBeat)*place;
                food.PassTime = BeatMath.BeatToSeconds(chart,food.PassBeat);
            }
            AssignAirPlaces();
            table = RhythmConfig.FeastTablePlaces.OrderBy(p => p.x).ToArray();
            Techniques = Array.AsReadOnly(techniques); Foods = Array.AsReadOnly(foods);
        }
        // Left plates feed the two left-hand techniques, right plates the spin, the rest the circle.
        private void AssignAirPlaces()
        {
            var free = RhythmConfig.FeastAirPlaces.Concat(RhythmConfig.KungFuExtraAirPlaces).ToList();
            foreach (int technique in new[] { 0,2,1,3 })
                foreach (var food in foods.Where(f => f.Technique == technique))
                {
                    var best = free.Where(p => technique == RhythmConfig.KungFuCircleTechnique ||
                            (p.x < RhythmConfig.KungFuX) == (technique != RhythmConfig.KungFuFlippedTechnique))
                        .OrderBy(p => StopPlateMotion.DistanceSquared(p,food.PathPlace.x,food.PathPlace.y)).First();
                    food.AirPlace = best; free.Remove(best);
                }
        }

        public bool IsNowWindow(double time) => !IsPressed && time >= NowTime-RhythmConfig.MissWindow && time <= AutoTime;
        public bool IsCutIn(double time) => time >= PressTime && time < StageTime;
        // Dark rainbow stage, from the press until the bright room returns.
        public bool OnStage(double time) => time >= PressTime && time < ServeTime+RhythmConfig.KungFuStageFadeSeconds;
        public double StageAlpha(double time) => time < PressTime ? 0 :
            1-Motion.Clamp((time-ServeTime)/RhythmConfig.KungFuStageFadeSeconds);
        // The watch ticks up while the plates hang in the air, then empties on the press.
        public double WatchLevel(double time)
        {
            if (time >= PressTime) return 0;
            double p = Motion.Clamp((BeatAt(time)-RhythmConfig.KungFuWatchFillStartBeat)/
                (RhythmConfig.KungFuWatchFullBeat-RhythmConfig.KungFuWatchFillStartBeat));
            return Math.Floor(p*RhythmConfig.TowerNoteCount)/RhythmConfig.TowerNoteCount;
        }

        internal void RememberPointers(double time,IEnumerable<(double x,double y)> points)
        {
            if (time > ClimaxTime) return;
            // Before the stage only the latest fingers matter.
            if (time < NowTime) pointers.Clear();
            pointers.Add((time,points.ToArray()));
        }
        public (double x,double y) TargetAt(int technique,double time)
        {
            var t = techniques[technique];
            return t.PointAt((BeatMath.SecondsToBeat(chart,time)-t.StartBeat)/(t.EndBeat-t.StartBeat));
        }
        public bool IsTracking(int technique,double time)
        {
            var t = techniques[technique];
            return time >= t.StartTime && time <= t.EndTime && PointerTrail.IsNear(pointers,time,TargetAt(technique,time));
        }
        internal FinaleEvent Press(double time) { PressTime = time; return new FinaleEvent(FinaleEventKind.Now,time); }

        internal double NextTime
        {
            get
            {
                if (Climaxed) return double.PositiveInfinity;
                if (!IsPressed) return AutoTime;
                double next = ClimaxTime;
                var t = NextTick();
                if (t != null) next = Math.Min(next,TickTime(t));
                var f = NextSelfCatch();
                return f == null ? next : Math.Min(next,SelfCatchTime(f));
            }
        }
        private FinaleTechnique? NextTick()
        {
            foreach (var t in techniques) if (t.Ticks <= t.TickCount) return t;
            return null;
        }
        private double TickTime(FinaleTechnique t) => t.Ticks == t.TickCount ? t.EndTime :
            BeatMath.BeatToSeconds(chart,t.StartBeat+t.Ticks/(double)RhythmConfig.KungFuTicksPerBeat);
        private FinaleFood? NextSelfCatch()
        {
            foreach (var f in foods) if (f.Order < 0) return f;
            return null;
        }
        private double SelfCatchTime(FinaleFood f) =>
            Math.Min(ClimaxTime,BeatMath.BeatToSeconds(chart,f.PassBeat+RhythmConfig.KungFuSelfCatchBeats));
        // Performs the single step due at NextTime. Ticks come before self-catches and the climax.
        internal FinaleEvent? Advance(double time)
        {
            if (!IsPressed) return Press(time);
            var t = NextTick();
            if (t != null && TickTime(t) == time)
            {
                // One event per step: a full set is announced by revisiting the final tick.
                var caught = Tick(t,time);
                if (caught != null) return caught;
                bool final = t.Ticks == t.TickCount;
                t.Ticks++;
                if (!final || !foods.Where(f => f.Technique == t.Index).All(f => f.Supported)) return null;
                t.AllCaughtTime = time;
                return new FinaleEvent(FinaleEventKind.AllCaught,time,t.Index);
            }
            var food = NextSelfCatch();
            if (food != null && SelfCatchTime(food) == time) return Catch(food,time,false);
            Climaxed = true;
            return new FinaleEvent(FinaleEventKind.Climax,time);
        }
        private FinaleEvent? Tick(FinaleTechnique t,double time)
        {
            double beat = t.StartBeat+t.Ticks/(double)RhythmConfig.KungFuTicksPerBeat;
            bool tracked = IsTracking(t.Index,time);
            if (t.Ticks > 0 && t.Ticks%RhythmConfig.KungFuTicksPerSample == 0 &&
                t.Samples.Count < t.Ticks/RhythmConfig.KungFuTicksPerSample) t.Record(tracked);
            foreach (var food in foods)
            {
                if (food.Technique != t.Index || food.Order >= 0) continue;
                if (tracked && double.IsNaN(food.ReadyBeat) &&
                    Math.Abs(beat-food.PassBeat) <= RhythmConfig.KungFuCatchBeats+RhythmConfig.BeatTolerance) food.ReadyBeat = beat;
                if (!double.IsNaN(food.ReadyBeat) && beat+RhythmConfig.BeatTolerance >= food.PassBeat) return Catch(food,time,true);
            }
            return null;
        }
        private FinaleEvent Catch(FinaleFood food,double time,bool supported)
        {
            food.CatchTime = time; food.Supported = supported; food.Order = caughtCount++;
            return new FinaleEvent(supported ? FinaleEventKind.Caught : FinaleEventKind.SelfCaught,time,food.Index);
        }

        public FinalePose PoseAt(double time) => time < EnterTime || time >= BowTime ? FinalePose.Hidden :
            time < TripTime ? FinalePose.Carry : time < StageTime ? FinalePose.Trip :
            time < ServeTime ? FinalePose.KungFu : FinalePose.Empty;
        public bool SakuyaServing(double time) => time >= ServeTime && time < BowTime;
        public double X(double time)
        {
            var pose = PoseAt(time);
            if (pose == FinalePose.KungFu) return RhythmConfig.KungFuX;
            if (pose == FinalePose.Empty) return RhythmConfig.KungFuEmptyX;
            return RhythmConfig.KungFuEnterX+(RhythmConfig.KungFuTripX-RhythmConfig.KungFuEnterX)*
                Motion.Clamp((time-EnterTime)/(TripTime-EnterTime));
        }
        public double CarryHop(double time) => time >= TripTime ? 0 :
            (1-Math.Cos(BeatAt(time)*Math.PI*2*RhythmConfig.TowerHopsPerBeat))/2*RhythmConfig.KungFuCarryHop;
        // The overloaded tower rocks harder and harder until she trips.
        public double CarryTilt(double time)
        {
            double b = Math.Min(BeatAt(time),RhythmConfig.KungFuTripBeat)+RhythmConfig.MeilingFinaleLeadBeats;
            double grow = Motion.Clamp(b/(RhythmConfig.MeilingFinaleLeadBeats+RhythmConfig.KungFuTripBeat));
            return RhythmConfig.KungFuCarrySway*grow*Math.Sin(2*Math.PI*b/RhythmConfig.KungFuCarrySwayBeats);
        }
        // Horizontal scale: 1 as drawn, -1 mirrored during the spinning kick.
        public double Facing(double time)
        {
            double turn = techniques[RhythmConfig.KungFuFlippedTechnique].StartTime, back = At(RhythmConfig.KungFuFlipEndBeat);
            if (time < turn) return 1;
            return time < back ? Math.Cos(Math.PI*Motion.Clamp((time-turn)/RhythmConfig.KungFuTurnSeconds)) :
                -Math.Cos(Math.PI*Motion.Clamp((time-back)/RhythmConfig.KungFuTurnSeconds));
        }
        public double Hop(double time)
        {
            double hop = 0;
            foreach (var t in techniques) hop = Math.Max(hop,HopFrom(t.StartTime,time));
            foreach (var f in foods) hop = Math.Max(hop,HopFrom(f.CatchTime,time));
            return Math.Max(hop,HopFrom(ClimaxTime,time))*RhythmConfig.KungFuHop;
        }
        private static double HopFrom(double start,double time) => time < start ? 0 :
            Motion.Pulse((time-start)/RhythmConfig.KungFuHopSeconds);
        public bool PathVisible(int technique,double time) =>
            time >= techniques[technique].PathAppearTime && time < techniques[technique].PathDisappearTime;
        // Fade is transparency at either end; shade is how far the path has come forward.
        public double PathFade(int technique,double time)
        {
            if (!PathVisible(technique,time)) return 0;
            var t = techniques[technique];
            return Math.Min(Motion.Clamp((time-t.PathAppearTime)/RhythmConfig.KungFuPathFadeSeconds),
                1-Motion.Clamp((time-t.EndTime)/RhythmConfig.KungFuPathTailSeconds));
        }
        public double PathShade(int technique,double time) => technique == 0 ? 1 :
            RhythmConfig.KungFuWaitingPathAlpha+(1-RhythmConfig.KungFuWaitingPathAlpha)*
            Motion.Clamp((time-techniques[technique-1].PathDisappearTime)/RhythmConfig.KungFuPathFadeSeconds);
        public double PathAlpha(int technique,double time) => PathFade(technique,time)*PathShade(technique,time);
        public bool NameVisible(int technique,double time) =>
            time >= techniques[technique].PathAppearTime && time < techniques[technique].NameEndTime;

        // Plates leave the carried tower from the top.
        public double LaunchTime(int index) => At(RhythmConfig.KungFuTripBeat+
            (RhythmConfig.KungFuFoodCount-1-index)*RhythmConfig.KungFuLaunchSpacingBeats);
        private (double x,double y) Carried(int index,double time)
        {
            var p = TowerPresentation.PlateOffset(index,RhythmConfig.KungFuFoodCount,CarryTilt(time),RhythmConfig.KungFuCarryShift,
                RhythmConfig.TowerGap(RhythmConfig.KungFuFoodCount));
            return (X(time)+RhythmConfig.KungFuPalmX+p.x,RhythmConfig.KungFuPalmY-CarryHop(time)+p.y);
        }
        private (double x,double y) Stacked(FinaleFood food,double time)
        {
            var at = RhythmConfig.KungFuStacks[food.Stack]; double scale = RhythmConfig.KungFuSize/RhythmConfig.KungFuCanvas;
            return (RhythmConfig.KungFuX+(at.x-RhythmConfig.KungFuCanvas/2)*scale*Facing(time),
                RhythmConfig.KungFuY-Hop(time)+(at.y-RhythmConfig.KungFuCanvas/2)*scale-food.Level*RhythmConfig.KungFuStackGap);
        }
        private static double Ease(double p) => p*p*(3-2*p);
        public FinaleFoodFrame FoodAt(int index,double time)
        {
            var food = foods[index]; var t = techniques[food.Technique];
            double launch = LaunchTime(index);
            if (time < EnterTime) return new FinaleFoodFrame(FinaleFoodPlace.Gone,food.AirPlace,0,0,0);
            if (time < launch) return new FinaleFoodFrame(FinaleFoodPlace.Carried,Carried(index,Math.Min(time,TripTime)),RhythmConfig.KungFuAirWidth,1,1);
            double up = Motion.Clamp((BeatAt(time)-BeatAt(launch))/RhythmConfig.KungFuLaunchBeats);
            var air = (food.AirPlace.x,food.AirPlace.y+Motion.Float(BeatAt(time)+index,RhythmConfig.KungFuFloatBeats)*RhythmConfig.KungFuFloatPixels*up);
            if (up < 1) return new FinaleFoodFrame(FinaleFoodPlace.Air,
                Motion.Arc(Carried(index,TripTime),air,Ease(up),RhythmConfig.KungFuFlightArc),RhythmConfig.KungFuAirWidth,1,1-up);
            double dim = Motion.Clamp((time-PressTime)/RhythmConfig.KungFuPathFadeSeconds);
            if (double.IsNaN(dim)) dim = 0;
            double waitingWidth = RhythmConfig.KungFuAirWidth+(RhythmConfig.KungFuWaitingWidth-RhythmConfig.KungFuAirWidth)*dim;
            double waitingAlpha = 1+(RhythmConfig.KungFuWaitingAlpha-1)*dim;
            if (time < t.PathAppearTime)
                return new FinaleFoodFrame(dim > 0 ? FinaleFoodPlace.Waiting : FinaleFoodPlace.Air,air,waitingWidth,waitingAlpha,0);
            if (time < food.CatchTime)
            {
                double p = Ease(Motion.Clamp((BeatAt(time)-BeatAt(t.PathAppearTime))/RhythmConfig.KungFuPlaceBeats));
                return new FinaleFoodFrame(FinaleFoodPlace.Path,Mix(air,food.PathPlace,p),
                    waitingWidth+(RhythmConfig.KungFuPathWidth-waitingWidth)*p,waitingAlpha+(1-waitingAlpha)*p,0);
            }
            double flight = Motion.Clamp((time-food.CatchTime)/RhythmConfig.KungFuCatchSeconds);
            if (time < ServeTime) return new FinaleFoodFrame(FinaleFoodPlace.Stack,
                Motion.Arc(food.PathPlace,Stacked(food,time),Ease(flight),RhythmConfig.KungFuFlightArc*(flight < 1 ? 1 : 0)),
                RhythmConfig.KungFuPathWidth+(RhythmConfig.KungFuStackWidth-RhythmConfig.KungFuPathWidth)*flight,1,flight);
            double served = Motion.Clamp((time-ServeTime)/RhythmConfig.KungFuServeSeconds);
            var from = Stacked(food,ServeTime);
            if (food.TablePlace < 0)
                return new FinaleFoodFrame(served < 1 ? FinaleFoodPlace.Table : FinaleFoodPlace.Gone,
                    Motion.Arc(from,(RhythmConfig.KungFuX,table[0].y),served,RhythmConfig.KungFuFlightArc),RhythmConfig.KungFuStackWidth,1-served,1-served,served);
            return new FinaleFoodFrame(FinaleFoodPlace.Table,Motion.Arc(from,table[food.TablePlace],served,RhythmConfig.KungFuFlightArc),
                RhythmConfig.KungFuStackWidth,1,1-served,served);
        }
    }
}
