#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class PocketWatchView
    {
        private readonly RectTransform root;
        private readonly CanvasGroup opacity;
        private readonly RawImage body, gloss;
        private readonly PocketWatchPresentation motion = new PocketWatchPresentation();
        private readonly RawImage glow, burstGlow;
        private readonly WatchRaysGraphic rays;
        private readonly WatchWaterGraphic water;
        private readonly WatchTicksGraphic ticks;
        private readonly WatchHandsGraphic hands;
        public PocketWatchView(Transform root,RhythmArt art)
        {
            this.root = RhythmVisualUi.Layer(root,"PocketWatch");
            opacity = this.root.gameObject.AddComponent<CanvasGroup>(); opacity.blocksRaycasts = false;
            root = this.root;
            glow = RhythmVisualUi.RawRect(root,"WatchGlow",art.HudWatchGlow,RhythmUnityConfig.HudWatchArt);
            glow.rectTransform.pivot = RhythmUnityConfig.WatchArtPivot;
            glow.rectTransform.anchoredPosition = new Vector2(RhythmUnityConfig.HudWatchCenter.x,-RhythmUnityConfig.HudWatchCenter.y);
            burstGlow = RhythmVisualUi.RawRect(root,"WatchBurst",art.HudWatchGlow,RhythmUnityConfig.HudWatchArt);
            burstGlow.rectTransform.pivot = RhythmUnityConfig.WatchArtPivot;
            burstGlow.rectTransform.anchoredPosition = glow.rectTransform.anchoredPosition;
            rays = RhythmMenuUi.Graphic<WatchRaysGraphic>(root,"WatchRays",RhythmUnityConfig.HudWatchRays);
            body = RhythmVisualUi.RawRect(root,"WatchBody",art.HudWatchBody,RhythmUnityConfig.HudWatchArt);
            water = RhythmMenuUi.Graphic<WatchWaterGraphic>(root,"WatchLight",RhythmUnityConfig.HudWatchDial);
            ticks = RhythmMenuUi.Graphic<WatchTicksGraphic>(root,"WatchTicks",RhythmUnityConfig.HudWatchDial);
            hands = RhythmMenuUi.Graphic<WatchHandsGraphic>(root,"WatchHands",RhythmUnityConfig.HudWatchDial);
            gloss = RhythmVisualUi.RawRect(root,"WatchGloss",art.HudWatchGloss,RhythmUnityConfig.HudWatchArt);
        }
        public void Reset() { motion.Reset(); opacity.alpha = 1; root.gameObject.SetActive(true); root.localScale = Vector3.one; root.anchoredPosition = Vector2.zero; }
        public void SetFlight(Vector2 center,float scale,bool flying)
        {
            root.localScale = Vector3.one*scale;
            root.anchoredPosition = new Vector2(center.x,-center.y)-
                new Vector2(RhythmUnityConfig.HudWatchCenter.x,-RhythmUnityConfig.HudWatchCenter.y)*scale;
            CropChain(body,flying); CropChain(gloss,flying);
        }
        public void Alpha(float alpha) => opacity.alpha = alpha;
        public void Visible(bool visible) => root.gameObject.SetActive(visible);
        private static void CropChain(RawImage image,bool cropped)
        {
            var rect = RhythmUnityConfig.HudWatchArt;
            float removed = cropped ? RhythmUnityConfig.HudWatchCenter.y-RhythmUnityConfig.WatchChainCutAbove-rect.y : 0;
            image.rectTransform.anchoredPosition = new Vector2(rect.x,-rect.y-removed);
            image.rectTransform.sizeDelta = new Vector2(rect.width,rect.height-removed);
            image.uvRect = new Rect(0,0,1,1-removed/rect.height);
        }
        public void Present(RhythmSession session,double beat,double time)
        {
            var frame = motion.Sample(time,beat,session.HasTimeStopRight,session.ChargeStreak,session.ChargeCombo,
                session.LastTimeStopTime,session.LastChargeTime,session.AnticipationProgress(time));
            float burst = (float)frame.Burst;
            Color color = frame.ChargeFlash ? Color.white : RhythmUnityConfig.WatchGlowColor;
            color.a = Mathf.Clamp01(RhythmUnityConfig.WatchGlowBaseAlpha*(float)frame.Level+
                RhythmUnityConfig.WatchGlowLevelAlpha*(float)frame.Glow+
                (session.HasTimeStopRight ? RhythmUnityConfig.WatchGlowFullAlpha : 0));
            glow.color = color;
            burstGlow.color = new Color(1,1,1,burst);
            burstGlow.rectTransform.localScale = Vector3.one*(float)frame.BurstScale;
            color = RhythmUnityConfig.WatchRayColor;
            color.a = session.HasTimeStopRight ? (float)frame.Glow : burst;
            rays.Tint(color);
            water.Present(time,frame);
            ticks.Present(time,frame);
            hands.Present(session.HasTimeStopRight);
        }
    }
    internal static class WatchMesh
    {
        public static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero);
            vh.AddVert(c,color,Vector2.zero); vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
        }
        public static void Line(VertexHelper vh,Vector2 center,Vector2 direction,float start,float end,float width,Color color)
        {
            var side = new Vector2(direction.y,-direction.x)*width/2;
            Quad(vh,center+direction*start-side,center+direction*end-side,center+direction*end+side,center+direction*start+side,color);
            var along = end > start ? direction : -direction;
            Cap(vh,center+direction*start,-along,width/2,color);
            Cap(vh,center+direction*end,along,width/2,color);
        }
        private static void Cap(VertexHelper vh,Vector2 center,Vector2 direction,float radius,Color color)
        {
            var tangent = new Vector2(direction.y,-direction.x);
            for (int i = 0; i < RhythmUnityConfig.WatchLineCapSegments; i++)
            {
                float a = i*Mathf.PI/RhythmUnityConfig.WatchLineCapSegments-Mathf.PI/2;
                float b = (i+1)*Mathf.PI/RhythmUnityConfig.WatchLineCapSegments-Mathf.PI/2;
                int n = vh.currentVertCount;
                vh.AddVert(center,color,Vector2.zero);
                vh.AddVert(center+(direction*Mathf.Cos(a)+tangent*Mathf.Sin(a))*radius,color,Vector2.zero);
                vh.AddVert(center+(direction*Mathf.Cos(b)+tangent*Mathf.Sin(b))*radius,color,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
        }
        public static Vector2 Direction(float degrees)
        { float a = degrees*Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a),Mathf.Cos(a)); }
    }
    public sealed class WatchRaysGraphic : MaskableGraphic
    {
        private bool burst;
        internal void ConfigureBurst() { burst = true; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var center = rectTransform.rect.center;
            int count = burst ? RhythmUnityConfig.StopBurstRayCount : RhythmUnityConfig.WatchTicks;
            for (int i = 0; i < count; i++)
                WatchMesh.Line(vh,center,WatchMesh.Direction(i*360f/count+(burst ? RhythmUnityConfig.StopBurstRayAngle : RhythmUnityConfig.WatchRayOffset)),
                    burst ? RhythmUnityConfig.StopBurstRayInner : RhythmUnityConfig.WatchRayInner,
                    burst ? (i%2 == 0 ? RhythmUnityConfig.StopBurstRayMajor : RhythmUnityConfig.StopBurstRayMinor) :
                    (i%2 == 0 ? RhythmUnityConfig.WatchRayMajor : RhythmUnityConfig.WatchRayMinor),
                    burst ? RhythmUnityConfig.StopBurstRayWidth : RhythmUnityConfig.WatchRayWidth,Color.white);
        }
        // The static white mesh is tinted without invalidating its vertices.
        internal void Tint(Color tint) => canvasRenderer.SetColor(tint);
    }
    public sealed class WatchWaterGraphic : MaskableGraphic
    {
        private double time;
        private PocketWatchFrame frame;
        internal void Present(double time,PocketWatchFrame frame)
        { this.time = time; this.frame = frame; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (frame.Level <= 0) return;
            AddWater(vh,true); AddWater(vh,false);
            float radius = RhythmUnityConfig.WatchRadius;
            var center = rectTransform.rect.center;
            for (int i = 0; i < RhythmUnityConfig.WatchParticles; i++)
            {
                float x = (i-(RhythmUnityConfig.WatchParticles-1)/2f)*RhythmUnityConfig.WatchParticleXSpacing;
                float y = (float)PocketWatchPresentation.ParticleY(i,time);
                float r = RhythmUnityConfig.WatchParticleRadius;
                float surface = (float)PocketWatchPresentation.Surface(x,time,frame);
                if (y+r > surface || x*x+(Mathf.Abs(y)+r)*(Mathf.Abs(y)+r) > (radius-r)*(radius-r)) continue;
                // Small soft diamonds need four vertices each, no particle objects or RNG.
                WatchMesh.Quad(vh,center+new Vector2(x-r,y),center+new Vector2(x,y+r),center+new Vector2(x+r,y),center+new Vector2(x,y-r),RhythmUnityConfig.WatchSurfaceColor);
            }
        }
        private Color Light(Color value) => Color.Lerp(value,Color.white,(float)frame.Burst);
        private void AddWater(VertexHelper vh,bool rear)
        {
            int start = vh.currentVertCount, rows = rear ? 4 : 6;
            float radius = RhythmUnityConfig.WatchRadius, feather = RhythmUnityConfig.WatchFeather;
            var center = rectTransform.rect.center;
            for (int i = 0; i <= RhythmUnityConfig.WatchWaterColumns; i++)
            {
                // Cosine spacing resolves the steep circle silhouette at either end.
                float x = -radius*Mathf.Cos(i*Mathf.PI/RhythmUnityConfig.WatchWaterColumns);
                float edge = Mathf.Sqrt(Mathf.Max(0,radius*radius-x*x));
                float bottom = -edge, surface = (float)PocketWatchPresentation.Surface(x,time,frame,rear);
                float top = Mathf.Clamp(surface,bottom,edge);
                bool clipped = surface >= edge;
                if (rear)
                {
                    var clear = RhythmUnityConfig.WatchLiquidRear; clear.a = 0;
                    vh.AddVert(center+new Vector2(x,bottom),clear,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,Mathf.Min(top,bottom+feather)),RhythmUnityConfig.WatchLiquidRear,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,Mathf.Max(bottom,top-feather)),RhythmUnityConfig.WatchLiquidRear,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,top),clear,Vector2.zero);
                }
                else
                {
                    float solidBottom = Mathf.Min(top,bottom+feather);
                    float solidTop = Mathf.Max(solidBottom,top-feather);
                    float middle = Mathf.Lerp(solidBottom,solidTop,RhythmUnityConfig.WatchGradientMiddle);
                    var clearBottom = Light(RhythmUnityConfig.WatchLiquidBottom); clearBottom.a = 0;
                    var topColor = Light(RhythmUnityConfig.WatchLiquidTop);
                    var edgeColor = clipped ? topColor : RhythmUnityConfig.WatchSurfaceColor; edgeColor.a = 0;
                    vh.AddVert(center+new Vector2(x,bottom),clearBottom,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,solidBottom),Light(RhythmUnityConfig.WatchLiquidBottom),Vector2.zero);
                    vh.AddVert(center+new Vector2(x,middle),Light(RhythmUnityConfig.WatchLiquidMiddle),Vector2.zero);
                    vh.AddVert(center+new Vector2(x,Mathf.Max(middle,solidTop-RhythmUnityConfig.WatchSurfaceWidth)),topColor,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,solidTop),clipped ? topColor : RhythmUnityConfig.WatchSurfaceColor,Vector2.zero);
                    vh.AddVert(center+new Vector2(x,top),edgeColor,Vector2.zero);
                }
                if (i == 0) continue;
                int previous = start+(i-1)*rows, current = start+i*rows;
                for (int row = 0; row < rows-1; row++)
                {
                    vh.AddTriangle(previous+row,current+row,current+row+1);
                    vh.AddTriangle(previous+row,current+row+1,previous+row+1);
                }
            }
        }
    }
    public sealed class WatchTicksGraphic : MaskableGraphic
    {
        private double time;
        private PocketWatchFrame frame;
        private int wetBits = -1;
        internal void Present(double time,PocketWatchFrame frame)
        {
            this.time = time; this.frame = frame;
            int bits = 0;
            for (int i = 0; i < RhythmUnityConfig.WatchTicks; i++) if (Wet(i)) bits |= 1<<i;
            if (bits == wetBits) return;
            wetBits = bits; SetVerticesDirty();
        }
        private bool Wet(int i)
        {
            var p = WatchMesh.Direction(i*360f/RhythmUnityConfig.WatchTicks)*RhythmUnityConfig.WatchTickSampleRadius;
            return frame.Level > 0 && p.y < PocketWatchPresentation.Surface(p.x,time,frame)-RhythmUnityConfig.WatchTickWetInset;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var center = rectTransform.rect.center;
            for (int i = 0; i < RhythmUnityConfig.WatchTicks; i++)
            {
                bool major = i%3 == 0;
                WatchMesh.Line(vh,center,WatchMesh.Direction(i*360f/RhythmUnityConfig.WatchTicks),RhythmUnityConfig.WatchTickOuter,
                    RhythmUnityConfig.WatchTickOuter-(major ? RhythmUnityConfig.WatchTickMajorLength : RhythmUnityConfig.WatchTickMinorLength),
                    major ? RhythmUnityConfig.WatchTickMajorWidth : RhythmUnityConfig.WatchTickMinorWidth,
                    (wetBits & (1<<i)) != 0 ? RhythmUnityConfig.WatchTickWet : RhythmUnityConfig.MenuGold);
            }
        }
    }
    public sealed class WatchHandsGraphic : MaskableGraphic
    {
        private bool full;
        internal void Present(bool value) { if (full == value) return; full = value; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var center = rectTransform.rect.center;
            Hand(vh,center,full ? 0 : -RhythmUnityConfig.WatchHandAngle,RhythmUnityConfig.WatchHandShort,RhythmUnityConfig.WatchHandShortWidth);
            Hand(vh,center,full ? 0 : RhythmUnityConfig.WatchHandAngle,RhythmUnityConfig.WatchHandLong,RhythmUnityConfig.WatchHandLongWidth);
            // A small central pin, built once for each hand state.
            for (int i = 0; i < RhythmUnityConfig.WatchPinSegments; i++)
            {
                int n = vh.currentVertCount;
                vh.AddVert(center,RhythmUnityConfig.MenuGold,Vector2.zero);
                vh.AddVert(center+WatchMesh.Direction(i*360f/RhythmUnityConfig.WatchPinSegments)*RhythmUnityConfig.WatchPinRadius,RhythmUnityConfig.MenuGold,Vector2.zero);
                vh.AddVert(center+WatchMesh.Direction((i+1)*360f/RhythmUnityConfig.WatchPinSegments)*RhythmUnityConfig.WatchPinRadius,RhythmUnityConfig.MenuGold,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
        }
        private static void Hand(VertexHelper vh,Vector2 center,float angle,float length,float width)
        {
            var direction = WatchMesh.Direction(angle);
            WatchMesh.Line(vh,center,direction,-RhythmUnityConfig.WatchHandTail,length,width+RhythmUnityConfig.WatchHandBorder,RhythmUnityConfig.MenuRed);
            WatchMesh.Line(vh,center,direction,-RhythmUnityConfig.WatchHandTail,length,width,RhythmUnityConfig.MenuCream);
        }
    }
}
