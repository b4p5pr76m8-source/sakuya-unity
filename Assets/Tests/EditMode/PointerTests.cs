#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Game.Config;
namespace Sakuya.Tests
{
    public sealed class PointerTests
    {
        // 元テスト: 横画面の黒帯と拡大率を考慮する
        [Test]
        public void Case01()
        {
            Equal(ViewMath.ToVirtualPoint(new Point(640, 640), new CanvasBounds(280, 0, 720, 1280)), new Point(180, 320));
        }

        // 元テスト: 縦画面の黒帯と縮小率を考慮する
        [Test]
        public void Case02()
        {
            Equal(ViewMath.ToVirtualPoint(new Point(135, 320), new CanvasBounds(0, 80, 270, 480)), new Point(180, 320));
        }

        // 元テスト: DPR ではなく CSS 矩形を使い、右下が (360,640) になる
        [Test]
        public void Case03()
        {
            Equal(ViewMath.ToVirtualPoint(new Point(370, 660), new CanvasBounds(10, 20, 360, 640)), new Point(360, 640));
        }

        // 元テスト: キャプチャ中に画面外へ動いても座標を丸めない
        [Test]
        public void Case04()
        {
            Equal(ViewMath.ToVirtualPoint(new Point(-10, 700), new CanvasBounds(10, 20, 360, 640)), new Point(-20, 680));
        }

        // 元テスト: サイズのない矩形では変換しない
        [Test]
        public void Case05()
        {
            Equal(ViewMath.ToVirtualPoint(new Point(0, 0), new CanvasBounds(0, 0, 0, 640)), null);
            Equal(ViewMath.ToVirtualPoint(new Point(0, 0), new CanvasBounds(0, 0, 360, 0)), null);
        }

    }
}
