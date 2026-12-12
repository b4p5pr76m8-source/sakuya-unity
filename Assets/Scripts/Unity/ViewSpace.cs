#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class ViewSpace
    {
        public Camera Camera { get; }
        public ViewSpace(Camera camera) { Camera = camera; }
        // depth はカメラの前方軸上の距離。板の全点を同じ投影面に置く。
        public Vector3 ToWorld(double x, double y, double depth) => Camera.ViewportToWorldPoint(new Vector3(
            (float)(x / Config.VirtualWidth), (float)(Config.One - y / Config.VirtualHeight), (float)depth));
        public float PixelsToMeters(double pixels, double depth) =>
            (float)(pixels / Config.VirtualHeight) * (float)depth * Mathf.Tan(Camera.fieldOfView * Mathf.Deg2Rad * (float)Config.Half) / (float)Config.Half;
        public Point? ScreenToVirtual(Vector2 point)
        {
            Rect rect = Camera.pixelRect;
            return ViewMath.ToVirtualPoint(new Point(point.x, UnityEngine.Screen.height - point.y),
                new CanvasBounds(rect.x, UnityEngine.Screen.height - rect.yMax, rect.width, rect.height));
        }
        public bool Contains(Vector2 point) => Camera.pixelRect.Contains(point);
    }
}
