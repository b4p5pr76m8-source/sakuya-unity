#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public static class NoteVisualMath
    {
        public static double Progress(double now, double start, double end) =>
            end <= start ? 1 : Math.Max(0, Math.Min(1, (now - start) / (end - start)));
        public static double Radius(Note note, double time, double targetRadius) =>
            RhythmConfig.ApproachRadius + (targetRadius - RhythmConfig.ApproachRadius) *
            Progress(time, note.AppearTime, note.CloseTime);
        public static double HoldProgress(Note note, double time) =>
            Progress(time, note.CloseTime, note.CloseTime + note.HoldSeconds);
    }
}
