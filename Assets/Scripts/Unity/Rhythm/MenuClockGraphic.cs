#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Matches the SVG's 1000-unit face, concentric circles and sixty tick marks.
    public sealed class MenuClockGraphic : MaskableGraphic
    {
        internal float FaceAlpha = 1;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var face = RhythmUnityConfig.MenuDialRed; face.a *= FaceAlpha;
            Disc(vh,RhythmUnityConfig.MenuDialFaceRadius,face);
            Ring(vh,RhythmUnityConfig.MenuDialRimRadius,RhythmUnityConfig.MenuDialRimWidth);
            Ring(vh,RhythmUnityConfig.MenuDialInnerRadius,RhythmUnityConfig.MenuDialInnerWidth);
            int perHour = RhythmUnityConfig.MenuDialTicks/RhythmUnityConfig.MenuDialHours;
            for (int i = 0; i < RhythmUnityConfig.MenuDialTicks; i++)
            {
                bool major = i%perHour == 0;
                float angle = i*Mathf.PI*2/RhythmUnityConfig.MenuDialTicks;
                var direction = new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                float inner = major ? RhythmUnityConfig.MenuDialMajorTick : RhythmUnityConfig.MenuDialMinorTick;
                float width = major ? RhythmUnityConfig.MenuDialMajorWidth : RhythmUnityConfig.MenuDialMinorWidth;
                var tangent = new Vector2(direction.y,-direction.x)*width/2;
                AddQuad(vh,Point(direction*inner-tangent),Point(direction*inner+tangent),
                    Point(direction*RhythmUnityConfig.MenuDialOuterTick+tangent),Point(direction*RhythmUnityConfig.MenuDialOuterTick-tangent),RhythmUnityConfig.MenuGold);
            }
        }
        private Vector2 Point(Vector2 p) => rectTransform.rect.center+p*(rectTransform.rect.width/RhythmUnityConfig.MenuDialUnits);
        private float Feather => RhythmUnityConfig.MenuDialEdgeFeather*RhythmUnityConfig.MenuDialUnits/rectTransform.rect.width;
        private void Disc(VertexHelper vh,float radius,Color color)
        {
            float solid = radius-Feather/2;
            for (int i = 0; i < RhythmUnityConfig.MenuDialSegments; i++)
            {
                int n = vh.currentVertCount;
                vh.AddVert(Point(Vector2.zero),color,Vector2.zero);
                vh.AddVert(Point(Direction(i)*solid),color,Vector2.zero);
                vh.AddVert(Point(Direction(i+1)*solid),color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
            Color clear = color; clear.a = 0;
            Annulus(vh,solid,radius+Feather/2,color,clear);
        }
        private static Vector2 Direction(int i)
        {
            float a = i*Mathf.PI*2/RhythmUnityConfig.MenuDialSegments; return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }
        private void Ring(VertexHelper vh,float radius,float width)
        {
            float inner = radius-width/2, outer = radius+width/2;
            float feather = Mathf.Min(Feather,width);
            Color clear = RhythmUnityConfig.MenuGold; clear.a = 0;
            Annulus(vh,inner-feather/2,inner+feather/2,clear,RhythmUnityConfig.MenuGold);
            Annulus(vh,inner+feather/2,outer-feather/2,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuGold);
            Annulus(vh,outer-feather/2,outer+feather/2,RhythmUnityConfig.MenuGold,clear);
        }
        private void Annulus(VertexHelper vh,float inner,float outer,Color innerColor,Color outerColor)
        {
            for (int i = 0; i < RhythmUnityConfig.MenuDialSegments; i++)
            {
                int n = vh.currentVertCount;
                vh.AddVert(Point(Direction(i)*inner),innerColor,Vector2.zero);
                vh.AddVert(Point(Direction(i)*outer),outerColor,Vector2.zero);
                vh.AddVert(Point(Direction(i+1)*outer),outerColor,Vector2.zero);
                vh.AddVert(Point(Direction(i+1)*inner),innerColor,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
        }
        private static void AddQuad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero); vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
    }
}
