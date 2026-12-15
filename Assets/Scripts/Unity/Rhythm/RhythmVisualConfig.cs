#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public static readonly Rect NowPromptRect = new Rect(710,230,500,540);
        public static readonly Rect NowWatchRect = new Rect(80,0,340,340), NowTextRect = new Rect(0,350,500,130);
        public static readonly Vector2 NowPromptCenter = new Vector2(960,-500);
        public const float NowPulseScale = 0.08f;
        public const float ChargeMessageSeconds = 1, PinchSpeechSeconds = 1.5f, RecoveryMessageSeconds = 1;
        public const float ChargeDotRadius = 13, ChargeDotY = 90, ChargeDotPadding = 32;
        public const float ChargeFlashSeconds = 0.3f, WatchGlowWidth = 24, WatchGlowAlpha = 0.65f;
        public const float PinchEdgeWidth = 35, PinchPulseBeats = 2, PinchAlphaMin = 0.2f, PinchAlphaMax = 0.65f;
        public static readonly Color PinchTint = new Color(0.9f,0.04f,0.08f);
        public const float CutinMuteFadeSeconds = 0.05f;
        public const float ChargeClickSeconds = 0.045f, ChargeClickFrequency = 3200, ChargeClickVolume = 0.65f;
        public static readonly Rect PinchSpeech = new Rect(1030,370,320,100), PinchSpeechBody = new Rect(15,10,290,80);
        public static readonly Rect PinchTail = new Rect(980,420,70,55), MoodRecoveryText = new Rect(400,30,160,70);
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
        public const float ChargeGlowBeats = 2, ChargeGlowMinimum = 0.65f;
        public static readonly Rect WindowGlass = new Rect(80,100,195,670);
        // Anchor all three seated poses by the hands, with the lower body behind the table.
        public static readonly Vector2 RemiliaHands = new Vector2(512,730);
        public static readonly Vector2 RemiliaHandsPosition = new Vector2(960,785);
        public static readonly Vector2 RemiliaStandingFeet = new Vector2(960,960);
        public static readonly Color FrozenTint = new Color(0.72f,0.84f,1);
        public static readonly Rect CutinBandRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinPortraitRect = new Rect(0,180,1920,720);
        public static readonly Rect CutinTextRect = new Rect(80,440,1000,180);
        public static readonly Rect ChargeReadyRect = new Rect(0,138,500,48);
    }
}
