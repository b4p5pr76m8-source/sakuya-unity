#nullable enable
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    // Time-stamped finger positions: a question about any past instant has one answer,
    // however the frames were divided.
    internal static class PointerTrail
    {
        public static bool IsNear(List<(double time,(double x,double y)[] points)> history,double time,(double x,double y) target)
        {
            int lo = 0, hi = history.Count;
            while (lo < hi)
            {
                int mid = lo+(hi-lo)/2;
                if (history[mid].time <= time) lo = mid+1; else hi = mid;
            }
            if (lo == 0) return false;
            foreach (var p in history[lo-1].points)
                if ((p.x-target.x)*(p.x-target.x)+(p.y-target.y)*(p.y-target.y)
                    <= RhythmConfig.TowerTrackRadius*RhythmConfig.TowerTrackRadius+RhythmConfig.TowerDistanceToleranceSquared) return true;
            return false;
        }
    }
}
