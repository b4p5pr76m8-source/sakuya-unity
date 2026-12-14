#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Rhythm
{
    public sealed class RhythmSession
    {
        private readonly List<Note> notes = new List<Note>();
        private readonly List<Trouble> troubles = new List<Trouble>();
        private readonly List<JudgeEvent> events = new List<JudgeEvent>();
        private readonly double finishTime;
        private readonly FeverSection[] fevers;
        private readonly double[] feverStarts, feverEnds;
        private readonly bool[] frozen, recovered;
        private readonly ChartData chart;
        private readonly int finaleIndex, previousFinaleIndex;
        private readonly List<FinaleKnife> knives = new List<FinaleKnife>();
        private readonly List<KnifeRelease> knifeReleases = new List<KnifeRelease>();
        private readonly int[] knifeCounts, autoBeats, autoPositions;
        private readonly double[] lastPlayerKnifeTimes;
        public IReadOnlyList<FinaleKnife> Knives { get; }
        public IReadOnlyList<KnifeRelease> KnifeReleases { get; }
        public int FinaleKnifeCount => finaleIndex < 0 ? 0 : knifeCounts[finaleIndex];
        public int FinaleBonus { get; private set; }
        public bool FinaleReleased { get; private set; }
        public bool FinaleDoubled => previousFinaleIndex >= 0 && frozen[previousFinaleIndex];
        public double FinaleReleaseTime => finaleIndex < 0 ? double.PositiveInfinity : feverEnds[finaleIndex];
        public bool IsFinaleFrozen(double time) => finaleIndex >= 0 && frozen[finaleIndex] &&
            time >= CutInEndTime && time >= feverStarts[finaleIndex] && time < FinaleReleaseTime;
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
        public bool IsCutIn(double time) => time >= LastTimeStopTime && time < CutInEndTime;
        public double AnticipationProgress(double time)
        {
            if (!HasTimeStopRight) return 0;
            double beat = BeatMath.SecondsToBeat(chart,time);
            double progress = 0;
            for (int i = 0; i < fevers.Length; i++)
                if (!frozen[i] && beat >= fevers[i].beat - RhythmConfig.AnticipationBeats && beat <= fevers[i].beat)
                    progress = Math.Max(progress,(beat - fevers[i].beat + RhythmConfig.AnticipationBeats) / RhythmConfig.AnticipationBeats);
            return progress;
        }
        public bool IsAnticipating(double time)
        {
            if (!HasTimeStopRight) return false;
            double beat = BeatMath.SecondsToBeat(chart,time);
            return fevers.Any(f => beat >= f.beat - RhythmConfig.AnticipationBeats && beat <= f.beat);
        }
        public int TimeStopCount { get; private set; }
        public double Accuracy => PerfectCount + GoodCount + MissCount == 0 ? 0 :
            (PerfectCount + GoodCount * RhythmConfig.GoodAccuracyWeight) / (PerfectCount + GoodCount + MissCount);
        public Rank? FinalRank => !Finished || Failed ? (Rank?)null :
            Accuracy >= RhythmConfig.RankS ? Rank.S : Accuracy >= RhythmConfig.RankA ? Rank.A :
            Accuracy >= RhythmConfig.RankB ? Rank.B : Rank.C;

        public FeverSection? ActiveFeverAt(double songTime)
        {
            for (int i = 0; i < fevers.Length; i++)
                if (frozen[i] && songTime >= feverStarts[i] && songTime < feverEnds[i]) return fevers[i];
            return null;
        }

        public bool IsFrozen(double songTime) => ActiveFeverAt(songTime) != null;

        public double WorldTime(double songTime)
        {
            for (int i = 0; i < fevers.Length; i++)
                if (frozen[i] && songTime >= feverStarts[i] && songTime < feverEnds[i]) return feverStarts[i];
            return songTime;
        }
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

        public RhythmSession(ChartData chart, int seed, int chargeCombo = RhythmConfig.DefaultChargeCombo)
        {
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
            feverStarts = fevers.Select(f => BeatMath.BeatToSeconds(chart, f.beat)).ToArray();
            feverEnds = fevers.Select(f => BeatMath.BeatToSeconds(chart, f.beat + RhythmConfig.FeverSectionBeats)).ToArray();
            frozen = new bool[fevers.Length]; recovered = new bool[fevers.Length];
            knifeCounts = new int[fevers.Length]; autoBeats = new int[fevers.Length];
            autoPositions = new int[fevers.Length];
            lastPlayerKnifeTimes = Enumerable.Repeat(double.NegativeInfinity,fevers.Length).ToArray();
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
            for (int i = 0; i < fevers.Length; i++)
                notes.Add(new Note
                {
                    Id = notes.Count, TroubleId = -1, Kind = NoteKind.Watch, Status = NoteStatus.Waiting,
                    FeverIndex = i, X = RhythmConfig.WatchX, Y = RhythmConfig.WatchY,
                    CloseTime = feverStarts[i],
                    AppearTime = BeatMath.BeatToSeconds(chart, fevers[i].beat - RhythmConfig.WatchLeadBeats)
                });
        }

        // Input batches must arrive in successive song-time order; ties preserve caller order.
        public void Step(double playTime, IReadOnlyList<PointerEvent> inputs)
        {
            foreach (PointerEvent input in inputs.OrderBy(i => i.Time))
            {
                Advance(input.Time);
                if (Failed) break;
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
                int knifeSection = FrozenWorldSection(input.Time);
                if (knifeSection >= 0)
                {
                    AddKnife(knifeSection,input.X,input.Y,input.Time,false);
                    continue;
                }
                Note? target = null;
                foreach (Note note in notes)
                {
                    double radius = note.Kind == NoteKind.Watch ? RhythmConfig.WatchHitRadius : RhythmConfig.HitRadius;
                    double dx = input.X - note.X, dy = input.Y - note.Y;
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
            if (playTime >= finishTime) Finished = true;
        }

        private void Advance(double time)
        {
            // Merge automatic outcomes and appearances. A timeout is strictly after its
            // deadline, so at a tie it follows an appearance; hold completion precedes it.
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
                    else if (note.Kind == NoteKind.Watch && note.Status == NoteStatus.Waiting)
                    {
                        due = note.AppearTime;
                        priority = 1;
                    }
                    else if (note.Status == NoteStatus.Pending)
                    {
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
                // Recovery participates in the same timeline as holds, timeouts and appearances.
                int recovery = -1;
                double recoveryTime = double.PositiveInfinity;
                for (int i = 0; i < fevers.Length; i++)
                    if (frozen[i] && !recovered[i] && feverEnds[i] <= time && feverEnds[i] < recoveryTime)
                    { recovery = i; recoveryTime = feverEnds[i]; }
                if (recovery >= 0 && recoveryTime <= nextTime)
                {
                    // Earlier automatic throws must be processed before releasing the section.
                    if (AdvanceAutoKnife(time,Math.Min(nextTime,recoveryTime))) continue;
                    recovered[recovery] = true;
                    if (recovery == finaleIndex)
                    {
                        FinaleReleased = true;
                        FinaleBonus = FinaleKnifeCount * RhythmConfig.FinaleKnifeBonus *
                            (FinaleDoubled ? RhythmConfig.FinaleBonusMultiplier : 1);
                        Score += FinaleBonus;
                    }
                    knifeReleases.Add(new KnifeRelease(recovery,recoveryTime,knifeCounts[recovery],
                        recovery == finaleIndex ? FinaleBonus : 0,recovery == finaleIndex));
                    Mood = Math.Min(RhythmConfig.InitialMood,Mood + RhythmConfig.TimeStopMoodRecovery);
                    MoodRecoveryCount++; LastRecoveryTime = recoveryTime;
                    RecoverySmileEndTime = BeatMath.BeatToSeconds(chart,fevers[recovery].beat +
                        RhythmConfig.FeverSectionBeats + RhythmConfig.RecoverySmileBeats);
                    continue;
                }
                if (AdvanceAutoKnife(time,nextTime)) continue;
                if (next == null) return;
                if (next.Status == NoteStatus.Waiting)
                {
                    next.Status = HasTimeStopRight ? NoteStatus.Pending : NoteStatus.Removed;
                }
                else Complete(next, next.Status == NoteStatus.Holding ? next.Result!.Value : Judgement.Miss, nextTime);
            }
        }

        private int FrozenWorldSection(double time)
        {
            for (int i = 0; i < fevers.Length; i++)
                if (frozen[i] && time >= BeatMath.BeatToSeconds(chart,fevers[i].beat + RhythmConfig.FeverCutInBeats) &&
                    time < feverEnds[i]) return i;
            return -1;
        }

        // Automatic throws share the same ordered timeline as note outcomes and recovery.
        private bool AdvanceAutoKnife(double time, double before)
        {
            int section = -1;
            double due = double.PositiveInfinity;
            for (int i = 0; i < fevers.Length; i++)
            {
                if (!frozen[i] || autoBeats[i] >= RhythmConfig.FeverFrozenBeats) continue;
                double candidate = BeatMath.BeatToSeconds(chart,fevers[i].beat +
                    RhythmConfig.FeverCutInBeats + autoBeats[i]);
                if (candidate <= time && candidate <= before && candidate < due)
                { section = i; due = candidate; }
            }
            if (section < 0) return false;
            double previousBeat = BeatMath.BeatToSeconds(chart,fevers[section].beat +
                RhythmConfig.FeverCutInBeats + autoBeats[section] - 1);
            autoBeats[section]++;
            if (lastPlayerKnifeTimes[section] < previousBeat)
            {
                var position = RhythmConfig.AutoKnifePositions[autoPositions[section] % RhythmConfig.AutoKnifePositions.Count];
                if (AddKnife(section,position.x,position.y,due,true)) autoPositions[section]++;
            }
            return true;
        }

        private bool AddKnife(int section, double x, double y, double time, bool automatic)
        {
            if (knifeCounts[section] >= RhythmConfig.MaxKnives) return false;
            knives.Add(FinaleKnife.At(x,y,time,section,feverEnds[section],automatic,
                section == finaleIndex && FinaleDoubled));
            knifeCounts[section]++;
            if (!automatic) lastPlayerKnifeTimes[section] = time;
            Score += RhythmConfig.KnifeScore;
            return true;
        }

        private void StartFever(int section, double time)
        {
            frozen[section] = true;
            TimeStopCount++;
            HasTimeStopRight = false; ChargeStreak = 0;
            LastTimeStopTime = time;
            CutInEndTime = BeatMath.BeatToSeconds(chart,fevers[section].beat + RhythmConfig.FeverCutInBeats);
            foreach (Note note in notes)
            {
                if ((note.Kind == NoteKind.Tap || note.Kind == NoteKind.Hold) &&
                    note.Status == NoteStatus.Pending && note.CloseTime >= feverStarts[section] &&
                    note.CloseTime < feverEnds[section])
                {
                    note.Status = NoteStatus.Removed;
                    troubles[note.TroubleId].State = TroubleState.Removed;
                }
            }
        }

        private void Complete(Note note, Judgement result, double time)
        {
            bool miss = result == Judgement.Miss;
            note.Status = miss ? NoteStatus.Missed : NoteStatus.Hit;
            note.Result = result;
            events.Add(new JudgeEvent(note.Id, result, note.X, note.Y));
            if (note.Kind == NoteKind.Watch)
            {
                if (!miss) StartFever(note.FeverIndex, time);
                return;
            }
            Trouble trouble = troubles[note.TroubleId];
            trouble.State = miss ? TroubleState.Failed : TroubleState.Resolved;
            trouble.IsHolding = false;
            if (miss)
            {
                MissCount++;
                Combo = 0; ChargeStreak = 0;
                bool wasPinch = IsPinch;
                Mood = Math.Max(0, Mood - (trouble.Kind == "dish" ? RhythmConfig.DishMissPenalty : RhythmConfig.CirnoMissPenalty));
                if (!wasPinch && IsPinch) { PinchEntryCount++; LastPinchTime = time; }
                Failed = Mood == 0;
            }
            else
            {
                ChargeStreak = Math.Min(ChargeCombo, ChargeStreak + 1);
                if (!HasTimeStopRight && ChargeStreak == ChargeCombo)
                { HasTimeStopRight = true; ChargeEarnedCount++; LastChargeTime = time; }
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                Score += result == Judgement.Perfect ? RhythmConfig.PerfectScore : RhythmConfig.GoodScore;
                if (result == Judgement.Perfect) PerfectCount++; else GoodCount++;
            }
        }

        public IReadOnlyList<JudgeEvent> TakeEvents()
        {
            JudgeEvent[] result = events.ToArray();
            events.Clear();
            return result;
        }
    }
}
