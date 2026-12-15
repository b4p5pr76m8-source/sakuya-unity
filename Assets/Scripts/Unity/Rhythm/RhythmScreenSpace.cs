#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // A centered, fixed logical rect is the only screen/logical conversion authority.
    public sealed class RhythmScreenSpace
    {
        private readonly RectTransform root;
        public RhythmScreenSpace(RectTransform root) { this.root = root; }
        public Rect Viewport
        {
            get
            {
                var size = ((RectTransform)root.parent).rect.size;
                return new Rect((RhythmUnityConfig.ScreenSize-size)/2,size);
            }
        }
        public Sakuya.Rhythm.RhythmMenuLayout MenuLayout
        {
            get
            {
                var v = Viewport;
                var safe = Screen.safeArea;
                float left = Mathf.Clamp(ToLogical(new Vector2(safe.xMin,0)).x-v.x,0,v.width);
                float right = Mathf.Clamp(ToLogical(new Vector2(safe.xMax,0)).x-v.x,left,v.width);
                return new Sakuya.Rhythm.RhythmMenuLayout(v.width,v.height,left,right);
            }
        }
        public Vector2 ToLogical(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,null,out var local);
            return new Vector2(local.x, -local.y);
        }
        public static void FitCamera(Camera camera)
        {
            camera.orthographicSize = Mathf.Max(RhythmUnityConfig.ScreenSize.y,
                RhythmUnityConfig.ScreenSize.x / camera.aspect) / 2;
        }
        public void FitBackground(RawImage image)
        {
            // UVs beyond the image clamp to its edge. The middle 16:9 stays aligned
            // with the logical room; only the outside background is stretched.
            var size = ((RectTransform)root.parent).rect.size;
            image.rectTransform.pivot = RhythmUnityConfig.TopLeft;
            image.rectTransform.anchoredPosition = new Vector2(-(size.x-RhythmUnityConfig.ScreenSize.x)/2,(size.y-RhythmUnityConfig.ScreenSize.y)/2);
            image.rectTransform.sizeDelta = size;
            float width = size.x / RhythmUnityConfig.ScreenSize.x;
            float height = size.y / RhythmUnityConfig.ScreenSize.y;
            image.uvRect = new Rect((1-width)/2,(1-height)/2,width,height);
        }
        public void FitCover(RawImage image, float imageAspect)
        {
            var size = ((RectTransform)root.parent).rect.size;
            float height = Mathf.Max(size.y,size.x / imageAspect);
            image.rectTransform.pivot = RhythmUnityConfig.Center;
            image.rectTransform.anchoredPosition = new Vector2(RhythmUnityConfig.ScreenSize.x / 2,-RhythmUnityConfig.ScreenSize.y / 2);
            image.rectTransform.sizeDelta = new Vector2(height * imageAspect,height);
            // Keep UVs inside the texture; the screen clips the centered overflow.
            image.uvRect = new Rect(Vector2.zero,Vector2.one);
        }
        public void FitFullWidth(RectTransform band, Rect logicalRect)
        {
            float width = ((RectTransform)root.parent).rect.width;
            band.pivot = RhythmUnityConfig.TopLeft;
            band.anchoredPosition = new Vector2((RhythmUnityConfig.ScreenSize.x-width)/2,-logicalRect.y);
            band.sizeDelta = new Vector2(width,logicalRect.height);
        }
        public void FitViewport(RectTransform rect)
        {
            var size = ((RectTransform)root.parent).rect.size;
            rect.pivot = RhythmUnityConfig.TopLeft;
            rect.anchoredPosition = new Vector2((RhythmUnityConfig.ScreenSize.x-size.x)/2,(size.y-RhythmUnityConfig.ScreenSize.y)/2);
            rect.sizeDelta = size;
        }
        public static RectTransform CreateRoot(Transform canvas)
        {
            var root = new GameObject("Logical1920x1080",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas,false); root.anchorMin = root.anchorMax = RhythmUnityConfig.Center;
            root.pivot = RhythmUnityConfig.TopLeft; root.sizeDelta = RhythmUnityConfig.ScreenSize;
            root.anchoredPosition = new Vector2(-RhythmUnityConfig.ScreenSize.x / 2,RhythmUnityConfig.ScreenSize.y / 2);
            return root;
        }
    }
}
