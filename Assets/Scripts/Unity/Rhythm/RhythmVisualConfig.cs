#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public const float EpisodeEntranceSeconds = 0.4f, EpisodeSignTravel = 420, EpisodeSakuyaTravel = 760;
        public const float EpisodeFaceRadius = 80, EpisodeFaceBorder = 8;
        public const float NightEntranceDelay = 0.08f, NightGlowSeconds = 3, NightGlowMinimum = 0.82f;
        public static readonly Color LockedNightTint = new Color(0.38f,0.38f,0.38f);
        public static readonly Color UnearnedAchievement = new Color(0.55f,0.52f,0.48f);
        public const float NightSignStep = 140;
        public static readonly Rect NightSignRect = new Rect(120,150,900,120);
        public static readonly Rect NightSignLabel = new Rect(60,18,780,84);
        public static readonly Rect ChapterPlaqueRect = new Rect(720,25,480,110);
        public static readonly Rect ChapterLabelRect = new Rect(760,40,400,80);
        public static readonly Vector2 EpisodeFaceCenter = new Vector2(1160,850);
        public static readonly Rect EpisodeSakuyaRect = new Rect(1410,100,480,720);
        public static readonly Rect EpisodeSpeechRect = new Rect(1270,840,600,90);
        public static readonly Rect EpisodeSpeechTailRect = new Rect(1220,855,70,55);
        public static readonly Rect EpisodeSpeechTextRect = new Rect(20,12,560,66);
        public static readonly Rect EpisodeHowToButton = new Rect(220,950,400,90);
        public static readonly Rect EpisodeTitleButton = new Rect(1300,950,400,90);
        public static readonly Rect NightDetailsTitle = new Rect(120,120,1100,100);
        public static readonly Rect NightDetailsSpeech = new Rect(120,250,1050,280);
        public static readonly Rect NightDetailsBody = new Rect(40,30,970,220);
        public static readonly Rect NightDetailsTail = new Rect(1150,340,120,80);
        public static readonly Rect NightDetailsSakuya = new Rect(1270,160,600,900);
        public static readonly Rect NightClearCondition = new Rect(120,560,1100,70);
        public static readonly Rect NightAchievementsPanel = new Rect(120,660,1100,220);
        public static readonly Rect NightAchievementsTitle = new Rect(30,10,1040,55);
        public static readonly Rect NightAchievementCell = new Rect(30,80,510,55);
        public const int NightAchievementColumns = 2;
        public const float NightAchievementColumnStep = 530, NightAchievementRowStep = 65;
        public static readonly Rect NightBackButton = new Rect(120,950,400,90);
        public static readonly Rect NightStartButton = new Rect(710,950,500,90);
        public static readonly Rect NightHelpButton = new Rect(1300,950,400,90);
        public static readonly Rect ResultAchievementsPanel = new Rect(1495,250,400,580);
        public static readonly Rect ResultAchievementCell = new Rect(25,25,350,115);
        public const float ResultAchievementStep = 130;
        public static readonly Rect HowToPanel = new Rect(240,100,1440,880);
        public static readonly Rect HowToHeading = new Rect(170,35,1100,85);
        public static readonly Rect HowToClose = new Rect(1290,30,100,80);
        public static readonly Rect HowToPicture = new Rect(265,145,340,340);
        public static readonly Rect HowToFinger = new Rect(805,175,290,290);
        public static readonly Rect HowToBody = new Rect(100,490,1240,165);
        public static readonly Rect HowToHint = new Rect(100,660,1240,60);
        public static readonly Rect HowToPrev = new Rect(150,750,400,90);
        public static readonly Rect HowToNext = new Rect(890,750,400,90);
        public const string FrozenShaderPath = "Assets/Scripts/Unity/Rhythm/RhythmFrozen.shader";
        public const string FrozenStrength = "_RhythmFrozenStrength";
        public const float RoomFloorY = 870, FeetY = 960, FairyHeight = 300, PlateSize = 110;
        public const float TroubleTail = 1, FairyRetreatSeconds = 0.4f, PlateDeliverySeconds = 0.3f;
        public const float PlateFallSeconds = 0.35f, PlateDeliveryArcHeight = 100, FairyRetreatDistance = 70;
        public const float PlateStayBeats = 1, PlateFadeSeconds = 0.12f;
        public const float ServeSeconds = 0.4f, ServeHeight = 420;
        public static readonly Vector2 ServePalm = new Vector2(720,560);
        public static readonly Vector2[] DeliveryPlaces =
            { new Vector2(860,790), new Vector2(960,795), new Vector2(1060,790) };
        public const float CharacterCanvasSize = 1024, CharacterFootInset = 64;
        public const float FairyHop = 7, FairySway = 3, FairyStumbleAngle = 15, FairyFallAngle = 0;
        public const float FairyFallSeconds = 0.3f, FairyFallHop = 7;
        public const float RemiliaBreath = 2, RemiliaReactionHop = 12, RemiliaReactionHopSeconds = 0.3f;
        public const float RemiliaStandingHeight = 480;
        public const float CirnoHeight = 210, DaiyouseiHeight = 165, FloatHeight = 7, FloatBeats = 4;
        public const float DaiyouseiOffsetX = 65, DaiyouseiOffsetY = -55;
        public const float DashCatchFraction = 0.45f;
        public const float TitleDimAlpha = 0.25f, DisclaimerBandAlpha = 0.65f;
        // Match _bg-composite: the chandelier's chain begins at (960,0).
        public static readonly Rect ChandelierRect = new Rect(750,0,420,420);
        public static readonly Rect CandelabraRect = new Rect(1434,665,144,144);
        public const float CirnoRadius = 60, FrostAlpha = 0.5f, FrostFadeSeconds = 0.5f;
        public const float FrostFailureWaitBeats = 4, FrostFailureFadeBeats = 1;
        public const float CurtainWaitBeats = 1, CurtainOpenBeats = 2;
        public const float RemiliaHeight = 560, ReactionSeconds = 1.5f;
        public const int HappyComboStep = 10;
        public const float FlashSeconds = 0.12f, FlashRadius = 200, FlashAlpha = 0.45f;
        public const float DashSeconds = 0.25f, DashHeight = 220, DashOffsetX = 130, DashTravel = 65;
        public const float PunishedSeconds = 1, PunishedHeight = 180, PunishedHop = 45;
        public const float FrozenFadeSeconds = 0.2f, RippleSeconds = 0.65f, RippleRadius = 1200, RippleWidth = 8;
        public const int DustCount = 60;
        public const float DustRadiusMin = 1.5f, DustRadiusMax = 3.5f, DustAlpha = 0.6f;
        public const float CutinSlideFraction = 0.45f, CutinTravel = 900, CutinTitleSize = 78;
        public const float TitleSize = 96, SubtitleSize = 46;
        public const float GaugeGlowBeats = 2, GaugeGlowMinimum = 0.65f;
        public static readonly Rect WindowGlass = new Rect(80,100,195,670);
        // Anchor all three seated poses by the hands, with the lower body behind the table.
        public static readonly Vector2 RemiliaHands = new Vector2(512,730);
        public static readonly Vector2 RemiliaHandsPosition = new Vector2(960,785);
        public static readonly Vector2 RemiliaStandingFeet = new Vector2(960,960);
        public static readonly Color FrozenTint = new Color(0.72f,0.84f,1);
        public static readonly Rect CutinBandRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinPortraitRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinTextRect = new Rect(80,440,1000,180);
        public static readonly Rect GaugeReadyRect = new Rect(0,138,500,48);
        public static readonly Rect TitleDimRect = new Rect(0,0,1920,270);
        public static readonly Rect TitleHeadingRect = new Rect(100,20,1720,140);
        public static readonly Rect TitleSubtitleRect = new Rect(100,165,1720,80);
        public static readonly Rect StartButtonRect = new Rect(710,885,500,90);
        public static readonly Rect DisclaimerBandRect = new Rect(0,975,1920,105);
        public static readonly Rect DisclaimerRect = new Rect(100,975,1720,60);
        public static readonly Rect ResultRetryRect = new Rect(90,722,400,64), ResultTitleButtonRect = new Rect(530,722,400,64);
    }
}
