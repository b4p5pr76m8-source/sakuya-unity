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
        public int TroubleId = -1;
        public MeilingTower? Tower { get; internal set; }
        public int TowerIndex { get; internal set; }
        public double AppearTime;
        internal int HoldingPointerId;
    }
}
