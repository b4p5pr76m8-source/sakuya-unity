#nullable enable
namespace Sakuya.Rhythm
{
    public enum PointerPhase { Down, Up, Move }

    public readonly struct PointerEvent
    {
        public readonly int PointerId;
        public readonly PointerPhase Phase;
        public readonly double X, Y, Time;
        public PointerEvent(int pointerId, PointerPhase phase, double x, double y, double time)
        {
            PointerId = pointerId; Phase = phase; X = x; Y = y; Time = time;
        }
    }

    public enum JudgeEventKind { Completed, HoldStarted }

    public readonly struct JudgeEvent
    {
        public readonly int NoteId;
        public readonly JudgeEventKind Kind;
        public readonly Judgement Result;
        public readonly double X, Y;
        public JudgeEvent(int noteId, Judgement result, double x, double y, JudgeEventKind kind = JudgeEventKind.Completed)
        {
            Kind = kind; NoteId = noteId; Result = result; X = x; Y = y;
        }
    }
}
