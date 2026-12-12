#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    // 4辺と60本の目盛りを1枚の UI メッシュにまとめる。
    public sealed class ClockFrameGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = rectTransform.rect;
            r.xMin += TimeStopSettings.FrameInset; r.xMax -= TimeStopSettings.FrameInset;
            r.yMin += TimeStopSettings.FrameInset; r.yMax -= TimeStopSettings.FrameInset;
            Vector2[] corners = { new Vector2(r.xMin,r.yMin), new Vector2(r.xMax,r.yMin),
                new Vector2(r.xMax,r.yMax), new Vector2(r.xMin,r.yMax) };
            for (int i = 0; i < corners.Length; i++) Line(mesh,corners[i],corners[(i+1)%corners.Length]);
            Vector2 half = r.size / 2;
            for (int i = 0; i < TimeStopSettings.TickCount; i++)
            {
                float angle = i * Mathf.PI * 2 / TimeStopSettings.TickCount;
                Vector2 direction = new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                float scale = Mathf.Min(half.x/Mathf.Max(Mathf.Abs(direction.x),Mathf.Epsilon),
                    half.y/Mathf.Max(Mathf.Abs(direction.y),Mathf.Epsilon));
                Vector2 start = r.center + direction*scale;
                float length = i % TimeStopSettings.MajorTickEvery == 0 ? TimeStopSettings.MajorTickLength : TimeStopSettings.TickLength;
                Line(mesh,start,start-direction*length);
            }
        }
        private void Line(VertexHelper mesh, Vector2 a, Vector2 b)
        {
            Vector2 normal = new Vector2(-(b-a).y,(b-a).x).normalized * TimeStopSettings.FrameWidth / 2;
            int index = mesh.currentVertCount;
            mesh.AddVert(a-normal,color,Vector2.zero); mesh.AddVert(a+normal,color,Vector2.zero);
            mesh.AddVert(b+normal,color,Vector2.zero); mesh.AddVert(b-normal,color,Vector2.zero);
            mesh.AddTriangle(index,index+1,index+2); mesh.AddTriangle(index,index+2,index+3);
        }
    }
}
