#nullable enable
namespace Sakuya.Rhythm
{
    public sealed class HowToPager
    {
        public int PageCount => RhythmConfig.HowToPageCount;
        public int Page { get; private set; }
        public bool IsFirst => Page == 0;
        public bool IsLast => Page == PageCount - 1;
        public void Next() { if (!IsLast) Page++; }
        public void Prev() { if (!IsFirst) Page--; }
        public void Reset() { Page = 0; }
    }
}
