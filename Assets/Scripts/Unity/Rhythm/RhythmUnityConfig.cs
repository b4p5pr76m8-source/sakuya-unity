#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static class RhythmUnityConfig
    {
        public const string ScenePath = "Assets/Scenes/Rhythm.unity";
        public const string ChartFolder = "Assets/Rhythm/Charts";
        public const string ChartPath = ChartFolder + "/sakuya-theme.json";
        public const string MusicFolder = "Assets/Rhythm/Music/";
        public const string MusicPath = MusicFolder + "sakuya-theme.wav";
        public const string BackgroundPath = "Assets/Art/Rhythm/hall-background.png";
        public const string FontPath = "Assets/Fonts/ZenKakuGothicNew-Bold SDF.asset";
        public const string TextPath = "Assets/Rhythm/Text/ja.json";
        public const string CalibrationKey = "Sakuya.Rhythm.CalibrationMs";
        public const int Seed = 42, MouseId = -1, ZId = -2, XId = -3;
        public const double ScheduleLead = 0.5;
        public const float FrozenCutoff = 800, NormalCutoff = 22000, FrozenVolume = 0.7f;
        public const int SampleRate = 44100;
        public const float TickSeconds = 0.025f, TapSeconds = 0.045f, TickFrequency = 2200, TapFrequency = 1200, SoundVolume = 0.22f;
        public const float JudgeOutline = 0.2f;
        public const float RingWidth = 6, HoldWidth = 10, HoldGap = 16, BonusRadius = 52, WatchHandLength = 65;
        public const int CircleSegments = 96;
        public const float FeedbackSeconds = 0.5f, FeedbackExpand = 110, FeedbackTextY = 95;
        public const float CaptionSize = 28, ValueSize = 40, HeadingSize = 54, JudgeSize = 48;
        public const float PanelBorder = 6, PanelRadius = 28;
        public const int PanelTextureSize = 128;
        public const float PanelSpriteBorder = 40;
        public const float CameraDepth = -10, NearClip = 0.1f, FarClip = 100;
        public static readonly Vector2 ScreenSize = new Vector2(1920,1080);
        public static readonly Vector2 TopLeft = new Vector2(0,1), Center = new Vector2(0.5f,0.5f);
        public static readonly Vector2 ShadowOffset = new Vector2(5,-7);
        public static readonly Color Gold = new Color(1,0.83f,0.32f), White = new Color(1,0.98f,0.88f);
        public static readonly Color Bonus = new Color(0.46f,0.93f,1), Miss = new Color(1,0.42f,0.48f);
        public static readonly Color Cream = new Color(1,0.94f,0.79f), Ink = new Color(0.2f,0.12f,0.16f);
        public static readonly Color Shadow = new Color(0.08f,0.03f,0.06f,0.7f), Mood = new Color(0.35f,0.65f,0.4f);
        public static readonly Color BarBack = new Color(0.3f,0.22f,0.25f), Dim = new Color(0,0,0,0.55f);
        public static readonly Rect MoodPanel = new Rect(40,30,530,132), ScorePanel = new Rect(610,30,360,132);
        public static readonly Rect ComboPanel = new Rect(1010,30,330,132), FeverPanel = new Rect(1380,30,500,132);
        public static readonly Rect PanelLabel = new Rect(24,12,450,44), PanelValue = new Rect(24,57,300,60);
        public static readonly Rect MoodBar = new Rect(24,78,482,24), FeverBar = new Rect(24,78,452,24);
        public static readonly Rect ResultPanel = new Rect(450,170,1020,800), ResultTitle = new Rect(40,24,940,80);
        public const float ResultRowY = 124, ResultRowStep = 65, ResultPadding = 60, ResultRowWidth = 900;
        public static readonly Rect OffsetLabel = new Rect(60,570,900,58), MinusButton = new Rect(225,638,110,70);
        public static readonly Rect OffsetNumber = new Rect(345,638,330,70), PlusButton = new Rect(685,638,110,70);
        public static readonly Rect RetryButton = new Rect(300,722,420,64);
        public static readonly Vector2 FeedbackTextSize = new Vector2(300,80);
    }
}
