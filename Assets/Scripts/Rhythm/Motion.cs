#nullable enable
using System;
namespace Sakuya.Rhythm
{
    // Normalized shapes; render sizes and angles belong to RhythmUnityConfig.
    public static class Motion
    {
        public static int WalkFrame(double beat) =>
            (int)((Math.Floor(beat * RhythmConfig.WalkFramesPerBeat) % RhythmConfig.WalkFrameCount +
                RhythmConfig.WalkFrameCount) % RhythmConfig.WalkFrameCount);
        public static (double x, double y) Arc((double x, double y) start,
            (double x, double y) end, double progress, double height)
        {
            double p = Clamp(progress);
            return (start.x + (end.x - start.x) * p,
                start.y + (end.y - start.y) * p - RhythmConfig.ParabolaScale * height * p * (1 - p));
        }
        public static (double x, double y) CenterForPalm(double x, double y,
            double palmX, double palmY, double canvasSize, double height) =>
            (x - (palmX - canvasSize / 2) * height / canvasSize,
             y - (palmY - canvasSize / 2) * height / canvasSize);
        public static double Hop(double beat) => (1 - Math.Cos(beat * Math.PI * 2 * RhythmConfig.WalkHopsPerBeat)) / 2;
        public static double Sway(double beat) => Math.Sin(beat * Math.PI * 2);
        public static double Float(double beat, double period) => Math.Sin(beat * Math.PI * 2 / period);
        public static double Pulse(double progress) => progress <= 0 || progress >= 1 ? 0 : Math.Sin(progress * Math.PI);
        public static double Clamp(double progress) => Math.Max(0,Math.Min(1,progress));
        public static (double x, double y) RotateOffset(double x, double y, double clockwiseDegrees)
        {
            double radians = clockwiseDegrees * Math.PI / 180;
            return (x * Math.Cos(radians) - y * Math.Sin(radians), x * Math.Sin(radians) + y * Math.Cos(radians));
        }
    }
    public enum FoodKind { Salad, Soup, Steak, Pudding }
    public static class FoodCourse
    {
        // Intro has no dishes in the chart; use the first course there as well.
        public static FoodKind AtJudgementBeat(double beat) => AtJudgementBeat(beat,NightCatalog.All[0]);
        public static FoodKind AtJudgementBeat(double beat,NightDefinition night) =>
            beat + RhythmConfig.BeatTolerance >= night.DessertStartBeat ? FoodKind.Pudding :
            beat + RhythmConfig.BeatTolerance >= night.MainStartBeat ? FoodKind.Steak :
            beat + RhythmConfig.BeatTolerance >= night.SoupStartBeat ? FoodKind.Soup : FoodKind.Salad;
    }
}
