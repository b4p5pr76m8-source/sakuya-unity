#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    // Unity の表示・生成設定だけ。ゲームの px・秒は Game.Config を参照する。
    public static partial class UnityConfig
    {
        // Seconds per illustration frame, advanced exclusively by world time.
        public const double WalkFrameTime=.12, CarryFrameTime=.14, SpillFrameTime=.12;
        public const double StumbleFrameTime=.12, FallFrameTime=.10, MeilingTripFrameTime=.12;
        public const double RemiliaIdleFrameTime=.24, RemiliaGrumpyFrameTime=.18, RemiliaHappyFrameTime=.16;
        public const double RemiliaEatFrameTime=Sakuya.Game.Config.Remilia.EatInterval/3;
        public const double PunishmentTime=1.0;
        public const float PunishedAyaDepth=7.84f;
        public static double CharacterFrameTime(string name)
        {
            switch(name)
            {
                case "fairy-walk": return WalkFrameTime;
                case "fairy-carry": case "meiling-carry": return CarryFrameTime;
                case "fairy-spill": return SpillFrameTime;
                case "fairy-stumble": return StumbleFrameTime;
                case "fairy-fall": return FallFrameTime;
                case "meiling-trip": return MeilingTripFrameTime;
                case "remilia-eat": return RemiliaEatFrameTime;
                case "remilia-grumpy": return RemiliaGrumpyFrameTime;
                case "remilia-happy": return RemiliaHappyFrameTime;
                default: return RemiliaIdleFrameTime;
            }
        }
        public const bool ShowPerformanceInEditor = false;
        public const double PerformanceWindowSeconds = 1, MillisecondsPerSecond = 1000;
        // Virtual px: lower-left corner of the room, immediately above the control panel.
        public static readonly Rect PerformanceRect = new Rect(6, 486, 244, 28);
        public const int PerformanceFontSize = 10;
        public static readonly Color PerformanceBackground = new Color(0, 0, 0, .75f);
        public static readonly Vector3 CameraPosition = new Vector3(0, 1.6f, 0);
        public const float CameraPitch = 5, FieldOfView = 55, NearClip = .1f, FarClip = 100;
        public const float WallDepth = 8.6f, MistressDepth = 7.95f, AyaDepth = 8.05f, CurtainDepth = 7.85f;
        public const float MaidDepth = 3.8f, ShelfDepth = 7.8f, DishDepth = 4.223191f, VisitorDepth = 3.6f, FoodDepth = 6.25f, CandelabraDepth = 4, WarningDepth = 2.8f;
        public const float OverlayDepth = 2;
        // メートルの奥行きとは独立に、移植時の板の描画順を維持する。
        public static int IllustrationOrder(float depth, bool candelabra)
        {
            if (candelabra) return 30;
            if (depth == WarningDepth) return 90;
            if (depth == VisitorDepth) return 80;
            if (depth == DishDepth) return 70;
            if (depth == ShelfDepth) return 60;
            if (depth == MaidDepth) return 50;
            if (depth == PunishedAyaDepth) return 41;
            if (depth == CurtainDepth) return 40;
            if (depth == FoodDepth) return 25;
            if (depth == MistressDepth) return 20;
            return 10;
        }
        public const int TargetFrameRate = 60, FirstUserLayer = 8;
        public const string FixableLayer = "Fixable", ScenePath = "Assets/Scenes/Main.unity";
        public const string ShaderName = "Sakuya/Illustration", ShaderPath = "Assets/Scripts/Unity/Illustration.shader";
        public const string ArtRoot = "Assets/Art/";
        public const float DebugLeft = 6, DebugTop = 6, DebugWidth = 348, DebugHeight = 48;
        public const int DebugFontSize = 11;
        public const int StrokeOrder = 110, DashOrder = 120, ParticleOrder = 130, ShadowOrder = 65;
        public const int FxDiscSize = 32, LineRoundVertices = 8;
        public const float FxDiscSoftness = .5f, StrokeHaloAlpha = .16f, StrokeHaloWidth = 8f;
        public const double TipSparkSpeed = 17, TipSparkOrbit = 6, LightBlendBase = .25;
        public const int CircleSegments = 64, StarPoints = 5;
        public const double StarInnerRadius = .4;
        public const float TipSparkScale=1.5f;
        // 96 dust + 64 accident fragments/drops + 35 feedback dots + 5 happy sparkles = 200.
        public const int TotalParticleLimit=200, TipParticleReserve=2;
        public const int FeedbackDotLimit=TotalParticleLimit-TimeStopSettings.DustCount-Sakuya.Presentation.ActingSettings.WorldParticleLimit-Sakuya.Presentation.ActingSettings.SparkleCount;
        public static readonly Color BoardAmbient=new Color(.84f,.78f,.74f,1);
        public static readonly Color ShardColor=new Color(.85f,.79f,.65f,1);
        public static Color SauceColor(double alpha) => new Color(.56f,.16f,.045f,(float)alpha);
        public const double DarkOverlayGamma = 2.2;
    }
}
