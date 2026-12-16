#nullable enable
namespace Sakuya.Rhythm
{
    public sealed class HowToPager
    {
        public int PageCount { get; private set; }
        public HowToPager(int pageCount = RhythmConfig.HowToPageCount) { SetPageCount(pageCount); }
        public void SetPageCount(int pageCount)
        {
            if (pageCount <= 0) throw new System.ArgumentOutOfRangeException(nameof(pageCount));
            PageCount = pageCount; Page = 0;
        }
        public int Page { get; private set; }
        public bool IsFirst => Page == 0;
        public bool IsLast => Page == PageCount - 1;
        public void Next() { if (!IsLast) Page++; }
        public void Prev() { if (!IsFirst) Page--; }
        public void Reset() { Page = 0; }
    }
}
