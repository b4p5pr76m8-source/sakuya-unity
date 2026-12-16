#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    // docs/RHYTHM-SPEC.md 11.6 and 11.7. Beats are relative to the finale beat S.
    public static partial class RhythmConfig
    {
        public const double MeilingBowBeats = 12;
        public const int KungFuFoodCount = 16, KungFuTechniqueCount = 4, KungFuFoodsPerTechnique = 4;
        public const double KungFuTripBeat = -8, KungFuLaunchSpacingBeats = 0.125, KungFuLaunchBeats = 0.5;
        public const double KungFuWatchFillStartBeat = -8, KungFuWatchFullBeat = -0.5;
        public const double KungFuAutoBeat = 2, KungFuStageBeat = 4, KungFuClimaxBeat = 22;
        public const double KungFuServeBeat = 30, KungFuTitleBeats = 4, KungFuStageFadeSeconds = 0.5;
        public const double KungFuEnterX = -300, KungFuTripX = 560, KungFuEmptyX = 1600;
        public const double KungFuCarrySwayBeats = 4, KungFuCarrySway = 0.9;
        // The carrying palm on the floor, at the same size as the three towers.
        public const double KungFuPalmX = 117, KungFuPalmY = 782, KungFuCarryShift = 150, KungFuCarryHop = 18;
        public const double KungFuPathLeadBeats = 2, KungFuNameTailBeats = 1, KungFuPathTailSeconds = 0.25;
        public const double KungFuWaitingPathAlpha = 0.5, KungFuPathFadeSeconds = 0.15;
        public const int KungFuTicksPerBeat = 32, KungFuTicksPerSample = 4, KungFuCurveSteps = 1536;
        public const double KungFuCatchBeats = 0.25, KungFuSelfCatchBeats = 0.5, KungFuCatchSeconds = 0.15;
        public const double KungFuPlaceBeats = 0.5;
        public const int KungFuCaughtScore = 200, KungFuSelfCaughtScore = 50, KungFuBonus = 800, KungFuMoodRecovery = 30;
        public const double KungFuX = 960, KungFuY = 610, KungFuSize = 760, KungFuCanvas = 1024;
        public const double KungFuTurnSeconds = 0.12, KungFuHopSeconds = 0.22, KungFuHop = 30;
        public const int KungFuFlippedTechnique = 1, KungFuCircleTechnique = 3, KungFuStackCount = 3;
        public const double KungFuFlipEndBeat = 14, KungFuStackGap = 26;
        public const double KungFuAirWidth = 130, KungFuWaitingWidth = 84, KungFuPathWidth = 128, KungFuStackWidth = 104;
        public const double KungFuWaitingAlpha = 0.35, KungFuServeSeconds = 0.3, KungFuFlightArc = 90;
        public const double KungFuFloatPixels = 10, KungFuFloatBeats = 4;
        public const int KungFuServedPerStack = 4;
        public static readonly IReadOnlyList<double> KungFuStartBeats = Array.AsReadOnly(new[] { 6.0,10,14,18 });
        public static readonly IReadOnlyList<double> KungFuEndBeats = Array.AsReadOnly(new[] { 9.0,13,17,22 });
        public static readonly IReadOnlyList<double> KungFuFoodPlaces = Array.AsReadOnly(new[] { 0.2,0.45,0.7,0.95 });
        // Sole, hat and fist in the 1024 px pose-kungfu canvas.
        public static readonly IReadOnlyList<(double x,double y)> KungFuStacks =
            Array.AsReadOnly(new[] { (786.0,352.0),(505.0,110.0),(256.0,230.0) });
        public static readonly IReadOnlyList<(double x,double y)> KungFuExtraAirPlaces =
            Array.AsReadOnly(new[] { (170.0,560.0),(1750.0,560.0),(420.0,730.0),(1500.0,740.0) });
        private static readonly (double x,double y)[] KungFuKick = { (330,880),(120,640),(220,330),(560,290) };
        private static readonly (double x,double y)[] KungFuSpin = { (1370,290),(1800,330),(1820,760),(1400,880) };
        private static readonly (double x,double y)[] KungFuPunch = { (540,300),(240,430),(540,590),(240,740) };
        private const double KungFuCircleX = 960, KungFuCircleY = 600, KungFuCircleWidth = 350, KungFuCircleHeight = 330;
        // Shape parameter t in 0..1; constant speed is applied by MeilingFinale.
        public static (double x,double y) KungFuCurve(int technique,double t)
        {
            if (technique == 3)
            {
                double a = 2*Math.PI*t;
                return (KungFuCircleX-KungFuCircleWidth*Math.Sin(a),KungFuCircleY+KungFuCircleHeight*Math.Cos(a));
            }
            if (technique == 2)
            {
                int i = Math.Min(KungFuPunch.Length-2,(int)(t*(KungFuPunch.Length-1)));
                double p = t*(KungFuPunch.Length-1)-i;
                var a = KungFuPunch[i]; var b = KungFuPunch[i+1];
                return (a.x+(b.x-a.x)*p,a.y+(b.y-a.y)*p);
            }
            var c = technique == 0 ? KungFuKick : KungFuSpin;
            double q = 1-t, k0 = q*q*q, k1 = 3*q*q*t, k2 = 3*q*t*t, k3 = t*t*t;
            return (c[0].x*k0+c[1].x*k1+c[2].x*k2+c[3].x*k3,c[0].y*k0+c[1].y*k1+c[2].y*k2+c[3].y*k3);
        }
    }
}
