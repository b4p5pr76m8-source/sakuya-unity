#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public sealed class CalibrationRing : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Vector2 center = rectTransform.rect.center;
            for (int i = 0; i < RhythmUnityConfig.CircleSegments; i++)
            {
                float a = 2 * Mathf.PI * i / RhythmUnityConfig.CircleSegments;
                float b = 2 * Mathf.PI * (i+1) / RhythmUnityConfig.CircleSegments;
                Vector2 u = new Vector2(Mathf.Cos(a),Mathf.Sin(a)), v = new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                float outer = RhythmUnityConfig.CalibrationRingRadius, inner = outer - RhythmUnityConfig.RingWidth;
                int start = vh.currentVertCount;
                vh.AddVert(center+u*inner,color,Vector2.zero); vh.AddVert(center+u*outer,color,Vector2.zero);
                vh.AddVert(center+v*outer,color,Vector2.zero); vh.AddVert(center+v*inner,color,Vector2.zero);
                vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}
