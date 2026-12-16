#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public const string MeilingTripPath = Chapter1ArtFolder + "chars/meiling/pose-trip.png";
        public const string MeilingKungFuPath = Chapter1ArtFolder + "chars/meiling/pose-kungfu.png";
        public const string MeilingBowPath = Chapter1ArtFolder + "chars/meiling/pose-bow.png";
        public const string MeilingCutinPath = Chapter1ArtFolder + "cutin/meiling-cutin.png";
        public static readonly Vector2 KungFuTripCenter = new Vector2(620,760);
        public const float KungFuTripSize = 540;
        public static readonly Vector2 MeilingBowCenter = new Vector2(1320,775);
        public const float KungFuDarkAlpha = 0.84f, KungFuRayAlpha = 0.42f, KungFuRayDegreesPerSecond = 5;
        public const float KungFuRayRadius = 1700, KungFuGlowRadius = 460, KungFuGlowAlpha = 0.55f;
        public const int KungFuRayCount = 22, KungFuGlowRings = 8, KungFuGlowSegments = 48;
        public static readonly Vector2 KungFuRayCenter = new Vector2(960,560);
        public static readonly Color KungFuDark = new Color32(0x1B,0x0C,0x20,255);
        public static readonly Color[] KungFuRainbow = {
            new Color32(0xE8,0x4A,0x5F,255), new Color32(0xF2,0x93,0x3D,255), new Color32(0xF5,0xD0,0x4C,255),
            new Color32(0x5F,0xC9,0x6E,255), new Color32(0x4F,0xB4,0xE0,255), new Color32(0x6B,0x62,0xD9,255),
            new Color32(0xB4,0x5F,0xD6,255) };
        public const int KungFuAfterimageCount = 2;
        public const float KungFuAfterimageSeconds = 0.06f, KungFuAfterimageAlpha = 0.28f;
        public const float KungFuTrailBeats = 1.6f, KungFuTrailStart = 34, KungFuTrailBand = 11, KungFuTrailAlpha = 0.85f;
        public const int KungFuTrailSegments = 40;
        public const float KungFuTrailCenterY = 600, KungFuApproachRadius = 270;
        public const float KungFuGoldRingSeconds = 0.5f, KungFuGoldRingFrom = 220, KungFuGoldRingTo = 620, KungFuGoldRingWidth = 22;
        public const float KungFuFlashSeconds = 0.35f, KungFuFlashAlpha = 0.9f, KungFuEntranceFlashSeconds = 0.25f;
        public const float KungFuClimaxRingSeconds = 0.8f, KungFuClimaxRingTo = 1250, KungFuClimaxRingBand = 22;
        public const float KungFuNameSize = 84, KungFuNameGold = 8, KungFuNameRed = 4.5f, KungFuNamePop = 0.15f;
        public static readonly Rect[] KungFuNameRects = {
            new Rect(1480,925,400,110), new Rect(440,935,400,110), new Rect(1480,925,400,110), new Rect(1480,925,400,110) };
        public const float KungFuCutinSlideSeconds = 0.16f, KungFuCutinDim = 0.72f;
        public const float KungFuSelfCatchVolume = 0.35f;
        public static readonly Vector2 KungFuTitleCenter = new Vector2(1560,700), KungFuBonusCenter = new Vector2(1560,840);
        public const float KungFuTitleScale = 0.78f;
    }
}
