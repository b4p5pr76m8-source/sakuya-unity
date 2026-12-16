#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class BowView
    {
        private readonly RectTransform root;
        private readonly BowVignetteGraphic vignette;
        private readonly RawImage sakuya, meiling;
        private readonly Texture2D art, guest;
        public BowView(Transform parent,RhythmArt art)
        {
            root = RhythmVisualUi.Layer(parent,"Bow"); this.art = art.SakuyaBow; guest = art.MeilingBow;
            vignette = RhythmMenuUi.Graphic<BowVignetteGraphic>(root,"BowVignette",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            meiling = RhythmVisualUi.Raw(root,"MeilingBow",art.MeilingBow);
            sakuya = RhythmVisualUi.Raw(root,"SakuyaBow",art.SakuyaBow); Clear();
        }
        public void Clear() => root.gameObject.SetActive(false);
        public void Present(RhythmSession session,double time,RhythmScreenSpace space)
        {
            bool visible = session.IsBowing(time) && !session.Finished;
            root.gameObject.SetActive(visible); if (!visible) return;
            float elapsed = (float)(time-session.BowStartTime);
            float fade = Mathf.Clamp01(elapsed/RhythmUnityConfig.BowFadeSeconds);
            float rise = Mathf.SmoothStep(0,1,fade);
            vignette.Present(space.Viewport,Mathf.Clamp01(elapsed/RhythmUnityConfig.BowDimSeconds));
            RhythmVisualUi.Place(sakuya,art,RhythmUnityConfig.BowCenter.x,
                RhythmUnityConfig.BowCenter.y+(1-rise)*RhythmUnityConfig.BowRise,RhythmUnityConfig.BowHeight,fade);
            meiling.gameObject.SetActive(session.KungFu != null);
            if (session.KungFu != null) RhythmVisualUi.Place(meiling,guest,RhythmUnityConfig.MeilingBowCenter.x,
                RhythmUnityConfig.MeilingBowCenter.y+(1-rise)*RhythmUnityConfig.BowRise,RhythmUnityConfig.BowHeight,fade);
        }
    }
    public sealed class BowVignetteGraphic : MaskableGraphic
    {
        private Rect viewport;
        private float amount;
        internal void Present(Rect viewport,float amount)
        { this.viewport = viewport; this.amount = amount; SetVerticesDirty(); }
        private void Vertex(VertexHelper vh,float x,float y)
        {
            var d = new Vector2((x-RhythmUnityConfig.BowFocus.x)/RhythmUnityConfig.BowFocusRadius.x,
                (y-RhythmUnityConfig.BowFocus.y)/RhythmUnityConfig.BowFocusRadius.y);
            var tint = RhythmUnityConfig.BowEdgeColor;
            tint.a *= amount*Mathf.SmoothStep(0,1,Mathf.InverseLerp(RhythmUnityConfig.BowClearRadius,RhythmUnityConfig.BowDarkRadius,d.magnitude));
            vh.AddVert(new Vector2(x,-y),tint,Vector2.zero);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int y = 0; y < RhythmUnityConfig.VignetteRings; y++)
                for (int x = 0; x < RhythmUnityConfig.VignetteRings; x++)
                {
                    float left = viewport.x+viewport.width*x/RhythmUnityConfig.VignetteRings;
                    float right = viewport.x+viewport.width*(x+1)/RhythmUnityConfig.VignetteRings;
                    float top = viewport.y+viewport.height*y/RhythmUnityConfig.VignetteRings;
                    float bottom = viewport.y+viewport.height*(y+1)/RhythmUnityConfig.VignetteRings;
                    int n = vh.currentVertCount;
                    Vertex(vh,left,top); Vertex(vh,right,top); Vertex(vh,right,bottom); Vertex(vh,left,bottom);
                    vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
                }
        }
    }
}
