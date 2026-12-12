#nullable enable
using System;
using UnityEngine;
namespace Sakuya.Unity
{
    internal static class UiColor
    {
        // ブラウザの sRGB 合成に近い暗さになるよう、リニア合成用の alpha に変換する。
        // 黒・暗色のオーバーレイ専用。光や画像全体のフェードには使わない。
        public static float DarkOverlayAlpha(double alpha) =>
            (float)(1 - Math.Pow(1 - alpha, UnityConfig.DarkOverlayGamma));

        // 明るい重ね色もブラウザのsRGB合成へ寄せる。UIと板で同じalpha変換。
        public static Color From(Sakuya.Presentation.Rgba c) => new Color((float)c.R,(float)c.G,(float)c.B,(float)c.A);
        public static float LightAlpha(double alpha)
        {
            double b=UnityConfig.LightBlendBase, g=UnityConfig.DarkOverlayGamma;
            return (float)((Math.Pow(b+(1-b)*Math.Max(0,Math.Min(1,alpha)),g)-Math.Pow(b,g))/(1-Math.Pow(b,g)));
        }
        public static Color Light(Color color) { color.a=LightAlpha(color.a); return color; }
        public static Color DarkOverlay(Color color)
        {
            color.a = DarkOverlayAlpha(color.a);
            return color;
        }
    }
}
