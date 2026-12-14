#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal static class RhythmVisualUi
    {
        public static RectTransform Layer(Transform parent, string name) =>
            RhythmUiFactory.Rect(parent,name,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
        public static RawImage Raw(Transform parent, string name, Texture texture, Material? material = null)
        {
            var image = RhythmUiFactory.Rect(parent,name,new Rect()).gameObject.AddComponent<RawImage>();
            image.texture = texture; image.material = material; image.raycastTarget = false;
            image.rectTransform.pivot = RhythmUnityConfig.Center; return image;
        }
        public static RawImage RawRect(Transform parent, string name, Texture texture, Rect rect, Material? material = null)
        {
            var image = Raw(parent,name,texture,material);
            image.rectTransform.pivot = RhythmUnityConfig.TopLeft;
            image.rectTransform.anchoredPosition = new Vector2(rect.x,-rect.y);
            image.rectTransform.sizeDelta = rect.size;
            return image;
        }
        public static void Feet(RawImage image, Texture texture, float x, float y, float height, bool flip = false)
        {
            Place(image,texture,x,y,height,1,flip);
            image.rectTransform.pivot = new Vector2(0.5f,RhythmUnityConfig.CharacterFootInset/RhythmUnityConfig.CharacterCanvasSize);
        }
        public static void Place(RawImage image, Texture texture, float x, float y, float height, float alpha = 1, bool flip = false)
        {
            image.texture = texture;
            image.rectTransform.anchoredPosition = new Vector2(x,-y);
            image.rectTransform.sizeDelta = new Vector2(height*texture.width/texture.height,height);
            image.uvRect = new Rect(flip ? 1 : 0,0,flip ? -1 : 1,1);
            Alpha(image,alpha);
        }
        public static void Alpha(Graphic image, float value) { var c = image.color; c.a = value; image.color = c; }
        public static RhythmDisc Disc(Transform parent, string name, Vector2 center, float radius, Color color, Material? material = null, float width = 0)
        {
            var rt = RhythmUiFactory.Rect(parent,name,new Rect(center.x-radius,center.y-radius,radius*2,radius*2));
            rt.gameObject.AddComponent<CanvasRenderer>();
            var graphic = rt.gameObject.AddComponent<RhythmDisc>();
            graphic.color = color; graphic.material = material; graphic.Width = width; graphic.raycastTarget = false; return graphic;
        }
    }
    public sealed class RhythmDisc : MaskableGraphic
    {
        internal float Width;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var rect = rectTransform.rect; Vector2 center = rect.center;
            float radius = rect.width/2, inner = Width > 0 ? Mathf.Max(0,radius-Width) : 0;
            for (int i = 0; i < RhythmUnityConfig.CircleSegments; i++)
            {
                float a = i*Mathf.PI*2/RhythmUnityConfig.CircleSegments, b = (i+1)*Mathf.PI*2/RhythmUnityConfig.CircleSegments;
                Vector2 u = new Vector2(Mathf.Cos(a),Mathf.Sin(a)), v = new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                int n = vh.currentVertCount;
                vh.AddVert(center+u*inner,color,Vector2.zero); vh.AddVert(center+u*radius,color,Vector2.zero);
                vh.AddVert(center+v*radius,color,Vector2.zero); vh.AddVert(center+v*inner,color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
