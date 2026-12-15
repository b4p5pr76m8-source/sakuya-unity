#nullable enable
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    internal static class StopPlateMotion
    {
        internal static (bool left,bool right) FairySides(IReadOnlyList<Trouble> troubles,double start,double end)
        {
            // Reserve charted trouble tails once, so later judgements cannot pop fairies in or out.
            bool left = true, right = true;
            foreach (var t in troubles)
            {
                if (t.State == TroubleState.Removed) continue;
                double visibleEnd = t.CloseTime + RhythmConfig.MissWindow + RhythmConfig.PunishmentSeconds +
                    (t.Kind == "cirno" ? t.BeatSeconds*RhythmConfig.HoldBeats : 0);
                if (t.StartTime > end || visibleEnd < start) continue;
                if (t.Kind == "cirno" || t.FacesRight) left = false; else right = false;
            }
            return (left,right);
        }
        internal static (double x,double y) Air((double x,double y) target,double elapsedBeats,bool left,double leftX,double rightX)
        {
            if (elapsedBeats < RhythmConfig.TidyLaunchBeats)
            {
                var hand = (left ? leftX+RhythmConfig.FairyHandForward : rightX-RhythmConfig.FairyHandForward,
                    RhythmConfig.FloorY-RhythmConfig.FairyHandHeight);
                return Motion.Arc(hand,target,elapsedBeats/RhythmConfig.TidyLaunchBeats,RhythmConfig.TidyLaunchArc);
            }
            return (target.x,target.y+Motion.Float(elapsedBeats-RhythmConfig.TidyLaunchBeats,
                RhythmConfig.TidyDriftBeats)*RhythmConfig.TidyDriftPixels);
        }
        internal static double DistanceSquared((double x,double y) p,double x,double y) =>
            (p.x-x)*(p.x-x)+(p.y-y)*(p.y-y);
        internal static double Alpha(double time,double fadeTime) => 1-Motion.Clamp((time-fadeTime)/RhythmConfig.TidyFadeSeconds);
    }
}
