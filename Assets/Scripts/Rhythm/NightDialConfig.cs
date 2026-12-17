#nullable enable
namespace Sakuya.Rhythm
{
    public static partial class RhythmConfig
    {
        // Needle: how fast it catches the finger / snaps back, and how far it leans toward a locked night.
        public const double DialFollowRate = 26, DialSnapRate = 15, DialSettled = 0.002;
        public const double DialLockedReach = 0.35, DialLockedSoftness = 0.8;
        public const double DialGhostNearRate = 18, DialGhostFarRate = 10;
        public const double DialShakeSeconds = 0.35, DialShakePixels = 12, DialShakeTurns = 3;
        public const int DialSolveSteps = 40;
        // Loading screen petals, in the 2340 x 1080 menu design space.
        public const int LoadingPetalCount = 20, LoadingPetalSeed = 4, LoadingPetalColors = 3;
        public const double LoadingPetalX = 1840, LoadingPetalY = 800, LoadingPetalSpreadX = 400, LoadingPetalSpreadY = 150;
        public const double LoadingPetalFall = 50, LoadingPetalFallRange = 70, LoadingPetalDrift = -60, LoadingPetalTurn = 110;
        public const double LoadingPetalSizeMin = 0.6, LoadingPetalSizeRange = 0.9, LoadingPetalFlatMin = 0.4, LoadingPetalFlatRange = 0.6;
        public const double LoadingPetalAlphaMin = 0.4, LoadingPetalAlphaRange = 0.6, LoadingPetalEdge = 0.12;
    }
}
