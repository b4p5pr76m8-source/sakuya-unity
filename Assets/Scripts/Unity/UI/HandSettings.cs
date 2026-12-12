#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    public static class HandSettings
    {
        public const string ArtName="sakuya-hand";
        // 差し替え絵の矩形は S4 のまま。以下は仮の手だけの描画設定。
        public static readonly Rect Bounds=new Rect(242,554,118,116);
        public static readonly Vector2 Wrist=new Vector2(340,633);
        public const float BreathPixels=1.5f,BreathHz=.28f,WristDegrees=3,WindResponse=.09f,MoodOpacity=.75f;
        public static readonly Color Glove=new Color(.95f,.95f,.93f),Shade=new Color(.74f,.77f,.79f),
            Outline=new Color(.28f,.31f,.36f),Sleeve=new Color(.055f,.065f,.10f),Frill=new Color(.99f,.98f,.96f);
        public const int RasterSamples=4;
        public const float OutlinePixels=.8f,ShadowInset=1.6f,ShadowDrop=2.5f;
        public static readonly Rect Cuff=new Rect(324,612,72,66),Palm=new Rect(270,593,75,49);
        // 下側の丸みから右下の手首へつながる、握った掌。
        public static readonly Vector2[] PalmShape={
            new Vector2(-.92f,.48f),new Vector2(-.74f,.86f),new Vector2(-.32f,1),
            new Vector2(.25f,.86f),new Vector2(.68f,.40f),new Vector2(.96f,-.15f),
            new Vector2(1,-.48f),new Vector2(.66f,-.94f),new Vector2(.36f,-1),
            new Vector2(-.12f,-.84f),new Vector2(-.56f,-.52f),new Vector2(-.86f,-.08f),new Vector2(-1,.20f)};
        public static readonly Vector2[] SleeveShape={
            new Vector2(-1,.46f),new Vector2(-.38f,1),new Vector2(1,-.62f),
            new Vector2(1,-1),new Vector2(.26f,-1)};
        // 親指は左の金縁、残りの3本は右下の金縁の内側に少しだけ重ねる。
        // ゲージ（半径48）の外周とヒント（右端245）には届かせない。
        public static readonly Rect[] Fingers={new Rect(266,580,13,29),new Rect(334,577,11,24),new Rect(328,588,11,23),new Rect(318,598,11,20)};
        public static readonly float[] FingerAngles={-24,-22,-34,-46};
        public const int Frills=6;
        public static readonly Vector2 FrillStart=new Vector2(323,635),FrillStep=new Vector2(5,-3.8f);
        public static readonly Vector2 FrillSize=new Vector2(10,17);
        public const float FrillAngle=42;
    }
}
