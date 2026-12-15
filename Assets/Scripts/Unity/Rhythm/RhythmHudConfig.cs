#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        // mkplay.py is 2340x1080; gameplay uses the centered 1920x1080 stage (x - 210).
        public static readonly Rect HudMood = new Rect(108,40,506,108), HudMoodLabel = new Rect(80,12,240,44);
        public static readonly Rect HudMoodBar = new Rect(78,60,400,26), HudMoodFill = new Rect(3,3,394,20);
        public static readonly Vector2 HudFaceCenter = new Vector2(108,94);
        public const float HudFaceRadius = 68, HudFaceBorder = 7, HudBorder = 4, HudBarBorder = 3, HudButtonDrop = 10;
        public static readonly Vector2 HudHeadingShadow = new Vector2(4,-6);
        public static readonly Rect HudScore = new Rect(1220,40,370,108), HudScoreLabel = new Rect(26,8,318,44), HudScoreValue = new Rect(26,44,318,64);
        public static readonly Rect HudComboValue = new Rect(680,18,260,100), HudComboLabel = new Rect(970,66,160,40);
        public static readonly Rect HudReady = new Rect(1512,214,380,44), HudRecovery = new Rect(444,44,150,44);
        public const float HudCaptionSize = 30, HudScoreSize = 50, HudComboSize = 100, HudComboLabelSize = 40, HudReadySize = 44;
        public const float HudSmallGoldStroke = 6.5f, HudSmallRedStroke = 3.5f, HudGoldStroke = 12, HudRedStroke = 7;
        public static readonly Color HudPanel = MenuColor(0x2B0B1A,0.85f), HudBarBack = MenuColor(0x14050C), HudPinchBar = MenuColor(0xE0405A);
        public const string RemiliaFaceHappyPath = Chapter1ArtFolder+"card/remilia-face-happy.png", RemiliaFacePoutPath = Chapter1ArtFolder+"card/remilia-face-pout.png";
        public const string HudWatchGlowPath = Chapter1ArtFolder+"hud/watch-glow.png", HudWatchBodyPath = Chapter1ArtFolder+"hud/watch-body.png", HudWatchGlossPath = Chapter1ArtFolder+"hud/watch-gloss.png";
        public static readonly Vector2 HudWatchCenter = new Vector2(1678,116);
        public static readonly Rect HudWatchArt = new Rect(1518,-114,320,320), HudWatchDial = new Rect(1614,52,128,128);
        public static readonly Rect HudWatchRays = new Rect(1568,6,220,220);
        public static readonly Vector2 WatchArtPivot = new Vector2(0.5f,0.28125f);
        public const int WatchPinSegments = 20, WatchLineCapSegments = 6;
        public const float WatchParticleXSpacing = 12, WatchTickSampleRadius = 50;
        public const int WatchWaterColumns = 16, WatchParticles = 6, WatchTicks = 12;
        public const float WatchRadius = 58, WatchFeather = 0.65f, WatchSurfaceWidth = 2, WatchParticleRadius = 2.5f;
        public const float WatchTickOuter = 55, WatchTickMajorLength = 12, WatchTickMinorLength = 7, WatchTickMajorWidth = 4.5f, WatchTickMinorWidth = 3;
        public const float WatchRayInner = 87, WatchRayMajor = 102, WatchRayMinor = 95, WatchRayWidth = 5, WatchRayOffset = 15;
        public const float WatchHandShort = 25, WatchHandLong = 39, WatchHandTail = 6, WatchHandAngle = 60, WatchHandShortWidth = 7, WatchHandLongWidth = 5, WatchHandBorder = 5, WatchPinRadius = 7;
        public const float WatchGlowBaseAlpha = 0.12f, WatchGlowLevelAlpha = 0.55f, WatchGlowFullAlpha = 0.3f;
        public static readonly Color WatchGlowColor = MenuColor(0xFFC94D), WatchRayColor = MenuColor(0xFFE9A0), WatchLiquidTop = MenuColor(0xFFF8D2), WatchLiquidMiddle = MenuColor(0xFFDF7E), WatchLiquidBottom = MenuColor(0xF09A2E);
        public static readonly Color WatchLiquidRear = MenuColor(0xE08A2A), WatchSurfaceColor = MenuColor(0xFFFCE8), WatchTickWet = MenuColor(0x6B2A14);
        public const float WatchGradientMiddle = 0.75f, WatchTickWetInset = 6;
        public static readonly Rect PauseDial = new Rect(370,-50,1180,1180), PauseCountDial = new Rect(700,280,520,520);
        public static readonly Rect PauseHeading = new Rect(784,236,400,88);
        public const float PauseHeadingSize = 88, PauseButtonTextSize = 46, PausePrimaryTextSize = 54, PauseCountdownFaceAlpha = 0.5f;
    }
}
