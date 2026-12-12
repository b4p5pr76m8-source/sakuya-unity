#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    // 表示専用。ゲームの時間・ゲージ・時計座標は Game.Config のまま。
    public static class TimeStopSettings
    {
        public const string ShaderPath = "Assets/Scripts/Unity/TimeStop/TimeStop.shader";
        public const float RippleSeconds = .3f, RippleWidth = .025f, RimWidth = .002f;
        public const float Distortion = .007f, RimBrightness = .35f, Exposure = 1.42f, Lift = .065f;
        public const float SilverHighlightLow = .2f, SilverHighlightHigh = .8f, SilverHighlightMix = .75f;
        public static readonly Color Silver = new Color(.61f, .83f, 1f);
        public const float CameraDolly = .25f, CameraOrbitDegrees = 4f, CameraPivotDepth = UnityConfig.DishDepth;
        public const float OutlinePixels = 2f, OutlinePeriod = 2.4f, OutlineMinAlpha = .3f, OutlineMaxAlpha = .8f;
        public const float FrameFadeSeconds = .2f, FrameAlpha = .26f, FrameInset = 7f, FrameWidth = .65f;
        public const int TickCount = 60, MajorTickEvery = 5;
        public const float TickLength = 4f, MajorTickLength = 8f;
        public static readonly Color FrameColor = new Color(.78f, .86f, .95f);
        public static readonly Color FrozenFlame = new Color(.63f, .82f, 1f);
        public const float FrozenIntensity = .72f, FrozenEmission = 2.2f;
        public const int DustCount = 280;
        public const float DustNear = 1.4f, DustFar = 6.3f, DustMinSize = .012f, DustMaxSize = .027f;
        public const float DustAlpha = .8f, DustLifetime = 100000f;
        public const float DustTop = .16f, DustBottom = .76f, DustTwinkleHz = .8f, DustTwinkleDepth = .28f;
        public const float DustStepX = .61803399f, DustStepY = .75487767f, DustStepZ = .56984029f;
        public const uint DustSeed = 0x51A2u;
        public const string DustShaderPath = "Assets/Scripts/Unity/TimeStop/FrozenDust.shader";
    }
}
