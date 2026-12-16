#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public const int TowerPoolPlates = 12;
        public const float TowerMeilingSize = 600, TowerFloor = 967, TowerSoleY = 960, TowerEmptySoleY = 960;
        public const float TowerEmptyScale = 1.12f, TowerHop = 18;
        public static readonly Vector2 TowerPalm = new Vector2(660,645);
        public const float TowerPlateWidth = 130, TowerPlateForwardOffset = 30, TowerMaxShift = 150, TowerPlateAngle = 16;
        // Bounds of the shared 1024px food artwork after leveling its rim by 17 degrees.
        // The anchor is the bottom center of the leveled visible plate, on the palm.
        public const float TowerPlateArtWidth = 905, TowerPlateBaseAngle = 17;
        public static readonly Vector2 TowerPlateAnchor = new Vector2(599,775);
        public const float TowerCrushedSize = 640, TowerCrushedY = 690, TowerCrushedMinX = 330, TowerCrushedMaxX = 1590;
        public const int TowerShardCount = 3;
        public const float TowerShardSize = 150, TowerShardAngle = 28;
        public const float TowerCatchSize = 500;
        public static readonly Vector2 TowerCatchOffset = new Vector2(-130,30);
        public const float TowerServeSize = 500, TowerFlashSeconds = 0.25f, TowerFlashRadius = 32, TowerFlashExpand = 20, TowerFlashWidth = 5;
        public const float TowerCaptionWidth = 620, TowerCaptionHeight = 110, TowerCaptionSize = 66;
        public const float TowerCaptionGoldStroke = 5, TowerCaptionRedStroke = 3, TowerCaptionMargin = 16;
        public const float TowerBubbleWidth = 250, TowerBubbleHeight = 92, TowerBubbleY = 340;
        public const float TowerBubbleTailWidth = 30, TowerBubbleTailHeight = 28, TowerBubbleSize = 46, TowerBubbleTailRotation = 90;
        public const float TowerPathBorder = 84, TowerPathGoldWidth = 66, TowerPathCore = 52;
        public const float TowerTargetRadius = 52, TowerTargetWidth = 12, TowerTargetBorder = 4, TowerTargetCoreRadius = 36, TowerTargetGlowWidth = 18, TowerDotRadius = 3, TowerEndRadius = 28;
        public const int TowerDotStep = 4;
        public static readonly Color TowerPathInk = new Color32(0x3A,0x10,0x21,255);
        public static readonly Color TowerPathGold = new Color32(0xE9,0xC4,0x6A,255);
        public static readonly Color TowerPathRed = new Color32(0x5A,0x1B,0x33,255);
        public static readonly Color TowerPathDots = new Color32(0xFF,0xE9,0xA0,255);
        public static readonly Color TowerTracked = new Color32(0xFF,0xE0,0x66,255);
        public static readonly Color TowerPathMissed = new Color32(0x84,0x7D,0x80,255);
        public static readonly Color TowerTargetWhite = new Color32(0xFF,0xF8,0xD2,255);
        public static readonly Color TowerTargetGlow = new Color(1,0.88f,0.4f,0.2f);
        public const float HowToPathX = 32, HowToPathY = 36, HowToPathWidth = 260, HowToPathHeight = 16;
        public const int HowToPathSegments = 48;
        public const float HowToPathBorder = 20, HowToPathCore = 14;
        public static readonly Rect HowToTowerFinger = MenuRect(657,161.7f,120,120);
        public static readonly Rect HowToTowerPicture = MenuRect(490,180,320,290);
        public const float HowToTowerCharacterSize = 350, HowToTowerX = 140, HowToTowerY = 190, HowToTowerPlateWidth = 78, HowToTowerPlateGap = 20, HowToTowerForwardOffset = 18;
        public const int HowToTowerPlateCount = 5;
        public const float HowToTowerTargetScale = 0.5f, HowToTowerTargetProgress = 0.75f;
        public static readonly Rect HowToTowerBody = MenuRect(75,478,1150,138);
        public const float HowToTowerBodySize = 34;
        public const float TowerClinkSeconds = 0.12f, TowerCrashSeconds = 0.28f, TowerClinkVolume = 0.6f, TowerCrashVolume = 0.65f;
        public const float TowerClinkFrequency = 1850, TowerCrashFrequency = 650, TowerClinkDecay = 45, TowerCrashDecay = 20;
        public const float TowerSoundNoiseMix = 0.35f, TowerSoundHarmonic = 2.71f, TowerSoundHarmonicMix = 0.45f;
        public const uint TowerSoundSeed = 92317;
    }
}
