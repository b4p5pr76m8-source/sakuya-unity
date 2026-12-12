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

        public static Color DarkOverlay(Color color)
        {
            color.a = DarkOverlayAlpha(color.a);
            return color;
        }
    }
}
