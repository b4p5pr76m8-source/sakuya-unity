#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public static partial class RhythmUnityConfig
    {
        public const float MenuForwardSeconds = 0.6f, MenuForwardChimeDelay = 0.04f, MenuForwardFrequency = 2200;
        public const float MenuNormalSeconds = 0.07f, MenuNormalFrequency = 1250, MenuBackSeconds = 0.09f, MenuBackFrequency = 430;
        public const float MenuSoundVolume = 0.45f, MenuLatchMix = 0.45f, MenuChimeMix = 0.5f, MenuChimeHarmonicMix = 0.2f;
        public const float MenuChimeHarmonic = 2.01f, MenuChimeDecay = 8, MenuSoundDecay = 6;
        public const int TransitionSegments = 120, CurtainFolds = 9;
        public const float TransitionDialSize = 1000, TransitionDialFaceAlpha = 0.45f, TransitionHandLong = 450, TransitionHandShort = 220;
        public const float TransitionHandWidth = 14, TransitionShortWidth = 22, TransitionHandTail = 60, TransitionHubRadius = 26;
        public const float TransitionEdgeWidth = 12, TransitionEdgeGlowWidth = 34, TransitionGlowAlpha = 0.35f;
        public const float TransitionKnifeSize = 520, TransitionTrailWidth = 17, TransitionTrailCore = 6, TransitionTrailTail = 30;
        public const float TransitionFlashBorder = 7, TransitionFlashPadding = 14, TransitionFlashFillAlpha = 0.45f;
        public const float TransitionFlashGlowWidth = 60, TransitionFlashGlowAlpha = 0.8f;
        public static readonly Color TransitionFlashCream = new Color32(255,248,210,255);
        public static readonly Color TransitionFlashFill = new Color32(255,243,192,255);
        public const float CurtainGoldEdge = 20, CurtainHem = 64, CurtainHemLine = 8, CurtainFringeStep = 18, CurtainFringeWidth = 12;
        public const float CurtainShadeHeight = 0.3f, CurtainShadeAlpha = 0.55f;
        public static readonly Color TransitionDark = new Color32(27,12,19,255);
        public static readonly Color TransitionIce = new Color32(191,227,255,255);
        public static readonly Color CurtainDark = new Color32(94,20,38,255), CurtainLight = new Color32(194,58,82,255);
        public static readonly float[] CurtainFoldStops = { 0,0.2f,0.35f,0.65f,1 };
        public static readonly Color[] CurtainFoldColors = { CurtainDark,new Color32(168,44,69,255),CurtainLight,new Color32(124,28,51,255),CurtainDark };
    }
}
