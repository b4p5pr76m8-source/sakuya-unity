#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public const int NightArcSegments = 64, NightGlowSteps = 24, NightGlowCornerSegments = 12, NightNeedleSegments = 64, NightNeedleBezierIterations = 16;
        public const float NightBorder = 8, NightLockedBorder = 3, NightFeather = 1.2f, NightGlowExtent = 40, NightGlowSigma = 12, NightGlowAccentAlpha = 0.9f;
        public const float NightNameSize = 116, NightNameIdleSize = 66, NightLockedNameSize = 50, NightUnknownSize = 40;
        public const float NightNameLeft = 70, NightIdleFillAlpha = 0.55f, NightLabelHeight = 160, NightUnknownRight = 62, NightUnknownWidth = 180;
        public const float NightNameWidth = 410, NightNameRightGap = 28, NightAchievementRight = 74, NightAchievementIdleScale = 0.72f, NightAchievementIdleAlpha = 0.6f, NightChapterLeft = 921;
        public const float NightChapterCenterY = 98, NightChapterSize = 60, NightChapterWidth = 340, NightChapterHeight = 100;
        public const float NightTitleTop = 940, NightTitleWidth = 260, NightTitleHeight = 84, NightTitleSize = 38, NightTitleBorder = 4;
        public const float NightNeedleLength = 688, NightNeedleShaft = 9, NightNeedleBulbStart = 150, NightNeedleBulbEnd = 66;
        public const float NightNeedleHoleAt = 112, NightNeedleHoleRadius = 11, NightNeedleBorder = 7;
        public const float NightNeedleControl1 = 130, NightNeedleControl2 = 84, NightNeedleBend1 = 44, NightNeedleBend2 = 34, NightNeedleNeck = 10;
        public const float NightPressedLight = 0.18f, NightArrivalBrightness = 0.35f;
        public static readonly Vector2 NightNameShadow = new Vector2(5,6);
        public static readonly Color NightIdleGold = MenuColor(0xB8934F), NightShadowColor = MenuColor(0x1B0C13), NightLockedText = MenuColor(0xB08A5A), NightLockedFill = MenuColor(0x2C0A18,0.9f);
        // Reference HTML is 1950x900. Every distance, font size and stroke is multiplied by 1.2.
        public const float MenuReferenceScale = 1.2f;
        public static Rect MenuRect(float x,float y,float width,float height) => new Rect(x*MenuReferenceScale,y*MenuReferenceScale,width*MenuReferenceScale,height*MenuReferenceScale);
        public static readonly Vector2 MenuSize = new Vector2((float)RhythmConfig.MenuWidth,(float)RhythmConfig.MenuHeight);
        public const string MenuFontSource = "Assets/Fonts/KaiseiDecol-Bold.ttf";
        public const string MenuFontPath = "Assets/Fonts/KaiseiDecol-Bold SDF.asset";
        public const int MenuFontPointSize = 160, MenuFontPadding = 28, MenuFontAtlasSize = 2048;
        public const string MenuLargeHeadingFontPath = "Assets/Fonts/KaiseiDecol-Bold Large SDF.asset";
        public const int MenuLargeHeadingFontPointSize = 320, MenuLargeHeadingFontPadding = 40, MenuLargeHeadingFontAtlasSize = 2048;
        public const string SakuyaWinkPath = Chapter1ArtFolder+"card/sakuya-wink.png";
        public const string HallBackgroundPath = "Assets/Art/Rhythm/hall-background.png";
        private static Color MenuColor(uint rgb,float alpha = 1) => new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,alpha);
        public static readonly Color MenuRed = MenuColor(0x3A1021), MenuDialRed = MenuColor(0x6E2440), MenuPanelRed = MenuColor(0x4A1628);
        public static readonly Color MenuSelected = MenuColor(0x8A2A45), MenuStrokeRed = MenuColor(0x5B1E2D);
        public static readonly Color MenuGold = MenuColor(0xE9C46A), MenuMutedGold = MenuColor(0x7D5C33), MenuCream = MenuColor(0xFFF1CF);
        public static readonly Color MenuInk = MenuColor(0x4A1424), MenuButtonEdge = MenuColor(0x94691F), MenuShadow = MenuColor(0x1E0712);
        public static readonly Color MenuLocked = MenuColor(0xC9A98A), MenuVeilLeft = MenuColor(0x2B0B1A,0.72f), MenuVeilMiddle = MenuColor(0x3A1021,0.6f), MenuVeilRight = MenuColor(0x3A1021,0.12f);
        public static readonly Color MenuModalDim = MenuColor(0x1E0712,0.77f), MenuTileBack = MenuColor(0x250916,0.5f);
        public const float MenuBorder = 3.6f, MenuPanelBorder = 7.2f, MenuButtonDrop = 9.6f;
        public const float MenuHeadingAngle = 4, MenuTitleAngle = 1.5f, MenuDialAngle = 9;
        public const float MenuTitleSize = 160.8f, MenuSubtitleSize = 48, MenuTitleGoldWidth = 18, MenuTitleRedWidth = 12;
        public static readonly Vector2 MenuHeadingShadow = new Vector2(9.6f,-14.4f);
        public const float MenuLeftEdge = 90, MenuRightEdge = 2263.2f, MenuTitleLeftEdge = 187.2f, MenuTitleRightEdge = 2152.8f;
        public const float MenuSubtitleStroke = 7.2f, MenuDisclaimerStroke = 4.2f, MenuDisclaimerSize = 24;
        public const float MenuTitleFadeSolid = 0.22f, MenuTitleFadeEnd = 0.32f;
        public const int MenuBodyStrokeCopies = 8;
        public const float MenuTileGlowPeriodSeconds = 3, MenuTileGlowMinAlpha = 0.45f;
        public const float MenuTileGlowAlpha = 0.45f, MenuVeilMiddleStop = 0.45f, MenuVeilRightStop = 0.75f, MenuRoomAlignmentY = 0.45f;
        public const float MenuRoomBrightness = 0.62f, MenuEnterSeconds = 0.4f, MenuEnterLeftTravel = 420, MenuEnterRightTravel = 760;
        public static readonly Rect MenuTitleHeading = MenuRect(171,38,1608,140), MenuTitleSubtitle = MenuRect(0,204,1950,65);
        public static readonly Rect MenuTitleStart = MenuRect(1514,766,380,84), MenuTitleCalibration = MenuRect(56,788,250,62), MenuDisclaimer = MenuRect(0,858,1950,36);
        public static readonly Rect MenuChapter = MenuRect(118,52,125,60), MenuNight = MenuRect(262,34,205,90), MenuStars = new Rect(0,0,364,96);
        public static readonly Rect MenuStarsLabel = new Rect(36,0,76,96), MenuStarCell = new Rect(120,0,46,96);
        public const float MenuStarStep = 52, MenuStarSize = 46, MenuStarsLabelSize = 34, MenuDotsSize = 36, MenuChapterSize = 40.8f, MenuNightSize = 72;
        public static readonly Vector2 MenuSakuyaShadow = new Vector2(-16.8f,14.4f);
        public static readonly Color MenuSakuyaShadowColor = MenuColor(0x2B0B1A,0.53f);
        public static readonly Rect MenuDial = MenuRect(960,-130,1120,1120), MenuSakuya = MenuRect(815,-12,1300,1300);
        public static readonly Rect MenuStoryStart = MenuRect(112,766,408,84), MenuStoryHelp = MenuRect(544,766,190,84);
        public static readonly Rect MenuStoryBack = MenuRect(752,766,190,84);
        public const float MenuPrimaryTextSize = 50.4f, MenuSecondaryTextSize = 37.2f, MenuSmallTextSize = 30, MenuBodySize = 46.8f;
        public static readonly Rect MenuSpeech = MenuRect(1292,734,548,108), MenuSpeechBody = MenuRect(30,12,480,84);
        public static readonly Vector2 MenuFaceCenter = new Vector2(2181.6f,945.6f);
        public const float MenuFaceRadius = 81.6f, MenuFaceBorder = 7.2f, MenuSpeechSize = 34.8f;
        public static readonly Rect MenuStoryBody = MenuRect(118,165,780,361), MenuStoryLast = MenuRect(112,560,800,100);
        public const int MenuStoryLineCount = 5;
        public const float MenuStoryLineHeight = 86.58f, MenuStoryLastSize = 74.4f;
        public static readonly Rect MenuAchievements = MenuRect(465,180,1020,570), MenuAchievementsHeading = MenuRect(40,22,940,75), MenuAchievementRow = MenuRect(55,118,910,70), MenuAchievementsClose = MenuRect(360,450,300,78);
        public const float MenuAchievementRowStep = 96, MenuAchievementTextSize = 28;
        public static readonly Rect MenuHowToPanel = MenuRect(325,60,1300,780), MenuHowToHeading = MenuRect(90,34,1120,95), MenuHowToClose = MenuRect(1220,14,60,60);
        public static readonly Vector2 MenuHowToRingCenter = new Vector2(780,372);
        public const float MenuHowToOuterRadius = 192, MenuHowToInnerRadius = 120, MenuHowToOuterWidth = 8.4f, MenuHowToInnerWidth = 7.2f;
        public static readonly Rect MenuHowToPicture = MenuRect(560,220,180,180), MenuHowToLargePicture = MenuRect(520,180,260,260), MenuHowToFinger = MenuRect(625,255,250,250);
        public static readonly Rect MenuHowToBody = MenuRect(75,500,1150,130), MenuHowToLongBody = MenuRect(75,478,1150,138), MenuHowToHint = MenuRect(75,620,1150,30);
        public static readonly Rect MenuHowToPrev = MenuRect(60,660,190,84), MenuHowToNext = MenuRect(940,660,300,84), MenuHowToDots = MenuRect(500,672,300,60);
        public const float MenuHowToDisabledAlpha = 0.45f;
        public const float MenuHowToHeadingSize = 76.8f, MenuHowToBodySize = 42, MenuHowToLongBodySize = 36, MenuHowToHintSize = 25.2f;
        public const float MenuDialUnits = 1000, MenuDialFaceRadius = 490, MenuDialRimRadius = 484, MenuDialRimWidth = 12, MenuDialInnerRadius = 300, MenuDialInnerWidth = 3;
        public const int MenuDialTicks = 60, MenuDialHours = 12;
        public const int MenuDialSegments = 720;
        public const float MenuDialEdgeFeather = 1.5f;
        public const float MenuDialOuterTick = 470, MenuDialMajorTick = 432, MenuDialMinorTick = 452, MenuDialMajorWidth = 9, MenuDialMinorWidth = 3, MenuDialNumeralRadius = 375, MenuDialNumeralSize = 88;
        // Result CSS: .rh, h1.r, .pt, .cn, .got, .adj and .rv (1950x900).
        public static readonly Rect MenuResultRemilia = MenuRect(1060,0,900,900);
        public static readonly Rect MenuResultHeading = MenuRect(118,48,425,66);
        public static readonly Rect MenuResultRank = MenuRect(120,150,360,400);
        public static readonly Rect MenuResultFailedHeading = MenuRect(108,150,380,400);
        public static readonly Rect MenuResultFailedText = MenuRect(0,110,380,180);
        public const float MenuResultHeadingSize = 52.8f, MenuResultRankSize = 480, MenuResultFailedSize = 216;
        public const float MenuResultFailedShadowSize = 189.6f, MenuResultFailedShadowTop = 12;
        public const float MenuResultGoldWidth = 30, MenuResultRedWidth = 20.4f;
        public const float MenuResultFailedGoldWidth = 20.4f, MenuResultFailedRedWidth = 13.2f;
        // Keep the score's line-box center; 184.8 clears TMP's 180.71 ascent/descent at 124.8pt.
        public static readonly Rect MenuResultScoreCaption = MenuRect(500,150,442,51), MenuResultScore = MenuRect(500,183.8f,442,154);
        public const float MenuResultScoreCaptionSize = 40.8f, MenuResultScoreSize = 124.8f, MenuResultStatSize = 38.4f;
        // The right count column starts at 1068 and leaves room for 3 digits before 1134.
        public static readonly Rect[] MenuResultStats = {
            MenuRect(500,350,110,58),MenuRect(610,350,90,58),MenuRect(700,350,170,58),MenuRect(890,350,55,58),
            MenuRect(500,408,110,58),MenuRect(610,408,90,58),MenuRect(700,408,170,58),MenuRect(890,408,55,58) };
        public static readonly Rect MenuResultAchievements = MenuRect(112,618,830,115), MenuResultAchievementLine = MenuRect(0,0,830,3);
        public static readonly Rect MenuResultAchievementHeading = MenuRect(0,19,190,48);
        public static readonly Rect[] MenuResultAchievementCells = {
            MenuRect(190,19,260,48),MenuRect(450,19,380,48),MenuRect(190,67,260,48),MenuRect(450,67,380,48) };
        public const float MenuResultAchievementSize = 34.8f;
        public static readonly Rect MenuResultRetry = MenuRect(112,766,408,84), MenuResultSelect = MenuRect(544,766,398,84);
        public static readonly Rect MenuResultAdjustment = MenuRect(560,38,382,76), MenuResultMinus = MenuRect(3,3,70,70), MenuResultPlus = MenuRect(309,3,70,70);
        public static readonly Rect MenuResultMinusDivider = MenuRect(70,3,3,70), MenuResultPlusDivider = MenuRect(309,3,3,70);
        public static readonly Rect MenuResultOffset = MenuRect(73,3,236,70);
        public const float MenuResultOffsetSize = 27.6f, MenuResultAdjustButtonSize = 40.8f;
        public static readonly Rect MenuResultReview = MenuRect(1080,676,814,174), MenuResultReviewBody = MenuRect(46,30,722,114);
        public static readonly Rect MenuResultTail = MenuRect(1456,632,44,44);
        public const float MenuResultReviewSize = 45.6f, MenuResultReviewLineHeight = 68.4f;
        public const float MenuResultLeftEdge = 104, MenuResultRightEdge = 2272.8f;
        public const float MenuResultMinFontRatio = 0.7f;
    }
}
