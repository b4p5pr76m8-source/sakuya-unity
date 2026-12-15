#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public static readonly Vector2 FlyingWatchCenter = new Vector2(960,375);
        public static readonly Rect NowTextRect = new Rect(785,850,700,150);
        public const float FlyingWatchScale = 1.9f, WatchChainCutAbove = 114, WatchTravelArc = 90;
        public const float NowTextSize = 130, NowGoldStroke = 12, NowRedStroke = 7;
        public const float FrozenSpreadSeconds = 0.25f, FrozenReturnSeconds = 0.04f;
        public const string FrozenCenter = "_RhythmFrozenCenter", FrozenRadius = "_RhythmFrozenRadius";
        public const int StopBurstRayCount = 24;
        public const float StopBurstRayInner = 120, StopBurstRayMajor = 760, StopBurstRayMinor = 520;
        public const float StopBurstRayWidth = 7, StopBurstRayAngle = 7, StopBurstFlashRadius = 300, StopBurstFlashAlpha = 0.65f;
        public const int FlyingTrailCount = 6;
        public const float FlyingTrailAlpha = 0.45f, WatchBurstSeconds = 0.25f, WatchBurstScale = 6;
        public const float SmallPlateSize = 170, SmallTablePlateSize = 150, SmallFairyHeight = 340;
        public const float SmallCatchHeight = 480, SmallGhostHeight = 420, SmallServeHeight = 470;
        public static readonly Vector2 SmallCatchOffset = new Vector2(-117,104), SmallServeCenter = new Vector2(560,600);
        public const int SmallGhostCount = 2;
        public const float SmallGhostSeconds = 0.25f, SmallGhostAlpha = 0.32f;
        public const float SmallHaloRadius = 78, SmallHaloWidth = 4, SmallHaloAlpha = 0.7f;
        public const float SmallResumeFlashSeconds = 0.25f;
        public const float NowPulseScale = 0.08f;
        public const float ChargeMessageSeconds = 1, PinchSpeechSeconds = 1.5f, RecoveryMessageSeconds = 1;
        public const float WatchGlowWidth = 24, WatchGlowAlpha = 0.65f;
        public const float PinchEdgeWidth = 35, PinchPulseBeats = 2, PinchAlphaMin = 0.2f, PinchAlphaMax = 0.65f;
        public static readonly Color PinchTint = new Color(0.9f,0.04f,0.08f);
        public const float CutinMuteFadeSeconds = 0.05f;
        public const float ChargeClickSeconds = 0.045f, ChargeClickFrequency = 3200, ChargeClickVolume = 0.65f;
        public static readonly Rect PinchSpeech = new Rect(1030,370,320,100), PinchSpeechBody = new Rect(15,10,290,80);
        public static readonly Rect PinchTail = new Rect(980,420,70,55);
        public const string FrozenShaderPath = "Assets/Scripts/Unity/Rhythm/RhythmFrozen.shader";
        public const string SilhouetteProperty = "_Silhouette";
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
        public const float RippleSeconds = 0.65f, RippleRadius = 1200, RippleWidth = 8;
        public const int DustCount = 60;
        public const float DustRadiusMin = 1.5f, DustRadiusMax = 3.5f, DustAlpha = 0.6f;
        public const float CutinSlideFraction = 0.45f, CutinTravel = 900, CutinTitleSize = 78;
        public static readonly Rect WindowGlass = new Rect(80,100,195,670);
        // Anchor all three seated poses by the hands, with the lower body behind the table.
        public static readonly Vector2 RemiliaHands = new Vector2(512,730);
        public static readonly Vector2 RemiliaHandsPosition = new Vector2(960,785);
        public static readonly Vector2 RemiliaStandingFeet = new Vector2(960,960);
        public static readonly Color FrozenTint = new Color(0.72f,0.84f,1);
        public static readonly Rect CutinBandRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinPortraitRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinTextRect = new Rect(80,440,1000,180);
    }
}
