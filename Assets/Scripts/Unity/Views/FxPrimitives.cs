#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
using UnityEngine;
using UnityEngine.Rendering;
namespace Sakuya.Unity
{
    // 線も粒も同じ unlit 材質・色変換を通す。新しい shader のシーン参照は不要。
    internal sealed class FxPrimitives : IDisposable
    {
        private readonly Transform root;
        private readonly ViewSpace space;
        private readonly Material material, glowMaterial;
        private static int budgetFrame=-1, feedbackDots;
        private readonly Texture2D disc;
        private readonly Shader shader;
        private readonly List<LineRenderer> lines=new List<LineRenderer>();
        private readonly List<CharacterView> dots=new List<CharacterView>();
        private int lineUsed,dotUsed;
        public FxPrimitives(Transform parent,ViewSpace space,Shader shader)
        {
            root=new GameObject("Feedback geometry").transform;root.SetParent(parent,false);this.space=space;this.shader=shader;
            material=new Material(shader);material.mainTexture=Texture2D.whiteTexture;material.SetFloat("_FxUnlit",1);
            glowMaterial=new Material(material);glowMaterial.SetFloat("_DstBlend",(float)BlendMode.One);glowMaterial.SetFloat("_SoftFx",1);
            int size=UnityConfig.FxDiscSize; disc=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) { float r=new Vector2((x+.5f)/size*2-1,(y+.5f)/size*2-1).magnitude;pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01((1-r)*size*UnityConfig.FxDiscSoftness)); }
            disc.SetPixels(pixels);disc.Apply();disc.wrapMode=TextureWrapMode.Clamp;
        }
        public void Begin() { lineUsed=dotUsed=0; }
        public void Path(IReadOnlyList<Point> points,double width,Color color,bool fixable=true,int order=UnityConfig.StrokeOrder,bool additive=false)
        {
            if(points.Count<2) return;
            if(lineUsed==lines.Count)
            {
                var go=new GameObject("Stroke");go.transform.SetParent(root,false);var l=go.AddComponent<LineRenderer>();
                l.sharedMaterial=material;l.useWorldSpace=true;l.numCapVertices=UnityConfig.LineRoundVertices;l.numCornerVertices=UnityConfig.LineRoundVertices;l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;
                lines.Add(l);
            }
            var line=lines[lineUsed++];line.gameObject.SetActive(true);line.gameObject.layer=fixable?Math.Max(0,LayerMask.NameToLayer(UnityConfig.FixableLayer)):0;
            line.sharedMaterial=additive?glowMaterial:material;
            line.sortingOrder=order;line.positionCount=points.Count;line.widthMultiplier=space.PixelsToMeters(width,UnityConfig.DishDepth);
            Color tint=UiColor.Light(color);line.startColor=line.endColor=tint;
            for(int i=0;i<points.Count;i++) line.SetPosition(i,space.ToWorld(points[i].X,points[i].Y,UnityConfig.DishDepth));
        }
        public void Ring(Point center,double radius,double width,Color color,double progress=1,bool fixable=true,int order=UnityConfig.StrokeOrder)
        {
            var points=new List<Point>();int count=Math.Max(1,(int)Math.Ceiling(UnityConfig.CircleSegments*progress));
            for(int i=0;i<=count;i++) { double angle=Config.FullCircle*(progress*i/count-Config.Half*Config.Half);points.Add(new Point(center.X+Math.Cos(angle)*radius,center.Y+Math.Sin(angle)*radius)); }
            Path(points,width,color,fixable,order);
        }
        public void Dot(Point p,double rx,double ry,Color color,bool light=true,bool fixable=true,int order=UnityConfig.ParticleOrder,bool additive=false,bool soft=false,bool priority=false)
        {
            if(budgetFrame!=Time.frameCount) { budgetFrame=Time.frameCount;feedbackDots=0; }
            if(fixable && feedbackDots>=(priority?UnityConfig.FeedbackDotLimit:UnityConfig.FeedbackDotLimit-UnityConfig.TipParticleReserve)) return;
            if(fixable) feedbackDots++;
            if(dotUsed==dots.Count) dots.Add(new CharacterView(root,shader));
            dots[dotUsed++].Show(space,disc,RoomView.Rect(p.X-rx,p.Y-ry,rx*2,ry*2),UnityConfig.DishDepth,alpha:1,fixable:fixable,tint:light?UiColor.Light(color):color,sortingOrder:order,unlit:true,outline:false,additive:additive,soft:soft);
        }
        public void End() { for(int i=lineUsed;i<lines.Count;i++) lines[i].gameObject.SetActive(false);for(int i=dotUsed;i<dots.Count;i++) dots[i].Hide(); }
        public void Dispose() { foreach(var d in dots) d.Dispose();UnityEngine.Object.Destroy(root.gameObject);UnityEngine.Object.Destroy(material);UnityEngine.Object.Destroy(glowMaterial);UnityEngine.Object.Destroy(disc); }
    }
}
