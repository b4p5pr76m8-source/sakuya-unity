#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Rhythm
{
    public enum TimeStopKind { Small, Large, Tower }

    public sealed class TimeStop
    {
        public TimeStopKind Kind { get; }
        public bool IsFinale { get; }
        public double TargetBeat { get; }
        public int ShowcaseIndex { get; }
        public double StartTime { get; internal set; } = double.PositiveInfinity;
        public double StartBeat { get; internal set; }
        public double CutInEndTime { get; internal set; }
        public double EndTime { get; internal set; }
        public double RemovalEndTime { get; internal set; }
        public TidyPlates? Tidy { get; internal set; }
        public FeastPlates? Feast { get; internal set; }
        public MeilingTower? Tower { get; internal set; }
        public int MoodRecovery => Kind != TimeStopKind.Large ? RhythmConfig.SmallTimeStopMoodRecovery : RhythmConfig.TimeStopMoodRecovery;
        internal int KnifeCount, AutoStep;
        internal bool Recovered;
        internal TimeStop(TimeStopKind kind, double targetBeat, int showcaseIndex = -1, bool isFinale = false)
        { Kind = kind; TargetBeat = targetBeat; ShowcaseIndex = showcaseIndex; IsFinale = isFinale; }
    }

    public sealed class RhythmSession
    {
        private readonly Dictionary<int,(double x,double y)> heldPointers = new Dictionary<int,(double x,double y)>();
        private readonly List<MeilingTower> towers = new List<MeilingTower>();
        public IReadOnlyList<MeilingTower> Towers { get; }
        public NightDefinition Night { get; }
        public double LastWatchDrainTime { get; private set; } = double.NegativeInfinity;
        public MeilingFinale? KungFu { get; }
        private readonly List<FinaleEvent> finaleEvents = new List<FinaleEvent>();
        private double playedTime = double.NegativeInfinity;
        public double LastWatchBurstTime => KungFu == null ? LastTimeStopTime :
            Math.Max(LastTimeStopTime,KungFu.IsPressed ? KungFu.PressTime : double.NegativeInfinity);
        public double WatchLevel => KungFu != null && playedTime >= KungFu.EnterTime ? KungFu.WatchLevel(playedTime) : Night.UsesComboCharge ? PocketWatchPresentation.Target(HasTimeStopRight,ChargeStreak,ChargeCombo) :
            towers.Where(t => t.State != MeilingTowerState.Collapsed && !t.StopStarted).Sum(t => t.Hits)/(double)RhythmConfig.TowerNoteCount;
        private readonly List<Note> notes = new List<Note>();
        private readonly List<Trouble> troubles = new List<Trouble>();
        private readonly List<JudgeEvent> events = new List<JudgeEvent>();
        private readonly double finishTime;
        private readonly FeverSection[] fevers;
        private readonly bool[] showcaseChecked;
        private readonly ChartData chart;
        private readonly int finaleIndex, previousFinaleIndex;
        private readonly double lastNoteBeat;
        private readonly List<TimeStop> timeStops = new List<TimeStop>();
        public IReadOnlyList<TimeStop> TimeStops { get; }
        public TimeStop? PendingTimeStop { get; private set; }
        private readonly List<FinaleKnife> knives = new List<FinaleKnife>();
        private readonly List<KnifeRelease> knifeReleases = new List<KnifeRelease>();
        public IReadOnlyList<FinaleKnife> Knives { get; }
        public IReadOnlyList<KnifeRelease> KnifeReleases { get; }
        private TimeStop? Finale => timeStops.Find(f => f.ShowcaseIndex == finaleIndex && f.Kind == TimeStopKind.Large);
        public int FinaleKnifeCount => Finale?.KnifeCount ?? 0;
        public int FinaleBonus { get; private set; }
        public bool FinaleReleased { get; private set; }
        public bool FinaleDoubled => previousFinaleIndex >= 0 && timeStops.Any(f => f.Kind == TimeStopKind.Large && f.ShowcaseIndex == previousFinaleIndex);
        public double FinaleReleaseTime => Finale?.EndTime ?? double.PositiveInfinity;
        public bool IsFinaleFrozen(double time) => Finale != null && time >= Finale.CutInEndTime && time < Finale.EndTime;
        public int LastRecoveryAmount { get; private set; }
        public int ChargeCombo { get; }
        public int ChargeStreak { get; private set; }
        public bool HasTimeStopRight { get; private set; }
        public int ChargeEarnedCount { get; private set; }
        public int PinchEntryCount { get; private set; }
        public int MoodRecoveryCount { get; private set; }
        public bool IsPinch => Mood <= RhythmConfig.PinchMood;
        public double LastChargeTime { get; private set; } = double.NegativeInfinity;
        public double LastPinchTime { get; private set; } = double.NegativeInfinity;
        public double LastRecoveryTime { get; private set; } = double.NegativeInfinity;
        public double RecoverySmileEndTime { get; private set; } = double.NegativeInfinity;
        public bool IsRecoverySmile(double time) => time >= LastRecoveryTime && time < RecoverySmileEndTime;
        public double LastTimeStopTime { get; private set; } = double.NegativeInfinity;
        public double CutInEndTime { get; private set; } = double.NegativeInfinity;
        public bool IsCutIn(double time)
        {
            var stop = ActiveFeverAt(time);
            return stop != null && stop.Kind == TimeStopKind.Large && time < stop.CutInEndTime;
        }
        public bool IsNowWindow(double time) => PendingTimeStop != null &&
            time >= BeatMath.BeatToSeconds(chart,PendingTimeStop.TargetBeat) - RhythmConfig.MissWindow &&
            time <= BeatMath.BeatToSeconds(chart,PendingTimeStop.TargetBeat + RhythmConfig.NowWindowBeats);
        public double AnticipationProgress(double time)
        {
            var pending = PendingTimeStop;
            if (pending == null || pending.Kind != TimeStopKind.Large) return 0;
            return Motion.Clamp((BeatMath.SecondsToBeat(chart,time) - pending.TargetBeat + RhythmConfig.AnticipationBeats) / RhythmConfig.AnticipationBeats);
        }
        public bool IsAnticipating(double time) => HasTimeStopRight && time >= LastChargeTime &&
            (PendingTimeStop == null || time <= BeatMath.BeatToSeconds(chart,PendingTimeStop.TargetBeat));
        public int TimeStopCount { get; private set; }
        public double Accuracy => PerfectCount + GoodCount + MissCount == 0 ? 0 :
            (PerfectCount + GoodCount * RhythmConfig.GoodAccuracyWeight) / (PerfectCount + GoodCount + MissCount);
        public Rank? FinalRank => !Finished || Failed ? (Rank?)null :
            Accuracy >= RhythmConfig.RankS ? Rank.S : Accuracy >= RhythmConfig.RankA ? Rank.A :
            Accuracy >= RhythmConfig.RankB ? Rank.B : Rank.C;

        public TimeStop? ActiveFeverAt(double songTime)
        {
            for (int i = 0; i < timeStops.Count; i++)
                if (songTime >= timeStops[i].StartTime && songTime < timeStops[i].EndTime) return timeStops[i];
            return null;
        }
        public bool IsFrozen(double songTime) => ActiveFeverAt(songTime) != null;

        // Monotonic presentation clock for tails and reactions. New troubles still use song time.
        public double WorldTime(double songTime)
        {
            double result = songTime;
            foreach (var stop in timeStops)
                result -= Math.Max(0,Math.Min(songTime,stop.EndTime) - stop.StartTime);
            return result;
        }
        public double TroubleTime(double songTime) => ActiveFeverAt(songTime)?.StartTime ?? songTime;
        public int Seed { get; }
        public IReadOnlyList<Note> Notes { get; }
        public IReadOnlyList<Trouble> Troubles { get; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Mood { get; private set; } = RhythmConfig.InitialMood;
        public int PerfectCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }
        public bool Failed { get; private set; }
        public bool Finished { get; private set; }
        // Infinity means no bow is currently available. Future scheduled/active stops
        // must finish before this can become a usable presentation timestamp.
        public double BowStartTime
        {
            get
            {
                if (Failed || PendingTimeStop != null || (KungFu != null && !KungFu.Climaxed)) return double.PositiveInfinity;
                double start = BeatMath.BeatToSeconds(chart,chart.lengthBeats-Night.BowBeats);
                foreach (var note in notes)
                    start = Math.Max(start,Math.Max(note.CloseTime+RhythmConfig.MissWindow,
                        note.CloseTime+note.HoldSeconds));
                foreach (var stop in timeStops)
                {
                    if (!stop.Recovered) return double.PositiveInfinity;
                    start = Math.Max(start,BeatMath.BeatToSeconds(chart,
                        BeatMath.SecondsToBeat(chart,stop.EndTime)+RhythmConfig.FeastServeBeats));
                }
                return start < finishTime ? start : double.PositiveInfinity;
            }
        }
        public bool IsBowing(double time)
        {
            if (Failed || time < BowStartTime || time >= finishTime) return false;
            // MissWindow includes its final instant. Resolve that input/timeout
            // before hiding gameplay, so no judgement changes during the bow.
            foreach (var note in notes)
                if (note.Status == NoteStatus.Pending || note.Status == NoteStatus.Holding) return false;
            return true;
        }

        public RhythmSession(ChartData chart,int seed,NightDefinition night) : this(chart,seed,night.ChargeCombo,night) { }
        public RhythmSession(ChartData chart, int seed, int chargeCombo = RhythmConfig.DefaultChargeCombo, NightDefinition? night = null)
        {
            Night = night ?? NightCatalog.All[0];
            Towers = towers.AsReadOnly();
            if (chargeCombo <= 0) throw new ArgumentOutOfRangeException(nameof(chargeCombo));
            this.chart = chart; ChargeCombo = chargeCombo;
            Seed = seed;
            Knives = knives.AsReadOnly();
            KnifeReleases = knifeReleases.AsReadOnly();
            int[] orderedFevers = Enumerable.Range(0,chart.fevers.Length).OrderBy(i => chart.fevers[i].beat).ToArray();
            finaleIndex = orderedFevers.Length == 0 ? -1 : orderedFevers[orderedFevers.Length - 1];
            previousFinaleIndex = orderedFevers.Length < 2 ? -1 : orderedFevers[orderedFevers.Length - 2];
            Notes = notes.AsReadOnly();
            Troubles = troubles.AsReadOnly();
            finishTime = BeatMath.BeatToSeconds(chart, chart.lengthBeats);
            fevers = chart.fevers;
            showcaseChecked = new bool[fevers.Length];
            TimeStops = timeStops.AsReadOnly();
            lastNoteBeat = chart.events.Where(e => e.kind == "dish" || e.kind == "cirno")
                .Select(e => e.beat).DefaultIfEmpty(double.NegativeInfinity).Max();
            foreach (ChartEvent item in chart.events)
            {
                if (item.kind != "dish" && item.kind != "cirno" && item.kind != "bonus")
                    throw new ArgumentException("Unknown chart event kind.", nameof(chart));
                if (item.kind == "bonus")
                {
                    int section = Array.FindIndex(fevers, f => item.beat >= f.beat &&
                        item.beat < f.beat + RhythmConfig.FeverSectionBeats);
                    if (section < 0) throw new ArgumentException("Bonus outside any fever section.", nameof(chart));
                    continue;
                }
                bool hold = item.kind == "cirno";
                int id = notes.Count;
                double close = BeatMath.BeatToSeconds(chart, item.beat);
                double holdEnd = BeatMath.BeatToSeconds(chart, item.beat + RhythmConfig.HoldBeats);
                double x = hold ? RhythmConfig.TasselX : item.x;
                double y = hold ? RhythmConfig.TasselY : item.y;
                notes.Add(new Note
                {
                    Id = id, TroubleId = troubles.Count, Kind = hold ? NoteKind.Hold : NoteKind.Tap,
                    X = x, Y = y, CloseTime = close, HoldSeconds = hold ? holdEnd - close : 0,
                    AppearTime = BeatMath.BeatToSeconds(chart, item.beat - RhythmConfig.NoteLeadBeats)
                });
                troubles.Add(new Trouble
                {
                    Id = troubles.Count, Kind = item.kind, CloseTime = close, TargetX = x, TargetY = y,
                    BeatSeconds = BeatMath.BeatSecondsAt(chart, item.beat),
                    StartTime = BeatMath.BeatToSeconds(chart, item.beat - (hold ? RhythmConfig.NoteLeadBeats : RhythmConfig.DishLeadBeats)),
                    StumbleTime = BeatMath.BeatToSeconds(chart, item.beat - RhythmConfig.StumbleLeadBeats),
                    HoldEndTime = holdEnd,
                    FrostEndTime = BeatMath.BeatToSeconds(chart, item.beat + RhythmConfig.FrostBeats)
                });
            }
            foreach (var section in (chart.towers ?? Array.Empty<TowerSection>()).OrderBy(t => t.beat))
            {
                var tower = new MeilingTower(chart,section,towers.Count,notes.Count);
                towers.Add(tower); notes.AddRange(tower.Notes);
            }
            if (chart.meilingFinale != null && chart.meilingFinale.beat > 0) KungFu = new MeilingFinale(chart);
            if (towers.Count > 0)
            {
                notes.Sort((a,b) => a.CloseTime.CompareTo(b.CloseTime));
                for (int i=0;i<notes.Count;i++) notes[i].Id = i;
            }
        }

        // Input batches must arrive in successive song-time order; ties preserve caller order.
        public void Step(double playTime, IReadOnlyList<PointerEvent> inputs)
        {
            foreach (PointerEvent input in inputs.OrderBy(i => i.Time))
            {
                var scheduledBeforeInput = PendingTimeStop;
                Advance(input.Time,false);
                if (input.Phase == PointerPhase.Up) heldPointers.Remove(input.PointerId);
                else heldPointers[input.PointerId] = (input.X,input.Y);
                foreach (var tower in towers) tower.RememberPointers(input.Time,heldPointers.Values);
                KungFu?.RememberPointers(input.Time,heldPointers.Values);
                // At an exact sample tie, consume this input first. Equal-time inputs keep
                // caller order, including when successive batches divide that sequence.
                Advance(input.Time);
                if (Failed) break;
                if (IsBowing(input.Time)) continue;
                if (input.Phase == PointerPhase.Up)
                {
                    foreach (Note note in notes)
                    {
                        if (note.Status == NoteStatus.Holding && note.HoldingPointerId == input.PointerId)
                        {
                            Complete(note, Judgement.Miss, input.Time);
                            if (Failed) break;
                        }
                    }
                    continue;
                }
                if (input.Phase != PointerPhase.Down) continue;
                if (scheduledBeforeInput != null && scheduledBeforeInput.StartTime == input.Time) continue;
                if (KungFu != null && input.Time >= KungFu.EnterTime)
                {
                    // The same press can keep holding as the tracing finger.
                    if (KungFu.IsNowWindow(input.Time)) finaleEvents.Add(KungFu.Press(input.Time));
                    continue;
                }
                if (IsNowWindow(input.Time))
                {
                    StartFever(input.Time);
                    continue;
                }
                var activeSmall = ActiveFeverAt(input.Time);
                if (activeSmall != null && activeSmall.Kind == TimeStopKind.Small)
                {
                    if (activeSmall.Tidy!.CollectNearest(input.X,input.Y,input.Time)) Score += RhythmConfig.TidyScore;
                    continue;
                }
                if (activeSmall?.Kind == TimeStopKind.Tower || IsCutIn(input.Time)) continue;
                int knifeSection = FrozenWorldSection(input.Time);
                if (knifeSection >= 0)
                {
                    AddKnife(knifeSection,input.X,input.Y,input.Time,false);
                    continue;
                }
                Note? target = null;
                foreach (Note note in notes)
                {
                    double radius = RhythmConfig.HitRadius;
                    double dx = input.X - note.X, dy = input.Y - note.Y;
                    if (note.Tower != null && note.TowerIndex > 0) continue;
                    if (note.Status != NoteStatus.Pending ||
                        dx * dx + dy * dy > radius * radius ||
                        Judge.Of(input.Time - note.CloseTime) == null) continue;
                    if (target == null || note.CloseTime < target.CloseTime) target = note;
                }
                if (target == null) continue;
                Judgement result = Judge.Of(input.Time - target.CloseTime)!.Value;
                if (target.Kind == NoteKind.Hold && result != Judgement.Miss)
                {
                    events.Add(new JudgeEvent(target.Id,result,target.X,target.Y,JudgeEventKind.HoldStarted));
                    target.Status = NoteStatus.Holding;
                    target.Result = result;
                    target.HoldingPointerId = input.PointerId;
                    troubles[target.TroubleId].IsHolding = true;
                }
                else Complete(target, result, input.Time);
            }
            Advance(playTime);
            playedTime = playTime;
            if (playTime >= finishTime) Finished = true;
        }

        private void Advance(double time,bool includeSamples = true)
        {
            // Merge automatic outcomes with the stop timeline. Timeouts are strictly
            // after their deadline; holding completions at a tie run first.
            while (!Failed)
            {
                Note? next = null;
                double nextTime = double.PositiveInfinity;
                int nextPriority = int.MaxValue;
                foreach (Note note in notes)
                {
                    double due;
                    int priority;
                    if (note.Status == NoteStatus.Holding)
                    {
                        due = note.CloseTime + note.HoldSeconds;
                        priority = 0;
                    }
                    else if (note.Status == NoteStatus.Pending)
                    {
                        if (note.Tower != null && note.TowerIndex > 0) continue;
                        due = note.CloseTime + RhythmConfig.MissWindow;
                        priority = 2;
                        if (time <= due) continue;
                    }
                    else continue;
                    if (due > time) continue;
                    if (due < nextTime || (due == nextTime && priority < nextPriority))
                    {
                        next = note; nextTime = due; nextPriority = priority;
                    }
                }
                // Showcase eligibility and automatic starts are part of this same timeline.
                int showcase = -1;
                double showcaseTime = double.PositiveInfinity;
                for (int i = 0; i < fevers.Length; i++)
                {
                    double due = BeatMath.BeatToSeconds(chart,fevers[i].beat - RhythmConfig.AnticipationBeats);
                    if (!showcaseChecked[i] && due <= time && due < showcaseTime)
                    { showcase = i; showcaseTime = due; }
                }
                double automaticTime = PendingTimeStop == null ? double.PositiveInfinity :
                    BeatMath.BeatToSeconds(chart,PendingTimeStop.TargetBeat + RhythmConfig.NowWindowBeats);
                int recovery = timeStops.FindIndex(f => !f.Recovered && f.EndTime <= time);
                double recoveryTime = recovery < 0 ? double.PositiveInfinity : timeStops[recovery].EndTime;
                var towerStart = towers.Where(t => t.State == MeilingTowerState.Supported && !t.StopStarted && t.FreezeTime <= time)
                    .OrderBy(t => t.FreezeTime).FirstOrDefault();
                double towerTime = towerStart?.FreezeTime ?? double.PositiveInfinity;
                var sampleTower = towers.OrderBy(t => t.NextSampleTime).FirstOrDefault();
                double sampleTime = sampleTower?.NextSampleTime ?? double.PositiveInfinity;
                if (sampleTime > time || (!includeSamples && sampleTime == time)) sampleTime = double.PositiveInfinity;
                double finaleTime = KungFu?.NextTime ?? double.PositiveInfinity;
                if (finaleTime > time || (!includeSamples && finaleTime == time)) finaleTime = double.PositiveInfinity;
                double boundary = Math.Min(finaleTime,Math.Min(sampleTime,Math.Min(towerTime,Math.Min(nextTime,Math.Min(showcaseTime,Math.Min(automaticTime,recoveryTime))))));
                if (AdvanceAutoTidy(time,boundary)) continue;
                if (AdvanceAutoKnife(time,boundary)) continue;
                // Holds completing exactly at an eligibility boundary earn the right first.
                if (next != null && nextPriority == 0 && nextTime == boundary)
                { Complete(next,next.Result!.Value,nextTime); continue; }
                if (towerStart != null && towerTime == boundary)
                {
                    towerStart.StopStarted = true;
                    var towerStop = new TimeStop(TimeStopKind.Tower,towerStart.Beat+RhythmConfig.TowerStopBeat)
                    { Tower = towerStart, StartTime = towerTime, StartBeat = towerStart.Beat+RhythmConfig.TowerStopBeat,
                        CutInEndTime = towerTime, EndTime = towerStart.ResumeTime, RemovalEndTime = towerStart.ResumeTime };
                    timeStops.Add(towerStop); TimeStopCount++; LastTimeStopTime = CutInEndTime = towerTime;
                    continue;
                }
                if (showcase >= 0 && showcaseTime == boundary)
                {
                    showcaseChecked[showcase] = true;
                    if (HasTimeStopRight && PendingTimeStop == null && fevers[showcase].beat + RhythmConfig.NowWindowBeats <= lastNoteBeat)
                        PendingTimeStop = CreateLargeStop(fevers[showcase].beat,showcase);
                    continue;
                }
                if (PendingTimeStop != null && automaticTime <= time && automaticTime == boundary)
                { StartFever(automaticTime); continue; }
                if (recovery >= 0 && recoveryTime == boundary)
                {
                    var stop = timeStops[recovery]; stop.Recovered = true;
                    bool finale = stop.Kind == TimeStopKind.Large && stop.ShowcaseIndex == finaleIndex;
                    if (finale)
                    {
                        FinaleReleased = true;
                        FinaleBonus = stop.KnifeCount * RhythmConfig.FinaleKnifeBonus *
                            (FinaleDoubled ? RhythmConfig.FinaleBonusMultiplier : 1);
                        Score += FinaleBonus;
                    }
                    if (stop.Kind == TimeStopKind.Large)
                        knifeReleases.Add(new KnifeRelease(recovery,recoveryTime,stop.KnifeCount,finale ? FinaleBonus : 0,finale));
                    if (stop.Tower != null) Score += stop.Tower.Plates * RhythmConfig.TowerPlateScore;
                    LastRecoveryAmount = stop.MoodRecovery;
                    Mood = Math.Min(RhythmConfig.InitialMood,Mood + LastRecoveryAmount);
                    MoodRecoveryCount++; LastRecoveryTime = recoveryTime;
                    RecoverySmileEndTime = BeatMath.BeatToSeconds(chart,BeatMath.SecondsToBeat(chart,recoveryTime) + (stop.Kind == TimeStopKind.Large ? RhythmConfig.FeastServeBeats : RhythmConfig.RecoverySmileBeats));
                    continue;
                }
                if (sampleTower != null && !double.IsPositiveInfinity(sampleTime) && sampleTime == boundary)
                {
                    var segment = sampleTower.Sample(sampleTime,out Judgement result);
                    if (segment != null) Complete(segment,result,sampleTime);
                    continue;
                }
                if (!double.IsPositiveInfinity(finaleTime) && finaleTime == boundary)
                { AdvanceFinale(finaleTime); continue; }
                if (next == null) return;
                Complete(next, next.Status == NoteStatus.Holding ? next.Result!.Value : Judgement.Miss, nextTime);
            }
        }

        // The finale rewards points and mood only: combo, accuracy and stops stay untouched.
        private void AdvanceFinale(double time)
        {
            if (!(KungFu!.Advance(time) is FinaleEvent e)) return;
            if (e.Kind == FinaleEventKind.Caught) Score += RhythmConfig.KungFuCaughtScore;
            else if (e.Kind == FinaleEventKind.SelfCaught) Score += RhythmConfig.KungFuSelfCaughtScore;
            else if (e.Kind == FinaleEventKind.Climax)
            {
                KungFu.Bonus = RhythmConfig.KungFuBonus*(1+towers.Count(t => t.State == MeilingTowerState.Supported));
                Score += KungFu.Bonus;
                LastRecoveryAmount = RhythmConfig.KungFuMoodRecovery;
                Mood = Math.Min(RhythmConfig.InitialMood,Mood+LastRecoveryAmount);
                MoodRecoveryCount++; LastRecoveryTime = time; RecoverySmileEndTime = finishTime;
            }
            finaleEvents.Add(e);
        }

        private bool AdvanceAutoTidy(double time,double before)
        {
            foreach (var stop in timeStops)
            {
                var tidy = stop.Tidy;
                if (tidy == null || tidy.AutoStep >= RhythmConfig.TidyPlateCount) continue;
                double due = tidy.AutoTime(tidy.AutoStep);
                if (due > time || due > before) continue;
                if (tidy.AdvanceAutomatic()) Score += RhythmConfig.TidyScore;
                return true;
            }
            return false;
        }

        private int FrozenWorldSection(double time)
        {
            for (int i = 0; i < timeStops.Count; i++)
                if (timeStops[i].Kind == TimeStopKind.Large && time >= timeStops[i].CutInEndTime && time < timeStops[i].EndTime) return i;
            return -1;
        }

        // Automatic throws share the same ordered timeline as note outcomes and recovery.
        private bool AdvanceAutoKnife(double time, double before)
        {
            int section = -1;
            double due = double.PositiveInfinity;
            for (int i = 0; i < timeStops.Count; i++)
            {
                var stop = timeStops[i];
                if (stop.Feast == null || stop.AutoStep >= RhythmConfig.FeastPlateCount) continue;
                double candidate = stop.Feast.AutoTime(stop.AutoStep);
                if (candidate <= time && candidate <= before && candidate < due)
                { section = i; due = candidate; }
            }
            if (section < 0) return false;
            var active = timeStops[section];
            int target = active.Feast!.AutomaticTarget(active.AutoStep++);
            if (target >= 0)
            {
                var p = active.Feast.AirPosition(target,due);
                AddKnife(section,p.x,p.y,due,true,target);
            }
            return true;
        }

        private bool AddKnife(int section, double x, double y, double time, bool automatic, int target = -1)
        {
            var stop = timeStops[section];
            if (stop.Kind != TimeStopKind.Large || stop.KnifeCount >= RhythmConfig.MaxKnives) return false;
            var feast = stop.Feast!;
            if (target < 0) target = feast.Nearest(x,y,time);
            if (target >= 0)
            {
                var p = feast.AirPosition(target,time); x = p.x; y = p.y;
                feast.Hit(target,time,automatic);
            }
            knives.Add(FinaleKnife.At(x,y,time,section,stop.EndTime,automatic,
                stop.IsFinale,target));
            stop.KnifeCount++;
            Score += RhythmConfig.KnifeScore;
            return true;
        }

        private TimeStop CreateLargeStop(double beat,int showcase)
        {
            var stop = new TimeStop(TimeStopKind.Large,beat,showcase,showcase == finaleIndex);
            stop.Feast = new FeastPlates(chart,stop,troubles);
            return stop;
        }

        private void ScheduleSmall(double time)
        {
            double beat = BeatMath.SecondsToBeat(chart,time);
            double earliest = beat + RhythmConfig.NowLeadBeats;
            foreach (var stop in timeStops)
                if (time < stop.EndTime)
                    earliest = Math.Max(earliest,BeatMath.SecondsToBeat(chart,stop.EndTime + RhythmConfig.MissWindow));
            double target = Math.Ceiling(earliest / RhythmConfig.BeatsPerBar) * RhythmConfig.BeatsPerBar;
            int showcase = -1;
            for (int i = 0; i < fevers.Length; i++)
                if (fevers[i].beat > beat && (showcase < 0 || fevers[i].beat < fevers[showcase].beat))
                    showcase = i;
            double skippedShowcase = double.NegativeInfinity;
            if (showcase >= 0 && beat >= fevers[showcase].beat - RhythmConfig.AnticipationBeats - RhythmConfig.BeatTolerance)
            {
                double showcaseBeat = fevers[showcase].beat;
                if (beat <= showcaseBeat - RhythmConfig.NowLeadBeats + RhythmConfig.BeatTolerance &&
                    showcaseBeat + RhythmConfig.NowWindowBeats <= lastNoteBeat)
                { PendingTimeStop = CreateLargeStop(showcaseBeat,showcase); return; }
                // Too late (or too near the song end) for this showcase: use a later bar.
                skippedShowcase = showcaseBeat;
                target = Math.Max(target,(Math.Floor(showcaseBeat / RhythmConfig.BeatsPerBar) + 1) * RhythmConfig.BeatsPerBar);
            }
            if (target > lastNoteBeat) return;
            double nextShowcase = fevers.Where(f => f.beat > Math.Max(beat,skippedShowcase))
                .Select(f => f.beat).DefaultIfEmpty(double.PositiveInfinity).Min();
            // The small stop always resumes at T + 4, including automatic starts.
            if (target + RhythmConfig.SmallStopBeats +
                RhythmConfig.FeverRecoveryBeats > nextShowcase - RhythmConfig.AnticipationBeats) return;
            PendingTimeStop = new TimeStop(TimeStopKind.Small,target);
            PendingTimeStop.Tidy = new TidyPlates(chart,PendingTimeStop,troubles);
        }

        private void StartFever(double time)
        {
            var stop = PendingTimeStop!;
            PendingTimeStop = null;
            stop.StartTime = time; stop.StartBeat = BeatMath.SecondsToBeat(chart,time);
            stop.CutInEndTime = stop.Kind == TimeStopKind.Small ? time :
                BeatMath.BeatToSeconds(chart,stop.StartBeat + RhythmConfig.FeverCutInBeats);
            double endBeat = stop.Kind == TimeStopKind.Small ? stop.TargetBeat + RhythmConfig.SmallStopBeats :
                stop.StartBeat + RhythmConfig.FeverCutInBeats + RhythmConfig.FeverFrozenBeats;
            stop.EndTime = BeatMath.BeatToSeconds(chart,endBeat);
            stop.RemovalEndTime = BeatMath.BeatToSeconds(chart,endBeat + RhythmConfig.FeverRecoveryBeats);
            timeStops.Add(stop);
            TimeStopCount++;
            HasTimeStopRight = false; ChargeStreak = 0;
            LastTimeStopTime = time; CutInEndTime = stop.CutInEndTime;
            foreach (Note note in notes)
            {
                if (note.Status == NoteStatus.Pending && note.CloseTime >= time && note.CloseTime <= stop.RemovalEndTime)
                {
                    note.Status = NoteStatus.Removed;
                    if (note.TroubleId < 0) continue;
                    var trouble = troubles[note.TroubleId];
                    trouble.State = TroubleState.Removed;
                    if (trouble.StartTime <= time)
                        trouble.SmallRemoval = stop;
                }
            }
        }

        private void Complete(Note note, Judgement result, double time)
        {
            bool miss = result == Judgement.Miss;
            note.Status = miss ? NoteStatus.Missed : NoteStatus.Hit;
            note.Result = result;
            events.Add(new JudgeEvent(note.Id, result, note.X, note.Y));
            Trouble? trouble = note.TroubleId < 0 ? null : troubles[note.TroubleId];
            if (trouble != null)
            {
                trouble.State = miss ? TroubleState.Failed : TroubleState.Resolved;
                trouble.IsHolding = false;
            }
            note.Tower?.Judge(note,miss,time);
            if (miss)
            {
                MissCount++;
                Combo = 0; ChargeStreak = 0;
                bool wasPinch = IsPinch;
                int penalty = trouble?.Kind == "cirno" ? RhythmConfig.CirnoMissPenalty : RhythmConfig.DishMissPenalty;
                if (note.Tower?.State == MeilingTowerState.Collapsed)
                { penalty += RhythmConfig.TowerCollapsePenalty; LastWatchDrainTime = time; }
                Mood = Math.Max(0, Mood - penalty);
                if (!wasPinch && IsPinch) { PinchEntryCount++; LastPinchTime = time; }
                Failed = Mood == 0;
            }
            else
            {
                if (Night.UsesComboCharge) ChargeStreak = Math.Min(ChargeCombo, ChargeStreak + 1);
                if (Night.UsesComboCharge && !HasTimeStopRight && ChargeStreak == ChargeCombo)
                { HasTimeStopRight = true; ChargeEarnedCount++; LastChargeTime = time; ScheduleSmall(time); }
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                Score += result == Judgement.Perfect ? RhythmConfig.PerfectScore : RhythmConfig.GoodScore;
                if (result == Judgement.Perfect) PerfectCount++; else GoodCount++;
            }
        }

        public IReadOnlyList<FinaleEvent> TakeFinaleEvents()
        {
            FinaleEvent[] result = finaleEvents.ToArray();
            finaleEvents.Clear();
            return result;
        }

        public IReadOnlyList<JudgeEvent> TakeEvents()
        {
            JudgeEvent[] result = events.ToArray();
            events.Clear();
            return result;
        }
    }
}
