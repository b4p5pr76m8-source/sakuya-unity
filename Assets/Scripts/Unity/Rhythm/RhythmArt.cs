#nullable enable
using System;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    [Serializable]
    public sealed class RhythmArt
    {
        public Texture2D Sky = null!;
        public Texture2D SkyStopped = null!;
        public Texture2D Wall = null!;
        public Texture2D CurtainLeft = null!;
        public Texture2D CurtainRight = null!;
        public Texture2D CurtainLeftClosed = null!;
        public Texture2D Chandelier = null!;
        public Texture2D Candelabra = null!;
        public Texture2D Floor = null!;
        public Texture2D Table = null!;
        public Texture2D Chair = null!;
        public Texture2D RemiliaSit = null!;
        public Texture2D RemiliaEat = null!;
        public Texture2D RemiliaGrumpy = null!;
        public Texture2D FairyWalk1 = null!;
        public Texture2D FairyWalk2 = null!;
        public Texture2D FoodSalad = null!;
        public Texture2D FoodSoup = null!;
        public Texture2D FoodSteak = null!;
        public Texture2D FoodPudding = null!;
        public Texture2D SpillSalad = null!;
        public Texture2D SpillSoup = null!;
        public Texture2D SpillSteak = null!;
        public Texture2D SpillPudding = null!;
        public Texture2D SakuyaThrow = null!;
        public Texture2D KnifeFly = null!;
        public Texture2D SakuyaBow = null!;
        public Texture2D SakuyaServe = null!;
        public Texture2D RemiliaYummy = null!;
        public Texture2D FairyStumble = null!;
        public Texture2D FairyFall = null!;
        public Texture2D CirnoBlow = null!;
        public Texture2D CirnoProud = null!;
        public Texture2D CirnoShiver = null!;
        public Texture2D DaiyouseiWorry = null!;
        public Texture2D DaiyouseiBow = null!;
        public Texture2D SakuyaDash = null!;
        public Texture2D SakuyaCatch = null!;
        public Texture2D Frost = null!;
        public Texture2D PunishedCirno = null!;
        public Texture2D Cutin = null!;
        public Texture2D Band = null!;
        public Texture2D KeyVisual = null!;
        public Texture2D SakuyaWink = null!;
        public Texture2D HallBackground = null!;
        public Texture2D RemiliaBigNormal = null!;
        public Texture2D RemiliaBigHappy = null!;
        public Texture2D RemiliaBigPout = null!;
        public Texture2D HudWatchGlow = null!, HudWatchBody = null!, HudWatchGloss = null!;
        public Texture2D RemiliaFaceHappy = null!, RemiliaFacePout = null!;
        public Texture2D RemiliaFaceNormal = null!;
        public Texture2D FingerTap = null!;
        public Texture2D FingerHold = null!;
        public Texture2D HowToWatch = null!;
        public Texture2D MeilingCarry = null!;
        public Texture2D MeilingEmpty = null!;
        public Texture2D MeilingCrushed = null!;
        public Texture2D MeilingTrip = null!, MeilingKungFu = null!, MeilingBow = null!, MeilingCutin = null!;
        public bool HasTowerArt => MeilingTrip != null && MeilingKungFu != null && MeilingBow != null && MeilingCutin != null && MeilingCarry != null && MeilingEmpty != null && MeilingCrushed != null;
        public Shader FrozenShader = null!;
        public bool IsComplete => SakuyaBow != null && HudWatchGlow != null && HudWatchBody != null && HudWatchGloss != null && RemiliaFaceHappy != null && RemiliaFacePout != null && SakuyaThrow != null && KnifeFly != null && RemiliaBigNormal != null && RemiliaBigHappy != null && RemiliaBigPout != null && HowToWatch != null && SakuyaWink != null && HallBackground != null && RemiliaFaceNormal != null && FingerTap != null && FingerHold != null && FrozenShader != null &&
            Sky != null && SkyStopped != null && Wall != null && CurtainLeft != null && CurtainRight != null && CurtainLeftClosed != null && Chandelier != null && Candelabra != null && Floor != null && Table != null && Chair != null && RemiliaSit != null && RemiliaEat != null && RemiliaGrumpy != null && FairyWalk1 != null && FairyWalk2 != null && FoodSalad != null && FoodSoup != null && FoodSteak != null && FoodPudding != null && SpillSalad != null && SpillSoup != null && SpillSteak != null && SpillPudding != null && SakuyaServe != null && RemiliaYummy != null && FairyStumble != null && FairyFall != null && CirnoBlow != null && CirnoProud != null && CirnoShiver != null && DaiyouseiWorry != null && DaiyouseiBow != null && SakuyaDash != null && SakuyaCatch != null && Frost != null && PunishedCirno != null && Cutin != null && Band != null && KeyVisual != null;
    }
}
