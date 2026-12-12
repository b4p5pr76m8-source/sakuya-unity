#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    public static class HandSettings
    {
        public const string ArtName="sakuya-hand";
        // watch は既存の位置・大きさを保つ。差し替え絵はこの矩形に収める。
        public static readonly Rect Bounds=new Rect(242,554,118,116);
        public static readonly Vector2 Wrist=new Vector2(324,642);
        public const float BreathPixels=1.5f,BreathHz=.28f,WristDegrees=3,WindResponse=.09f,MoodOpacity=.75f;
        public static readonly Color Glove=new Color(.96f,.95f,.91f),Shade=new Color(.57f,.61f,.66f),Sleeve=new Color(.055f,.065f,.09f);
        public const float EdgeInset=.94f;
        public const int Frills=7;
        public const float FrillRise=6,FrillWidth=12,FrillHeight=15,FrillAngle=3;
        public static readonly Rect Cuff=new Rect(296,629,57,40),Palm=new Rect(279,596,59,45);
        public static readonly Rect[] Fingers={new Rect(270,590,18,35),new Rect(318,580,15,37),new Rect(326,590,14,34),new Rect(330,604,13,28)};
        public static readonly float[] FingerAngles={-32,12,18,25};
        public static readonly Vector2[] Silhouette={new Vector2(-.6f,-1),new Vector2(.55f,-1),new Vector2(.92f,-.3f),new Vector2(.86f,.55f),new Vector2(.5f,1),new Vector2(-.3f,.9f),new Vector2(-.9f,.2f),new Vector2(-1,-.4f)};
        public static readonly Vector2[] FingerShape={new Vector2(-.65f,-1),new Vector2(.65f,-1),new Vector2(.95f,.55f),new Vector2(.6f,.92f),new Vector2(0,1),new Vector2(-.7f,.85f),new Vector2(-1,.5f)};
    }
}
