#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    public static partial class UnityConfig
    {
        // Config にない Unity 固有の UI 設定はここに集める。
        public const int UiLayer = 5, UiSortOrder = 100;
        public const float UiPlaneDistance = 1, UiPixelsPerUnit = 100;
        public const float TextBoxHeightFactor = 2;
        public const float UnderlaySoftness = .3f, UnderlayOffsetY = -1;
        public const int UiTextureSize = 256, FontAtlasSize = 2048, FontPointSize = 90, FontPadding = 12;
        public const string HeadingSource = "Assets/Fonts/ShipporiMinchoB1-ExtraBold.ttf";
        public const string BodySource = "Assets/Fonts/ZenKakuGothicNew-Bold.ttf";
        public const string HeadingAsset = "Assets/Fonts/ShipporiMinchoB1-ExtraBold SDF.asset";
        public const string BodyAsset = "Assets/Fonts/ZenKakuGothicNew-Bold SDF.asset";
        public const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        public const string FontShader = "TextMeshPro/Distance Field";
        public const string Credit = "東方Projectの二次創作です", StartLabel = "はじめる", RetryLabel = "もう一夜", TitleLabel = "タイトルへ";
        public const string NoVisitors = "今夜の来客はおしまい", NextVisitor = "次の来客　", CutinLabel = "時よ、止まれ";
        public const string SuccessHeading = "夜明け", FailureHeading = "お嬢様はおかんむり";
        public static readonly string[] ResultLabels = { "完璧", "瀟洒", "まあまあ", "まとめ直し", "割れた皿", "残りごきげん" };
        public static readonly Color GoldShadow = new Color(0, 0, 0, .55f);
        public static readonly Color HudFill = new Color(28f/255,10f/255,16f/255,.88f);
        public static readonly Color TitleBandFill = new Color(12f/255,4f/255,12f/255,.6f);
        public static readonly Vector2 TopLeft = new Vector2(0, 1);
        public const int WatchRasterScale = 2;
        public static Rect UiRect(double x,double y,double width,double height) => new Rect((float)x,(float)y,(float)width,(float)height);
    }
}
