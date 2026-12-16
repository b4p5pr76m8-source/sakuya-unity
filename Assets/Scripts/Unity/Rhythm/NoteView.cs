#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // One procedural UI mesh draws every visible ring. No texture/material assets are generated.
    public sealed class NoteView : MaskableGraphic
    {
        private RhythmSession? session;
        private double songTime;
        private RhythmUiFactory factory = null!;
        private RhythmText text = null!;
        private readonly List<Feedback> feedback = new List<Feedback>();
        private sealed class Feedback
        { public double Start; public Vector2 Position; public Color Color; public bool Ring; public TextMeshProUGUI Label = null!; }
        internal void Initialize(RhythmUiFactory factory, RhythmText text)
        { this.factory = factory; this.text = text; raycastTarget = false; }
        public void Bind(RhythmSession value) => session = value;
        public void Present(RhythmSession value, double time)
        {
            session = value; songTime = time;
            for (int i = feedback.Count-1; i >= 0; i--)
            {
                var f = feedback[i]; float progress = (float)NoteVisualMath.Progress(time,f.Start,f.Start+RhythmUnityConfig.FeedbackSeconds);
                if (progress >= 1) { Destroy(f.Label.gameObject); feedback.RemoveAt(i); }
                else { var c = f.Color; c.a = 1-progress; f.Label.color = c; }
            }
            SetVerticesDirty();
        }
        public void Judge(JudgeEvent e, double time)
        {
            Color color = e.Result == Judgement.Miss ? RhythmUnityConfig.Miss : RhythmUnityConfig.White;
            string key = e.Result == Judgement.Perfect ? "perfect" : e.Result == Judgement.Good ? "good" : "miss";
            Vector2 size = RhythmUnityConfig.FeedbackTextSize;
            var label = factory.Text(transform,"Judgement",new Rect((float)e.X-size.x/2,(float)e.Y-RhythmUnityConfig.FeedbackTextY,size.x,size.y),text.Get(key),RhythmUnityConfig.JudgeSize,color);
            label.outlineWidth = RhythmUnityConfig.JudgeOutline; label.outlineColor = RhythmUnityConfig.Ink;
            feedback.Add(new Feedback { Start = time, Position = new Vector2((float)e.X,(float)e.Y), Color = color, Label = label, Ring = session == null || session.Notes[e.NoteId].Tower == null || session.Notes[e.NoteId].TowerIndex == 0 });
        }
        public void Clear()
        {
            foreach (var f in feedback) Destroy(f.Label.gameObject);
            feedback.Clear(); session = null; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (session == null) return;
            foreach (var tower in session.Towers)
                if (tower.PathVisible(songTime)) DrawTower(vh,tower,songTime);
            foreach (var n in session.Notes)
            {
                if (n.Tower != null && n.TowerIndex > 0) continue;
                if ((n.Status != NoteStatus.Pending && n.Status != NoteStatus.Holding) || songTime < n.AppearTime) continue;
                float target = (float)RhythmConfig.TargetRadius;
                Color c = RhythmUnityConfig.Gold;
                Vector2 p = new Vector2((float)n.X,-(float)n.Y);
                Ring(vh,p,target,RhythmUnityConfig.RingWidth,RhythmUnityConfig.White);
                Ring(vh,p,(float)NoteVisualMath.Radius(n,songTime,target),RhythmUnityConfig.RingWidth,c);
                if (n.Kind == NoteKind.Hold)
                {
                    Ring(vh,p,target+RhythmUnityConfig.HoldGap,RhythmUnityConfig.HoldWidth,RhythmUnityConfig.BarBack);
                    if (n.Status == NoteStatus.Holding)
                        Ring(vh,p,target+RhythmUnityConfig.HoldGap,RhythmUnityConfig.HoldWidth,c,(float)NoteVisualMath.HoldProgress(n,songTime));
                }

            }
            foreach (var f in feedback)
            {
                if (!f.Ring) continue;
                float t = (float)NoteVisualMath.Progress(songTime,f.Start,f.Start+RhythmUnityConfig.FeedbackSeconds);
                var c = f.Color; c.a = 1-t;
                Ring(vh,new Vector2(f.Position.x,-f.Position.y),(float)RhythmConfig.TargetRadius+t*RhythmUnityConfig.FeedbackExpand,RhythmUnityConfig.RingWidth,c);
            }
            foreach (var tower in session.Towers)
                if (tower.PathVisible(songTime)) DrawTowerTarget(vh,tower,songTime);
        }
        private static void DrawTower(VertexHelper vh,MeilingTower tower,double time)
        {
            var points=tower.PathPoints;
            Ribbon(vh,points,RhythmUnityConfig.TowerPathBorder,RhythmUnityConfig.TowerPathInk);
            Ribbon(vh,points,RhythmUnityConfig.TowerPathGoldWidth,RhythmUnityConfig.TowerPathGold);
            Ribbon(vh,points,RhythmUnityConfig.TowerPathCore,RhythmUnityConfig.TowerPathRed,tower);
            for(int i=0;i<points.Count;i+=RhythmUnityConfig.TowerDotStep)
            {
                var p=points[i];
                Ring(vh,new Vector2((float)p.x,-(float)p.y),RhythmUnityConfig.TowerDotRadius,
                    RhythmUnityConfig.TowerDotRadius*2,RhythmUnityConfig.TowerPathDots);
            }
            var end=points[points.Count-1]; var endPoint=new Vector2((float)end.x,-(float)end.y);
            Ring(vh,endPoint,RhythmUnityConfig.TowerEndRadius,RhythmUnityConfig.TowerEndRadius*2,RhythmUnityConfig.TowerPathGold);
            Ring(vh,endPoint,RhythmUnityConfig.TowerEndRadius-RhythmUnityConfig.RingWidth,
                (RhythmUnityConfig.TowerEndRadius-RhythmUnityConfig.RingWidth)*2,RhythmUnityConfig.TowerPathInk);
        }
        private static void DrawTowerTarget(VertexHelper vh,MeilingTower tower,double time)
        {
            if(time<tower.Notes[0].CloseTime) return;
            var target=tower.TargetAt(time);
            TowerTarget(vh,new Vector2((float)target.x,-(float)target.y),tower.IsTracking(time));
        }
        internal static void TowerTarget(VertexHelper vh,Vector2 p,bool tracking,float scale=1)
        {
            float radius=RhythmUnityConfig.TowerTargetRadius*scale;
            float width=RhythmUnityConfig.TowerTargetWidth*scale;
            float border=RhythmUnityConfig.TowerTargetBorder*scale;
            if(tracking)
                Ring(vh,p,radius+width/2+border+RhythmUnityConfig.TowerTargetGlowWidth*scale/2,
                    RhythmUnityConfig.TowerTargetGlowWidth*scale,RhythmUnityConfig.TowerTargetGlow);
            Ring(vh,p,radius,width+border*2,RhythmUnityConfig.TowerPathInk);
            if(tracking)
                Ring(vh,p,RhythmUnityConfig.TowerTargetCoreRadius*scale/2,
                    RhythmUnityConfig.TowerTargetCoreRadius*scale,RhythmUnityConfig.TowerTracked);
            Ring(vh,p,radius,width,RhythmUnityConfig.TowerTargetWhite);
        }
        // Adjacent quads share their miter vertices. Opaque layers have no alpha seams at bends.
        internal static void Ribbon(VertexHelper vh,IReadOnlyList<(double x,double y)> points,float width,Color color,MeilingTower? tower=null)
        {
            int paintedEnd=-1;
            Color paintedColor=color;
            for(int i=0;i<points.Count-1;i++)
            {
                var c=color;
                if(tower!=null)
                {
                    int sample=tower.PathSampleIndex(i);
                    if(sample<tower.Samples.Count)
                    {
                        c=tower.Samples[sample].tracked ? RhythmUnityConfig.TowerTracked : RhythmUnityConfig.TowerPathMissed;
                        paintedEnd=i+1; paintedColor=c;
                    }
                }
                var a=Point(points,i); var b=Point(points,i+1);
                var u=Join(points,i)*width/2; var v=Join(points,i+1)*width/2;
                Quad(vh,a-u,a+u,b+v,b-v,c);
            }
            // Round the advancing paint edge over the unpainted core.
            if(paintedEnd>0 && paintedEnd<points.Count-1)
                Ring(vh,Point(points,paintedEnd),width/4,width/2,paintedColor);
            for(int end=0;end<2;end++)
            {
                int i=end==0 ? 0 : points.Count-1;
                var c=color;
                if(tower!=null)
                {
                    int sample=end==0 ? 0 : RhythmConfig.TowerSampleCount-1;
                    if(sample<tower.Samples.Count) c=tower.Samples[sample].tracked ? RhythmUnityConfig.TowerTracked : RhythmUnityConfig.TowerPathMissed;
                }
                Ring(vh,Point(points,i),width/2,width,c);
            }
        }
        private static Vector2 Point(IReadOnlyList<(double x,double y)> points,int i) => new Vector2((float)points[i].x,-(float)points[i].y);
        private static Vector2 Join(IReadOnlyList<(double x,double y)> points,int i)
        {
            var before=(Point(points,i)-Point(points,Math.Max(0,i-1))).normalized;
            var after=(Point(points,Math.Min(points.Count-1,i+1))-Point(points,i)).normalized;
            if(i==0) before=after; if(i==points.Count-1) after=before;
            var n=new Vector2(-before.y,before.x); var m=new Vector2(-after.y,after.x);
            var average=(n+m).normalized;
            return average/Vector2.Dot(average,m);
        }
        private static void Ring(VertexHelper vh, Vector2 center, float radius, float width, Color c, float fraction = 1)
        {
            int count = Mathf.CeilToInt(RhythmUnityConfig.CircleSegments*fraction);
            for (int i = 0; i < count; i++)
            {
                float a = (float)(2*Math.PI*i/RhythmUnityConfig.CircleSegments), b = (float)(2*Math.PI*Math.Min(i+1,fraction*RhythmUnityConfig.CircleSegments)/RhythmUnityConfig.CircleSegments);
                Vector2 u = new Vector2(Mathf.Sin(a),Mathf.Cos(a)), v = new Vector2(Mathf.Sin(b),Mathf.Cos(b));
                Quad(vh,center+u*(radius-width/2),center+u*(radius+width/2),center+v*(radius+width/2),center+v*(radius-width/2),c);
            }
        }
        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero); vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
    }
}
