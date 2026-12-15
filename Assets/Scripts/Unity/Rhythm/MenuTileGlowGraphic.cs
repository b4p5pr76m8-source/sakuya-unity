#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public sealed class MenuTileGlowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            // CSS blur radius is twice sigma. Parallel rounded contours keep the
            // corners soft, with shared vertex alpha instead of flat rectangular bands.
            float sigma = RhythmUnityConfig.MenuTileGlowWidth/2;
            float extent = sigma*RhythmUnityConfig.MenuTileGlowExtentInSigma;
            float tail = Mathf.Exp(-extent*extent/(2*sigma*sigma));
            int corners = RhythmUnityConfig.MenuTileGlowCornerSegments;
            int points = 4*(corners+1);
            for (int ring = 0; ring <= RhythmUnityConfig.MenuTileGlowSteps; ring++)
            {
                float distance = extent*ring/RhythmUnityConfig.MenuTileGlowSteps;
                Color tint = RhythmUnityConfig.MenuGold;
                tint.a = RhythmUnityConfig.MenuTileGlowAlpha/2*
                    (Mathf.Exp(-distance*distance/(2*sigma*sigma))-tail)/(1-tail);
                for (int corner = 0; corner < 4; corner++)
                {
                    Vector2 center = new Vector2(corner == 0 || corner == 3 ? r.xMax : r.xMin,
                        corner < 2 ? r.yMax : r.yMin);
                    for (int sample = 0; sample <= corners; sample++)
                    {
                        float angle = (corner+(float)sample/corners)*Mathf.PI/2;
                        vh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*distance,tint,Vector2.zero);
                    }
                }
                if (ring == 0) continue;
                int previous = (ring-1)*points, current = ring*points;
                for (int point = 0; point < points; point++)
                {
                    int next = (point+1)%points;
                    vh.AddTriangle(previous+point,current+point,current+next);
                    vh.AddTriangle(previous+point,current+next,previous+next);
                }
            }
        }
    }
}
