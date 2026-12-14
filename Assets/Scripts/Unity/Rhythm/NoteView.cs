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
        { public double Start; public Vector2 Position; public Color Color; public TextMeshProUGUI Label = null!; }
        internal void Initialize(RhythmUiFactory factory, RhythmText text)
        { this.factory = factory; this.text = text; raycastTarget = false; }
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
            feedback.Add(new Feedback { Start = time, Position = new Vector2((float)e.X,(float)e.Y), Color = color, Label = label });
        }
        public void Clear()
        {
            foreach (var f in feedback) Destroy(f.Label.gameObject);
            feedback.Clear(); session = null; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (session == null) return;
            foreach (var n in session.Notes)
            {
                if ((n.Status != NoteStatus.Pending && n.Status != NoteStatus.Holding) || songTime < n.AppearTime) continue;
                float target = n.Kind == NoteKind.Watch ? (float)RhythmConfig.WatchTargetRadius : (float)RhythmConfig.TargetRadius;
                Color c = RhythmUnityConfig.Gold;
                Vector2 p = new Vector2((float)n.X,-(float)n.Y);
                if (n.Kind == NoteKind.Watch)
                {
                    float glow = (float)NoteVisualMath.Progress(songTime,n.AppearTime,n.CloseTime);
                    Color halo = RhythmUnityConfig.Gold; halo.a = glow*RhythmUnityConfig.WatchGlowAlpha;
                    Ring(vh,p,target+RhythmUnityConfig.WatchGlowWidth/2,RhythmUnityConfig.WatchGlowWidth,halo);
                    c = Color.Lerp(c,Color.white,glow);
                }
                Ring(vh,p,target,RhythmUnityConfig.RingWidth,RhythmUnityConfig.White);
                Ring(vh,p,(float)NoteVisualMath.Radius(n,songTime,target),RhythmUnityConfig.RingWidth,c);
                if (n.Kind == NoteKind.Hold)
                {
                    Ring(vh,p,target+RhythmUnityConfig.HoldGap,RhythmUnityConfig.HoldWidth,RhythmUnityConfig.BarBack);
                    if (n.Status == NoteStatus.Holding)
                        Ring(vh,p,target+RhythmUnityConfig.HoldGap,RhythmUnityConfig.HoldWidth,c,(float)NoteVisualMath.HoldProgress(n,songTime));
                }
                if (n.Kind == NoteKind.Watch)
                {
                    Line(vh,p,p+Vector2.up*RhythmUnityConfig.WatchHandLength,RhythmUnityConfig.RingWidth,c);
                    Line(vh,p,p+Vector2.right*RhythmUnityConfig.WatchHandLength/2,RhythmUnityConfig.RingWidth,c);
                    Ring(vh,p+Vector2.up*(target+RhythmUnityConfig.HoldGap),RhythmUnityConfig.HoldGap,RhythmUnityConfig.RingWidth,c);
                }
            }
            foreach (var f in feedback)
            {
                float t = (float)NoteVisualMath.Progress(songTime,f.Start,f.Start+RhythmUnityConfig.FeedbackSeconds);
                var c = f.Color; c.a = 1-t;
                Ring(vh,new Vector2(f.Position.x,-f.Position.y),(float)RhythmConfig.TargetRadius+t*RhythmUnityConfig.FeedbackExpand,RhythmUnityConfig.RingWidth,c);
            }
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
        private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
        { Vector2 n = new Vector2(-(b-a).y,(b-a).x).normalized*width/2; Quad(vh,a-n,a+n,b+n,b-n,c); }
        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero); vh.AddVert(d,color,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
    }
}
