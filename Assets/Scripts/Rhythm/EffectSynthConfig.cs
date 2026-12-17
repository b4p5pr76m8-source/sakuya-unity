#nullable enable
namespace Sakuya.Rhythm
{
    public static partial class RhythmConfig
    {
        // Sound effects are synthesised in code (no external samples). Mock: ArtReview/ch1/sound/mksound.py.
        public const int SoundRate = 44100;
        public const double SoundPeak = 0.9;
        // Night dial: a grandfather clock's escapement, two pallets biting 22 ms apart over a wooden body.
        public const double DialSeconds = 0.32, DialSecondBiteAt = 0.022, DialSecondBiteGain = 0.55;
        public const double DialBiteSeconds = 0.03, DialBiteDecay = 260, DialBiteFrequency = 2600, DialBiteQ = 2;
        public const uint DialSeedFirst = 1, DialSeedSecond = 2;
        // (frequency, gain, decay per second)
        public static readonly System.Collections.Generic.IReadOnlyList<(double f, double a, double d)> DialBody =
            System.Array.AsReadOnly(new[] { (180.0,0.9,18.0),(265.0,0.5,26.0),(410.0,0.35,40.0),(1180.0,0.25,70.0) });
        // Tap: a tight drum "tan". Pitch-falling skin over a bright snap.
        public const double TapSeconds = 0.16, TapPitchFrom = 300, TapPitchTo = 150, TapPitchFall = 45, TapBodyDecay = 30;
        public const double TapSkinSeconds = 0.05, TapSkinDecay = 90, TapSkinHighPass = 1800;
        public const double TapSnapSeconds = 0.01, TapSnapDecay = 700, TapSnapFrequency = 5000, TapSnapQ = 1.2;
        public const uint TapSkinSeed = 21, TapSnapSeed = 22;
        // Perfect: a pocket watch "chin" layered over the tap, scaled like the tap.
        public const double ShineSeconds = 0.32, ShineGain = 0.55;
        public static readonly System.Collections.Generic.IReadOnlyList<(double f, double a, double d)> ShineParts =
            System.Array.AsReadOnly(new[] { (3136.0,0.7,11.0),(6272.0,0.18,16.0),(4704.0,0.12,22.0) });
    }
}
