#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        // Loading screen (title -> night selection), 2340 x 1080 design space.
        public static readonly Color LoadingBlack = MenuColor(0x0A0407), LoadingPink = MenuColor(0xE2778A), LoadingWatchFace = MenuColor(0x1B0C13);
        public static readonly Color[] LoadingPetalPalette = { MenuColor(0xC2183A),MenuColor(0x8E1230),MenuColor(0xE23B57) };
        public const float LoadingRightEdge = 2250;
        public static readonly Vector2 LoadingWatchCenter = new Vector2(1500,842);
        public const float LoadingWatchRadius = 74, LoadingWatchRim = 7, LoadingWatchHub = 7, LoadingFeather = 1.5f;
        public const float LoadingTickOuter = 58, LoadingTickInner = 48, LoadingTickInnerMajor = 42, LoadingTickWidth = 5;
        public const float LoadingHandLong = 44, LoadingHandShort = 26, LoadingHandWidth = 6, LoadingShortWidth = 8, LoadingShortStart = 300;
        public const int LoadingMajorTickStep = 3, LoadingPetalSegments = 12, LoadingWatchSegments = 64;
        public const float LoadingPetalHalfWidth = 18, LoadingPetalHalfHeight = 24, LoadingPetalSharpness = 0.75f;
        public static readonly Rect LoadingMain = new Rect(1610,752,480,120), LoadingSub = new Rect(1610,866,460,60);
        public const float LoadingMainSize = 92, LoadingSubSize = 44;
        // Needle dial on the night selection.
        public const float DialDragPixels = 28, NeedleGhostNearAlpha = 0.28f, NeedleGhostFarAlpha = 0.14f, NeedleGhostFullAt = 60;
        public static readonly Rect DialSurface = new Rect(0,130,1320,790);
    }
}
