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
        private readonly bool[] frozen;
        public int FeverGauge { get; private set; }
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

        public RhythmSession(ChartData chart, int seed)
        {
            Seed = seed;
            Notes = notes.AsReadOnly();
            Troubles = troubles.AsReadOnly();
            finishTime = BeatMath.BeatToSeconds(chart, chart.lengthBeats);
            fevers = chart.fevers;
            feverStarts = fevers.Select(f => BeatMath.BeatToSeconds(chart, f.beat)).ToArray();
            feverEnds = fevers.Select(f => BeatMath.BeatToSeconds(chart, f.beat + RhythmConfig.FeverSectionBeats)).ToArray();
            frozen = new bool[fevers.Length];
            foreach (ChartEvent item in chart.events)
            {
                if (item.kind != "dish" && item.kind != "cirno" && item.kind != "bonus")
                    throw new ArgumentException("Unknown chart event kind.", nameof(chart));
                if (item.kind == "bonus")
                {
                    int section = Array.FindIndex(fevers, f => item.beat >= f.beat &&
                        item.beat < f.beat + RhythmConfig.FeverSectionBeats);
                    if (section < 0) throw new ArgumentException("Bonus outside any fever section.", nameof(chart));
                    notes.Add(new Note
                    {
                        Id = notes.Count, TroubleId = -1, Kind = NoteKind.Bonus, Status = NoteStatus.Waiting,
                        FeverIndex = section, X = item.x, Y = item.y,
                        CloseTime = BeatMath.BeatToSeconds(chart, item.beat),
                        AppearTime = BeatMath.BeatToSeconds(chart, Math.Max(item.beat - RhythmConfig.BonusLeadBeats,
                            fevers[section].beat + RhythmConfig.FeverCutInBeats))
                    });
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
                            Complete(note, Judgement.Miss);
                            if (Failed) break;
                        }
                    }
                    continue;
                }
                Note? target = null;
                foreach (Note note in notes)
                {
                    double radius = note.Kind == NoteKind.Watch ? RhythmConfig.WatchHitRadius :
                        note.Kind == NoteKind.Bonus ? RhythmConfig.BonusHitRadius : RhythmConfig.HitRadius;
                    double dx = input.X - note.X, dy = input.Y - note.Y;
                    if (note.Status != NoteStatus.Pending ||
                        (note.Kind == NoteKind.Bonus && input.Time < note.AppearTime) ||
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
                else Complete(target, result);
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
                if (next == null) return;
                if (next.Status == NoteStatus.Waiting)
                {
                    next.Status = FeverGauge == RhythmConfig.FeverGaugeMax ? NoteStatus.Pending : NoteStatus.Removed;
                    if (next.Status == NoteStatus.Removed) RemoveBonus(next.FeverIndex);
                }
                else Complete(next, next.Status == NoteStatus.Holding ? next.Result!.Value : Judgement.Miss);
            }
        }

        private void RemoveBonus(int section)
        {
            foreach (Note note in notes)
                if (note.Kind == NoteKind.Bonus && note.FeverIndex == section) note.Status = NoteStatus.Removed;
        }

        private void StartFever(int section)
        {
            frozen[section] = true;
            TimeStopCount++;
            FeverGauge = 0;
            foreach (Note note in notes)
            {
                if (note.Kind == NoteKind.Bonus && note.FeverIndex == section)
                    note.Status = NoteStatus.Pending;
                else if ((note.Kind == NoteKind.Tap || note.Kind == NoteKind.Hold) &&
                    note.Status == NoteStatus.Pending && note.CloseTime >= feverStarts[section] &&
                    note.CloseTime < feverEnds[section])
                {
                    note.Status = NoteStatus.Removed;
                    troubles[note.TroubleId].State = TroubleState.Removed;
                }
            }
        }

        private void Complete(Note note, Judgement result)
        {
            bool miss = result == Judgement.Miss;
            note.Status = miss ? NoteStatus.Missed : NoteStatus.Hit;
            note.Result = result;
            events.Add(new JudgeEvent(note.Id, result, note.X, note.Y));
            if (note.Kind == NoteKind.Watch)
            {
                if (miss) RemoveBonus(note.FeverIndex); else StartFever(note.FeverIndex);
                return;
            }
            if (note.Kind == NoteKind.Bonus)
            {
                if (!miss) Score += RhythmConfig.BonusScore * (result == Judgement.Perfect ?
                    RhythmConfig.BonusPerfectMultiplier : RhythmConfig.BonusGoodMultiplier);
                return;
            }
            Trouble trouble = troubles[note.TroubleId];
            trouble.State = miss ? TroubleState.Failed : TroubleState.Resolved;
            trouble.IsHolding = false;
            if (miss)
            {
                MissCount++;
                Combo = 0;
                Mood = Math.Max(0, Mood - (trouble.Kind == "dish" ? RhythmConfig.DishMissPenalty : RhythmConfig.CirnoMissPenalty));
                Failed = Mood == 0;
            }
            else
            {
                FeverGauge = Math.Min(RhythmConfig.FeverGaugeMax, FeverGauge + 1);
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
