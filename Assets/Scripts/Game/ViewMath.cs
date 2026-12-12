#nullable enable
using System;
namespace Sakuya.Game
{
    public readonly struct CanvasBounds
    {
        public double Left { get; }
        public double Top { get; }
        public double Width { get; }
        public double Height { get; }
        public CanvasBounds(double left, double top, double width, double height)
        { Left = left; Top = top; Width = width; Height = height; }
    }
    public static class ViewMath
    {
        // pointer.ts の計算部分のみ。キャプチャ中の範囲外座標も丸めない。
        public static Point? ToVirtualPoint(Point client, CanvasBounds bounds)
            => bounds.Width <= Config.Zero || bounds.Height <= Config.Zero ? (Point?)null
                : new Point((client.X - bounds.Left) * Config.VirtualWidth / bounds.Width,
                    (client.Y - bounds.Top) * Config.VirtualHeight / bounds.Height);
        public static double Distance(Point a, Point b)
        {
            double x = a.X - b.X, y = a.Y - b.Y;
            return JsMath.Hypot(x, y);
        }
    }
}
