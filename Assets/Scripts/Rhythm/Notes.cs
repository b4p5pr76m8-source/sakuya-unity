#nullable enable
namespace Sakuya.Rhythm
{
    public enum NoteKind { Tap, Hold, Watch, Bonus }
    public enum NoteStatus { Pending, Holding, Hit, Missed, Waiting, Removed }

    public sealed class Note
    {
        public int Id;
        public NoteKind Kind;
        public double X, Y;
        public double CloseTime;
        public double HoldSeconds;
        public NoteStatus Status;
        public Judgement? Result;
        public int TroubleId;
        public double AppearTime;
        internal int HoldingPointerId;
        internal int FeverIndex = -1;
    }
}
