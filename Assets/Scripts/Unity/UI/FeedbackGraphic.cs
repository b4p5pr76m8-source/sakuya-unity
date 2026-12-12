#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    // 360×640の仮想座標を、Canvasの矩形へ一度だけ変換する。
    internal sealed class FeedbackGraphic : MaskableGraphic
    {
        private readonly List<(double x,double y,double radius,double width,Color color)> circles=new List<(double,double,double,double,Color)>();
        private readonly List<(Rect rect,Color color)> rectangles=new List<(Rect,Color)>();
        public void Clear() { circles.Clear();rectangles.Clear(); }
        public void Circle(double x,double y,double radius,double width,Color color) => circles.Add((x,y,radius,width,UiColor.Light(color)));
        public void Rectangle(Rect rect,Color color) => rectangles.Add((rect,UiColor.Light(color)));
        public void Refresh() => SetVerticesDirty();
        private Vector2 At(double x,double y) => new Vector2((float)x-rectTransform.pivot.x*rectTransform.rect.width,rectTransform.rect.height*(1-rectTransform.pivot.y)-(float)y);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach(var r in rectangles)
            {
                int n=vh.currentVertCount;vh.AddVert(At(r.rect.xMin,r.rect.yMin),r.color,Vector2.zero);vh.AddVert(At(r.rect.xMax,r.rect.yMin),r.color,Vector2.zero);vh.AddVert(At(r.rect.xMax,r.rect.yMax),r.color,Vector2.zero);vh.AddVert(At(r.rect.xMin,r.rect.yMax),r.color,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            foreach(var c in circles)
            {
                if(c.radius<=0 || c.color.a<=0) continue;
                double inner=c.width<=0?0:Math.Max(0,c.radius-c.width*Config.Half),outer=c.width<=0?c.radius:c.radius+c.width*Config.Half;
                int n=vh.currentVertCount;
                for(int i=0;i<=UnityConfig.CircleSegments;i++)
                { double a=Config.FullCircle*i/UnityConfig.CircleSegments;vh.AddVert(At(c.x+Math.Cos(a)*inner,c.y+Math.Sin(a)*inner),c.color,Vector2.zero);vh.AddVert(At(c.x+Math.Cos(a)*outer,c.y+Math.Sin(a)*outer),c.color,Vector2.zero);if(i>0) { int j=n+i*2;vh.AddTriangle(j-2,j-1,j+1);vh.AddTriangle(j-2,j+1,j); } }
            }
        }
    }
}
