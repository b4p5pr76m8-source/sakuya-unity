#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // "Time is stopped" loading screen. It lives inside the clock-sweep mask and is wiped away with it.
    internal sealed class LoadingView
    {
        private readonly RectTransform design, main, subtitle;
        private readonly UnityEngine.UI.Image black;
        private readonly CanvasGroup alpha;
        private readonly LoadingGraphic art;
        public LoadingView(Transform parent,RhythmMenuUi ui,RhythmText text)
        {
            black=ui.Fill(parent,"LoadingBlack",new Rect(),RhythmUnityConfig.LoadingBlack);
            design=RhythmMenuUi.Group(parent,"Loading"); alpha=design.gameObject.AddComponent<CanvasGroup>();
            art=RhythmMenuUi.Graphic<LoadingGraphic>(design,"WatchAndPetals",new Rect(Vector2.zero,RhythmUnityConfig.MenuSize));
            main=ui.Label(design,"Main",RhythmUnityConfig.LoadingMain,text.Get("loadingMain"),RhythmUnityConfig.LoadingMainSize,RhythmUnityConfig.MenuCream,false,TMPro.TextAlignmentOptions.Left).rectTransform;
            subtitle=ui.Label(design,"Sub",RhythmUnityConfig.LoadingSub,text.Get("loadingSub"),RhythmUnityConfig.LoadingSubSize,RhythmUnityConfig.LoadingPink,false,TMPro.TextAlignmentOptions.Right).rectTransform;
        }
        public void BringToFront() { black.transform.SetAsLastSibling(); design.SetAsLastSibling(); }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(black.rectTransform); RhythmMenuUi.Fit(space,design);
            // Only the words, watch and petals follow the safe area; the black covers the whole screen.
            art.Shift=(float)space.MenuLayout.RightShift(RhythmUnityConfig.LoadingRightEdge);
            Place(main,RhythmUnityConfig.LoadingMain); Place(subtitle,RhythmUnityConfig.LoadingSub);
        }
        private void Place(RectTransform label,Rect bounds) => label.anchoredPosition=new Vector2(bounds.x+art.Shift,-bounds.y);
        // The next screen opens around the watch, so the mask needs its centre in the mask's own space.
        public Vector2 WatchCenter(RectTransform space) => space.InverseTransformPoint(art.rectTransform.TransformPoint(
            new Vector3(RhythmUnityConfig.LoadingWatchCenter.x,-RhythmUnityConfig.LoadingWatchCenter.y,0)));
        public void Present(double elapsed)
        {
            float opacity=(float)MenuTransition.LoadingOpacity(elapsed);
            RhythmVisualUi.Alpha(black,opacity); alpha.alpha=opacity; art.Elapsed=elapsed; art.SetVerticesDirty();
        }
    }
    public sealed class LoadingGraphic : MaskableGraphic
    {
        internal double Elapsed;
        internal float Shift;
        private static Vector2 Ray(float degrees) { float a=degrees*Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a),Mathf.Cos(a)); }
        private static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb)
        {
            int n=v.currentVertCount;
            v.AddVert(a,ca,Vector2.zero); v.AddVert(b,ca,Vector2.zero); v.AddVert(c,cb,Vector2.zero); v.AddVert(d,cb,Vector2.zero);
            v.AddTriangle(n,n+1,n+2); v.AddTriangle(n,n+2,n+3);
        }
        private static Color Clear(Color c) { c.a=0; return c; }
        private static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color color)
        {
            Vector2 side=new Vector2(-(b-a).y,(b-a).x).normalized, half=side*width/2, soft=side*(width/2+RhythmUnityConfig.LoadingFeather);
            Quad(v,a-half,b-half,b+half,a+half,color,color);
            Quad(v,a+half,b+half,b+soft,a+soft,color,Clear(color)); Quad(v,a-half,b-half,b-soft,a-soft,color,Clear(color));
        }
        private static void Disc(VertexHelper v,Vector2 center,float radius,Color color)
        {
            int count=RhythmUnityConfig.LoadingWatchSegments;
            for(int i=0;i<count;i++)
            {
                Vector2 a=Ray(i*360f/count), b=Ray((i+1)*360f/count); float soft=radius+RhythmUnityConfig.LoadingFeather;
                Quad(v,center,center,center+b*radius,center+a*radius,color,color);
                Quad(v,center+a*radius,center+b*radius,center+b*soft,center+a*soft,color,Clear(color));
            }
        }
        private static void Petal(VertexHelper v,LoadingPetal p,float shift)
        {
            Color color=RhythmUnityConfig.LoadingPetalPalette[p.ColorIndex]; color.a=(float)p.Opacity;
            var center=new Vector2((float)p.X+shift,-(float)p.Y); var turn=Quaternion.Euler(0,0,-(float)p.AngleDegrees);
            int count=RhythmUnityConfig.LoadingPetalSegments;
            Vector2 At(float t,float side,float grow)
            {
                float half=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),RhythmUnityConfig.LoadingPetalSharpness)*RhythmUnityConfig.LoadingPetalHalfWidth;
                return center+(Vector2)(turn*new Vector3(side*(half*(float)p.ScaleX+grow),(1-2*t)*(RhythmUnityConfig.LoadingPetalHalfHeight*(float)p.ScaleY+grow),0));
            }
            for(int i=0;i<count;i++)
            {
                float a=(float)i/count, b=(float)(i+1)/count, f=RhythmUnityConfig.LoadingFeather;
                Quad(v,At(a,-1,0),At(b,-1,0),At(b,1,0),At(a,1,0),color,color);
                Quad(v,At(a,1,0),At(b,1,0),At(b,1,f),At(a,1,f),color,Clear(color)); Quad(v,At(a,-1,0),At(b,-1,0),At(b,-1,f),At(a,-1,f),color,Clear(color));
            }
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            for(int i=0;i<RhythmConfig.LoadingPetalCount;i++) Petal(v,LoadingPetals.At(i,Elapsed),Shift);
            var c=new Vector2(RhythmUnityConfig.LoadingWatchCenter.x+Shift,-RhythmUnityConfig.LoadingWatchCenter.y);
            Disc(v,c,RhythmUnityConfig.LoadingWatchRadius+RhythmUnityConfig.LoadingWatchRim/2,RhythmUnityConfig.MenuGold);
            Disc(v,c,RhythmUnityConfig.LoadingWatchRadius-RhythmUnityConfig.LoadingWatchRim/2,RhythmUnityConfig.LoadingWatchFace);
            for(int i=0;i<RhythmUnityConfig.MenuDialHours;i++)
            {
                Vector2 ray=Ray(i*360f/RhythmUnityConfig.MenuDialHours);
                Line(v,c+ray*RhythmUnityConfig.LoadingTickOuter,c+ray*(i%RhythmUnityConfig.LoadingMajorTickStep==0 ? RhythmUnityConfig.LoadingTickInnerMajor : RhythmUnityConfig.LoadingTickInner),RhythmUnityConfig.LoadingTickWidth,RhythmUnityConfig.MenuGold);
            }
            float angle=(float)MenuTransition.WatchAngle(Elapsed);
            Line(v,c,c+Ray(RhythmUnityConfig.LoadingShortStart+angle/RhythmUnityConfig.MenuDialHours)*RhythmUnityConfig.LoadingHandShort,RhythmUnityConfig.LoadingShortWidth,RhythmUnityConfig.MenuCream);
            Line(v,c,c+Ray(angle)*RhythmUnityConfig.LoadingHandLong,RhythmUnityConfig.LoadingHandWidth,RhythmUnityConfig.MenuCream);
            Disc(v,c,RhythmUnityConfig.LoadingWatchHub,RhythmUnityConfig.MenuGold);
        }
    }
}
