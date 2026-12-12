#nullable enable
using Sakuya.Game;
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class ViewSpace
    {
        public Camera Camera { get; }
        public ViewSpace(Camera camera) { Camera = camera; }
        public Quaternion Rotation => Quaternion.Euler(UnityConfig.CameraPitch, 0, 0);
        // depth はカメラの前方軸上の距離。板の全点を同じ投影面に置く。
        public Vector3 ToWorld(double x, double y, double depth)
        {
            float halfHeight = (float)depth * Mathf.Tan(UnityConfig.FieldOfView * Mathf.Deg2Rad / 2);
            return UnityConfig.CameraPosition + Rotation * new Vector3(
                (float)(2 * x / Config.VirtualWidth - 1) * halfHeight * (float)(Config.VirtualWidth / Config.VirtualHeight),
                (float)(1 - 2 * y / Config.VirtualHeight) * halfHeight, (float)depth);
        }
        public float PixelsToMeters(double pixels, double depth) =>
            (float)(pixels / Config.VirtualHeight) * (float)depth * Mathf.Tan(UnityConfig.FieldOfView * Mathf.Deg2Rad * (float)Config.Half) / (float)Config.Half;
        public Point? ScreenToVirtual(Vector2 point)
        {
            Rect rect = Camera.pixelRect;
            return ViewMath.ToVirtualPoint(new Point(point.x, UnityEngine.Screen.height - point.y),
                new CanvasBounds(rect.x, UnityEngine.Screen.height - rect.yMax, rect.width, rect.height));
        }
        public bool Contains(Vector2 point) => Camera.pixelRect.Contains(point);
    }
}
