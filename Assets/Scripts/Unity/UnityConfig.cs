#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    // Unity の表示・生成設定だけ。ゲームの px・秒は Game.Config を参照する。
    public static partial class UnityConfig
    {
        public static readonly Vector3 CameraPosition = new Vector3(0, 0, -10);
        public const float FieldOfView = 40, NearClip = .1f, FarClip = 100;
        public const float WallDepth = 20, MistressDepth = 18, AyaDepth = 19, CurtainDepth = 16;
        public const float MaidDepth = 14, ShelfDepth = 13, DishDepth = 10, VisitorDepth = 9, FoodDepth = 17.5f, CandelabraDepth = 17, WarningDepth = 7;
        public const float OverlayDepth = 6;
        public const int TargetFrameRate = 60, FirstUserLayer = 8;
        public const string FixableLayer = "Fixable", ScenePath = "Assets/Scenes/Main.unity";
        public const string ShaderName = "Sakuya/Illustration", ShaderPath = "Assets/Scripts/Unity/Illustration.shader";
        public const string ArtRoot = "Assets/Art/", VolumePath = "Assets/Rendering/TimeStop.asset";
        public const float DebugLeft = 6, DebugTop = 6, DebugWidth = 348, DebugHeight = 48;
        public const int DebugFontSize = 11;
        public const int CircleSegments = 64, StarPoints = 5;
        public const double StarInnerRadius = .4;
        public const double DarkOverlayGamma = 2.2;
    }
}
