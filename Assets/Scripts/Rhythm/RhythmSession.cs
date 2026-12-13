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
            foreach (ChartEvent item in chart.events)
            {
                if (item.kind != "dish" && item.kind != "cirno")
                    throw new ArgumentException("Unknown chart event kind.", nameof(chart));
                bool hold = item.kind == "cirno";
                int id = notes.Count;
                double close = BeatMath.BeatToSeconds(chart, item.beat);
                double holdEnd = BeatMath.BeatToSeconds(chart, item.beat + RhythmConfig.HoldBeats);
                double x = hold ? RhythmConfig.TasselX : item.x;
                double y = hold ? RhythmConfig.TasselY : item.y;
                notes.Add(new Note
                {
                    Id = id, TroubleId = id, Kind = hold ? NoteKind.Hold : NoteKind.Tap,
                    X = x, Y = y, CloseTime = close, HoldSeconds = hold ? holdEnd - close : 0,
                    AppearTime = BeatMath.BeatToSeconds(chart, item.beat - RhythmConfig.NoteLeadBeats)
                });
                troubles.Add(new Trouble
                {
                    Id = id, Kind = item.kind, CloseTime = close, TargetX = x, TargetY = y,
                    BeatSeconds = BeatMath.BeatSecondsAt(chart, item.beat),
                    StartTime = BeatMath.BeatToSeconds(chart, item.beat - (hold ? RhythmConfig.NoteLeadBeats : RhythmConfig.DishLeadBeats)),
                    StumbleTime = BeatMath.BeatToSeconds(chart, item.beat - RhythmConfig.StumbleLeadBeats),
                    HoldEndTime = holdEnd,
                    FrostEndTime = BeatMath.BeatToSeconds(chart, item.beat + RhythmConfig.FrostBeats)
                });
            }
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
                    double dx = input.X - note.X, dy = input.Y - note.Y;
                    if (note.Status != NoteStatus.Pending ||
                        dx * dx + dy * dy > RhythmConfig.HitRadius * RhythmConfig.HitRadius ||
                        Judge.Of(input.Time - note.CloseTime) == null) continue;
                    if (target == null || note.CloseTime < target.CloseTime) target = note;
                }
                if (target == null) continue;
                Judgement result = Judge.Of(input.Time - target.CloseTime)!.Value;
                if (target.Kind == NoteKind.Hold && result != Judgement.Miss)
                {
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
            // Resolve automatic outcomes chronologically, including when a frame spans many notes.
            foreach (Note note in notes.Where(n => n.Status == NoteStatus.Pending || n.Status == NoteStatus.Holding)
                .OrderBy(n => n.CloseTime + (n.Status == NoteStatus.Holding ? n.HoldSeconds : RhythmConfig.MissWindow)))
            {
                if (Failed) return;
                if (note.Status == NoteStatus.Pending && time > note.CloseTime + RhythmConfig.MissWindow)
                    Complete(note, Judgement.Miss);
                else if (note.Status == NoteStatus.Holding && time >= note.CloseTime + note.HoldSeconds)
                    Complete(note, note.Result!.Value);
            }
        }

        private void Complete(Note note, Judgement result)
        {
            bool miss = result == Judgement.Miss;
            note.Status = miss ? NoteStatus.Missed : NoteStatus.Hit;
            note.Result = result;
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
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                Score += result == Judgement.Perfect ? RhythmConfig.PerfectScore : RhythmConfig.GoodScore;
                if (result == Judgement.Perfect) PerfectCount++; else GoodCount++;
            }
            events.Add(new JudgeEvent(note.Id, result, note.X, note.Y));
        }

        public IReadOnlyList<JudgeEvent> TakeEvents()
        {
            JudgeEvent[] result = events.ToArray();
            events.Clear();
            return result;
        }
    }
}
