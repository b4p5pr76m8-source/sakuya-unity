#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    // S1 のメートル寸法・造形・光。ロジックの座標は Game.Config をそのまま使う。
    public static class RoomSettings
    {
        public const string Root = "Assets/Room", Meshes = Root + "/Meshes", Materials = Root + "/Materials";
        public const string Profile = Root + "/RoomLighting.asset";
        public const float Width = 6, Length = 8.6f, Height = 4.3f, WallSlope = -.16f;
        // 天板の手前は固定。短い垂れの下に脚と床を見せる。
        public const float TableHeight = .78f, TableFrontY = 369, Thickness = .055f;
        // TableDepth はカメラの前方軸上の距離。ToWorld と同じ回転で world z に直す。
        public static float TableFrontZ
        {
            get
            {
                float pitch = UnityConfig.CameraPitch * Mathf.Deg2Rad;
                return UnityConfig.CameraPosition.z + TableDepth(TableFrontY) *
                    (Mathf.Cos(pitch) + TableRayY(TableFrontY) * Mathf.Sin(pitch));
            }
        }
        public const float ClothDrop = .26f, ClothHemHeight = .012f, ClothEmission = .12f;
        public const float TableLegWidth = .09f, TableLegInset = .13f;
        public const float TableShadowHeight = .028f, TableShadowAlpha = .18f;
        public const float StandColumnWidth = .045f, StandBaseWidth = .24f, StandBaseHeight = .045f;
        public const float StandCapWidth = .12f, StandCapHeight = .025f, StandFloorOffsetPixels = 48;
        public const float PanelHeight = 1.1f, Trim = .045f, Inset = .025f;
        public const float ShelfProjection = .16f, ShelfLipPixels = 3, FramePixels = 4;
        public const float ChairDepth = 8.1f, ChairSeatDepth = .45f, ChairArmHeight = .25f;
        public const int ShadowResolution = 1024;
        public const float ShadowDistance = 12;
        public const float WallIntensity = 2.6f, TableIntensity = 2.4f;
        public const float WallLightRange = 6.5f, WallLightInset = .45f, TableLightRange = 8;
        public static readonly Vector3 TableLightPosition = new Vector3(0, 2.65f, 4.8f);
        public static readonly Vector3 CeilingLightPosition = new Vector3(0, 3.35f, 6.4f);
        public const float CeilingIntensity = .3f, CeilingRange = 5;
        public static readonly Vector2 CupboardLightPixels = new Vector2(300, 160);
        public const float CupboardLightInset = .75f, CupboardIntensity = .6f, CupboardRange = 3;
        public const float MoonIntensity = .35f, MoonRange = 12, MoonAngle = 55;
        public const float FlickerSpeed = 2.4f, FlickerAmount = .07f, FlickerMotion = .009f;
        public const float FlameWidth = .045f, FlameHeight = .13f, CandleWidth = .035f, CandleHeight = .22f;
        public const float ArmWidth = .025f, ArmSpan = .32f, LightOffset = .12f;
        public const float IllustrationLightStrength = .1f, IllustrationLightCap = .22f;
        public const int LightCount = 3;
        public const int TotalLightCount = 6;
        public const float BloomIntensity = .3f, BloomThreshold = 1.1f, BloomScatter = .45f;
        public const float VignetteIntensity = .3f, VignetteSmoothness = .45f;
        public const float MatteSmoothness = .12f, WoodSmoothness = .24f, GoldSmoothness = .48f, GoldMetallic = .65f;
        public const float FlameEmission = 5, GoldEmission = .06f;
        public static readonly Color Wallpaper = new Color(.43f,.075f,.115f);
        public static readonly Color Wood = new Color(.25f,.12f,.075f);
        public static readonly Color Cloth = new Color(.96f,.95f,.92f);
        public static readonly Color Velvet = new Color(.40f,.025f,.055f);
        public static readonly Color Gold = new Color(.76f,.51f,.22f);
        public static readonly Color Floor = new Color(.32f,.255f,.225f);
        public static readonly Color Ambient = new Color(.16f,.09f,.09f);
        public static readonly Color Candle = new Color(1,.6f,.3f);
        public static readonly Color TableLight = new Color(1,.8f,.56f);
        public static readonly Color FillLight = new Color(1,.7f,.45f);
        public static readonly Color Moon = new Color(.28f,.43f,.85f);
        public static readonly Color NightTop = new Color(.015f,.022f,.065f), NightBottom = new Color(.10f,.12f,.24f);
        public const int SkySize = 32;
        // カーテンのロジック座標は固定。開口の脇だけに夜空を残す。
        public static readonly Rect Window = new Rect(24,93,96,208);
        public static readonly Rect Banner = new Rect(154,86,52,118);
        public static readonly Rect BannerCrop = new Rect(.425f,.164f,.15f,.211f);
        public static readonly Rect Chair = new Rect(139,236,82,100);
        public static readonly Vector2[] Sconces = { new Vector2(134,231), new Vector2(222,231) };
        public static readonly float[] MullionX = { 46,70,94 }, MullionY = { 155,185,215,245,275 };
        public static readonly float[] Pilasters = { 8,134,222,352 };
        public const float PilasterPixels = 7, BeamWidth = .16f, BeamHeight = .23f;
        public const float ArchThickness = .075f;
        public static readonly Vector2[] ArchPath = {
            new Vector2(0,104), new Vector2(.12f,83), new Vector2(.3f,70),
            new Vector2(.7f,70), new Vector2(.88f,83), new Vector2(1,104)
        };
        public static readonly float[] BeamZ = { 3,5.6f,8.1f };
        public const float RunnerFraction = .31f, GoldBandFraction = .012f, CarpetWidth = 3.7f, CarpetFront = 1.5f;
        public const float RunnerMotifSpacing = .65f, RunnerMotifLength = .20f, RunnerMotifWidthFraction = .22f, RunnerMotifStroke = .009f;
        public const float TableLeft = 132, TableRight = 227, HeadX = 180;
        public const float ShelfTop = 125, ShelfBottom = 225, ShelfLeft = 235, ShelfRight = 340;
        // 皿の中心は動かさず、下端 (176 / 206px) に棚の手前を合わせる。
        public static readonly float[] ShelfLevels = {
            (float)(Config.Layout.Slots[0].Y + Config.Art.ShelfPlateSize / 2),
            (float)(Config.Layout.Slots[2].Y + Config.Art.ShelfPlateSize / 2)
        };
        public const float ShelfWoodFramePixels = 7, ShelfCrownInset = .19f;
        public static readonly Rect ShelfCrown = new Rect(278, 110, 18, 12);
        public static readonly Vector2[] ShelfBatWing = {
            new Vector2(287,116), new Vector2(277,110), new Vector2(263,108),
            new Vector2(269,117), new Vector2(277,116), new Vector2(281,122)
        };
        public static float TableDepth(double y)
        {
            float pitch = UnityConfig.CameraPitch * Mathf.Deg2Rad;
            return (UnityConfig.CameraPosition.y - TableHeight) / (Mathf.Sin(pitch) - TableRayY(y) * Mathf.Cos(pitch));
        }
        // 台の接地点を足元の48px下に投影。上端は絵と同じ画面点のレイ上に戻す。
        // 板の TableDepth は変えず、3D の台だけを奥へ置いて床を画面内に見せる。
        public static float CandelabraStandDepth(double y)
        {
            float pitch = UnityConfig.CameraPitch * Mathf.Deg2Rad;
            float floorRay = TableRayY(y+StandFloorOffsetPixels);
            float floorDepth = (UnityConfig.CameraPosition.y-Inset)/(Mathf.Sin(pitch)-floorRay*Mathf.Cos(pitch));
            float z = floorDepth*(Mathf.Cos(pitch)+floorRay*Mathf.Sin(pitch));
            return z/(Mathf.Cos(pitch)+TableRayY(y)*Mathf.Sin(pitch));
        }
        private static float TableRayY(double y) =>
            (1 - 2 * (float)y / (float)Config.VirtualHeight) * Mathf.Tan(UnityConfig.FieldOfView * Mathf.Deg2Rad / 2);
    }
}
