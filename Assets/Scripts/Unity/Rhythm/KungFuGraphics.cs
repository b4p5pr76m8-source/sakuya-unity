#nullable enable
using System;
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Dark stage, slowly turning rainbow rays and a soft light behind Meiling, in one mesh.
    public sealed class KungFuBackdropGraphic : MaskableGraphic
    {
        private Rect viewport;
        private float strength, degrees;
        private bool rainbow;
        internal void Present(Rect viewport,float strength,float degrees,bool rainbow)
        { this.rainbow = rainbow; this.viewport = viewport; this.strength = strength; this.degrees = degrees; SetVerticesDirty(); }
        private static Vector2 Polar(Vector2 c,float degrees,float radius)
        { float a = degrees*Mathf.Deg2Rad; return c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (strength <= 0) return;
            var dark = RhythmUnityConfig.KungFuDark; dark.a = RhythmUnityConfig.KungFuDarkAlpha*strength;
            KungFuMesh.Fill(vh,viewport,dark);
            if (!rainbow) return;
            var center = new Vector2(RhythmUnityConfig.KungFuRayCenter.x,-RhythmUnityConfig.KungFuRayCenter.y);
            float step = 360f/RhythmUnityConfig.KungFuRayCount;
            for (int i = 0; i < RhythmUnityConfig.KungFuRayCount; i++)
            {
                var c = RhythmUnityConfig.KungFuRainbow[i%RhythmUnityConfig.KungFuRainbow.Length];
                c.a = RhythmUnityConfig.KungFuRayAlpha*strength;
                float at = degrees+i*step; int n = vh.currentVertCount;
                vh.AddVert(center,c,Vector2.zero);
                vh.AddVert(Polar(center,at,RhythmUnityConfig.KungFuRayRadius),c,Vector2.zero);
                vh.AddVert(Polar(center,at+step/2,RhythmUnityConfig.KungFuRayRadius),c,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
            int segments = RhythmUnityConfig.KungFuGlowSegments, first = vh.currentVertCount;
            for (int ring = 0; ring <= RhythmUnityConfig.KungFuGlowRings; ring++)
            {
                float r = ring/(float)RhythmUnityConfig.KungFuGlowRings;
                var white = Color.white; white.a = (1-r)*(1-r)*RhythmUnityConfig.KungFuGlowAlpha*strength;
                for (int i = 0; i < segments; i++)
                {
                    vh.AddVert(Polar(center,i*360f/segments,r*RhythmUnityConfig.KungFuGlowRadius),white,Vector2.zero);
                    if (ring == 0) continue;
                    int a = first+(ring-1)*segments+i, b = first+(ring-1)*segments+(i+1)%segments;
                    vh.AddTriangle(a,a+segments,b+segments); vh.AddTriangle(a,b+segments,b);
                }
            }
        }
    }
    internal static class KungFuMesh
    {
        public static void Fill(VertexHelper vh,Rect r,Color c)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin,-r.yMin),c,Vector2.zero); vh.AddVert(new Vector2(r.xMax,-r.yMin),c,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax,-r.yMax),c,Vector2.zero); vh.AddVert(new Vector2(r.xMin,-r.yMax),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
        }
        public static Vector2 Point((double x,double y) p) => new Vector2((float)p.x,-(float)p.y);
    }
    // Paths and the rainbow tail: under the plates waiting on them.
    public sealed class KungFuPathGraphic : MaskableGraphic
    {
        private MeilingFinale? finale;
        private double time, beatSeconds;
        internal void Present(MeilingFinale? value,double time,double beatSeconds)
        { finale = value; this.time = time; this.beatSeconds = beatSeconds; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var f = finale; if (f == null) return;
            // The later path is drawn first, so the one being traced stays in front.
            for (int i = f.Techniques.Count-1; i >= 0; i--)
            {
                if (!f.PathVisible(i,time)) continue;
                var t = f.Techniques[i];
                float fade = (float)f.PathFade(i,time), shade = (float)f.PathShade(i,time);
                Color Tint(Color c) { c = Color.Lerp(RhythmUnityConfig.KungFuDark,c,shade); c.a *= fade; return c; }
                if (i == RhythmConfig.KungFuCircleTechnique && time > t.StartTime) Tail(vh,f,t,fade);
                var points = t.PathPoints;
                NoteView.Ribbon(vh,points,RhythmUnityConfig.TowerPathBorder,Tint(RhythmUnityConfig.TowerPathInk));
                NoteView.Ribbon(vh,points,RhythmUnityConfig.TowerPathGoldWidth,Tint(RhythmUnityConfig.TowerPathGold));
                NoteView.Ribbon(vh,points,RhythmUnityConfig.TowerPathCore,Tint(RhythmUnityConfig.TowerPathRed),point =>
                {
                    int sample = t.SampleIndex(point);
                    return sample >= t.Samples.Count ? (Color?)null :
                        Tint(t.Samples[sample] ? RhythmUnityConfig.TowerTracked : RhythmUnityConfig.TowerPathMissed);
                });
                for (int j = 0; j < points.Count; j += RhythmUnityConfig.TowerDotStep)
                    NoteView.Ring(vh,KungFuMesh.Point(points[j]),RhythmUnityConfig.TowerDotRadius,RhythmUnityConfig.TowerDotRadius*2,Tint(RhythmUnityConfig.TowerPathDots));
                if (i == RhythmConfig.KungFuCircleTechnique) continue;
                var end = KungFuMesh.Point(points[points.Count-1]); float r = RhythmUnityConfig.TowerEndRadius-RhythmUnityConfig.RingWidth;
                NoteView.Ring(vh,end,RhythmUnityConfig.TowerEndRadius,RhythmUnityConfig.TowerEndRadius*2,Tint(RhythmUnityConfig.TowerPathGold));
                NoteView.Ring(vh,end,r,r*2,Tint(RhythmUnityConfig.TowerPathInk));
            }
        }
        // Concentric colour bands outside the circle, brightest next to the ring.
        private void Tail(VertexHelper vh,MeilingFinale f,FinaleTechnique t,float fade)
        {
            double progress = Math.Min(1,(time-t.StartTime)/(t.EndTime-t.StartTime));
            double from = Math.Max(0,progress-RhythmUnityConfig.KungFuTrailBeats*beatSeconds/(t.EndTime-t.StartTime));
            var center = new Vector2((float)RhythmConfig.KungFuX,-RhythmUnityConfig.KungFuTrailCenterY);
            for (int k = 0; k < RhythmUnityConfig.KungFuTrailSegments; k++)
            {
                float p = k/(float)RhythmUnityConfig.KungFuTrailSegments, q = (k+1f)/RhythmUnityConfig.KungFuTrailSegments;
                var a = KungFuMesh.Point(t.PointAt(from+(progress-from)*p)); var b = KungFuMesh.Point(t.PointAt(from+(progress-from)*q));
                var u = (a-center).normalized; var v = (b-center).normalized;
                for (int band = 0; band < RhythmUnityConfig.KungFuRainbow.Length; band++)
                {
                    float inner = RhythmUnityConfig.KungFuTrailStart+band*RhythmUnityConfig.KungFuTrailBand, outer = inner+RhythmUnityConfig.KungFuTrailBand;
                    Color c = RhythmUnityConfig.KungFuRainbow[band], d = c;
                    c.a = p*RhythmUnityConfig.KungFuTrailAlpha*fade; d.a = q*RhythmUnityConfig.KungFuTrailAlpha*fade;
                    int n = vh.currentVertCount;
                    vh.AddVert(a+u*inner,c,Vector2.zero); vh.AddVert(a+u*outer,c,Vector2.zero);
                    vh.AddVert(b+v*outer,d,Vector2.zero); vh.AddVert(b+v*inner,d,Vector2.zero);
                    vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
                }
            }
        }
    }
    // Rings to follow and bursts of light: over everything else on the stage.
    public sealed class KungFuTargetGraphic : MaskableGraphic
    {
        private MeilingFinale? finale;
        private double time;
        private Rect viewport;
        internal void Present(MeilingFinale? value,double time,Rect viewport)
        { finale = value; this.time = time; this.viewport = viewport; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var f = finale; if (f == null) return;
            var body = new Vector2((float)RhythmConfig.KungFuX,-(float)RhythmConfig.KungFuY);
            foreach (var t in f.Techniques)
            {
                float gold = (float)((time-t.AllCaughtTime)/RhythmUnityConfig.KungFuGoldRingSeconds);
                if (gold >= 0 && gold < 1)
                {
                    var c = RhythmUnityConfig.TowerTracked; c.a = 1-gold;
                    NoteView.Ring(vh,body,Mathf.Lerp(RhythmUnityConfig.KungFuGoldRingFrom,RhythmUnityConfig.KungFuGoldRingTo,1-(1-gold)*(1-gold)),
                        RhythmUnityConfig.KungFuGoldRingWidth*(1-gold),c);
                }
                if (!f.PathVisible(t.Index,time) || time > t.EndTime) continue;
                if (time >= t.StartTime)
                { NoteView.TowerTarget(vh,KungFuMesh.Point(f.TargetAt(t.Index,time)),f.IsTracking(t.Index,time)); continue; }
                // Same closing ring as every other note in the song.
                float alpha = (float)f.PathAlpha(t.Index,time), p = (float)((time-t.PathAppearTime)/(t.StartTime-t.PathAppearTime));
                var start = KungFuMesh.Point(t.PathPoints[0]); var white = RhythmUnityConfig.White; var ring = RhythmUnityConfig.Gold;
                white.a *= alpha; ring.a *= alpha;
                float target = (float)RhythmConfig.TargetRadius;
                NoteView.Ring(vh,start,target,RhythmUnityConfig.RingWidth,white);
                NoteView.Ring(vh,start,target+(RhythmUnityConfig.KungFuApproachRadius-target)*(1-p),RhythmUnityConfig.RingWidth,ring);
            }
            float entrance = 1-(float)((time-f.StageTime)/RhythmUnityConfig.KungFuEntranceFlashSeconds);
            float flash = 1-(float)((time-f.ClimaxTime)/RhythmUnityConfig.KungFuFlashSeconds);
            float white2 = Mathf.Max(time >= f.StageTime ? entrance : 0,f.Climaxed ? flash : 0)*RhythmUnityConfig.KungFuFlashAlpha;
            float wave = f.Climaxed ? (float)((time-f.ClimaxTime)/RhythmUnityConfig.KungFuClimaxRingSeconds) : -1;
            if (wave >= 0 && wave < 1)
                for (int i = 0; i < RhythmUnityConfig.KungFuRainbow.Length; i++)
                {
                    var c = RhythmUnityConfig.KungFuRainbow[i]; c.a = 1-wave;
                    NoteView.Ring(vh,body,RhythmUnityConfig.KungFuClimaxRingTo*(1-(1-wave)*(1-wave))+i*RhythmUnityConfig.KungFuClimaxRingBand,
                        RhythmUnityConfig.KungFuClimaxRingBand,c);
                }
            if (white2 > 0) KungFuMesh.Fill(vh,viewport,new Color(1,1,1,white2));
        }
    }
}
