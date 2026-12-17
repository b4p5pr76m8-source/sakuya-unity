#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Tile and separate halo share state, but the halo renders behind the entire row list.
    public sealed class MenuTileGlowGraphic : MaskableGraphic
    {
        internal NightSelectionRow Row;
        internal bool Playable, Pressed, GlowOnly;
        internal MenuTileGlowGraphic? Halo;
        internal float Inset, Glow, Flash;
        private Vector2 Point(int i,float offset)
        {
            int count=RhythmUnityConfig.NightArcSegments;
            bool left=i>count;
            float p=left ? (float)(2*count+1-i)/count : (float)i/count;
            double y=Row.Top-offset+(Row.Height+2*offset)*p;
            var c=RhythmUnityConfig.MenuDial.center;
            return new Vector2((float)NightSelectionLayout.ContourX(y,c.x,c.y,Inset,offset,left),-(float)(y-Row.Top));
        }
        private static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int n=v.currentVertCount;
            v.AddVert(a,ca,Vector2.zero); v.AddVert(b,cb,Vector2.zero); v.AddVert(c,cc,Vector2.zero); v.AddVert(d,cd,Vector2.zero);
            v.AddTriangle(n,n+1,n+2); v.AddTriangle(n,n+2,n+3);
        }
        private void Ring(VertexHelper v,float inner,float outer,Color a,Color b)
        {
            int count=2*(RhythmUnityConfig.NightArcSegments+1);
            for(int i=0;i<count;i++)
            {
                int next=(i+1)%count;
                Quad(v,Point(i,inner),Point(next,inner),Point(next,outer),Point(i,outer),a,a,b,b);
            }
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear(); float weight=Playable ? (float)Row.Weight : 0;
            float border=Mathf.Lerp(RhythmUnityConfig.NightLockedBorder,RhythmUnityConfig.NightBorder,weight);
            Color edge=Playable ? Color.Lerp(RhythmUnityConfig.NightIdleGold,RhythmUnityConfig.MenuGold,weight) : RhythmUnityConfig.MenuMutedGold, clear=edge; clear.a=0;
            if(GlowOnly)
            {
                if(!Playable || weight<=0 && Flash<=0 && !Pressed) return;
                float strength=Mathf.Lerp(Glow*weight,RhythmUnityConfig.NightGlowAccentAlpha,Mathf.Clamp01(Pressed ? 1 : Flash));
                var center=RhythmUnityConfig.MenuDial.center;
                var inner=NightSelectionLayout.GlowContour(Row,center.x,center.y,Inset,border/2,
                    RhythmUnityConfig.NightArcSegments,RhythmUnityConfig.NightGlowCornerSegments);
                for(int i=0;i<RhythmUnityConfig.NightGlowSteps;i++)
                {
                    float a=RhythmUnityConfig.NightGlowExtent*i/RhythmUnityConfig.NightGlowSteps;
                    float b=RhythmUnityConfig.NightGlowExtent*(i+1)/RhythmUnityConfig.NightGlowSteps;
                    var outer=NightSelectionLayout.GlowContour(Row,center.x,center.y,Inset,border/2+b,
                        RhythmUnityConfig.NightArcSegments,RhythmUnityConfig.NightGlowCornerSegments);
                    Color ca=edge, cb=edge;
                    ca.a=strength*(float)NightSelectionLayout.GlowFalloff(a,RhythmUnityConfig.NightGlowExtent,RhythmUnityConfig.NightGlowSigma);
                    cb.a=strength*(float)NightSelectionLayout.GlowFalloff(b,RhythmUnityConfig.NightGlowExtent,RhythmUnityConfig.NightGlowSigma);
                    for(int j=0;j<inner.Length;j++)
                    {
                        int next=(j+1)%inner.Length;
                        Vector2 Local((double x,double y) p) => new Vector2((float)p.x,-(float)(p.y-Row.Top));
                        Quad(v,Local(inner[j]),Local(inner[next]),Local(outer[next]),Local(outer[j]),ca,ca,cb,cb);
                    }
                    inner=outer;
                }
                return;
            }
            // Horizontal scan strips interpolate the red gradient without a texture.
            int segments=RhythmUnityConfig.NightArcSegments;
            Color l=Playable ? RhythmUnityConfig.MenuSelected : RhythmUnityConfig.NightLockedFill;
            Color r=Playable ? RhythmUnityConfig.MenuPanelRed : RhythmUnityConfig.NightLockedFill;
            if(Pressed) { l=Color.Lerp(l,RhythmUnityConfig.MenuCream,RhythmUnityConfig.NightPressedLight); r=Color.Lerp(r,RhythmUnityConfig.MenuCream,RhythmUnityConfig.NightPressedLight); }
            if(Playable) l.a=r.a=Mathf.Lerp(RhythmUnityConfig.NightIdleFillAlpha,1,weight);
            l*=color; r*=color; l=Color.Lerp(l,RhythmUnityConfig.MenuCream,Flash*RhythmUnityConfig.NightArrivalBrightness);
            r=Color.Lerp(r,RhythmUnityConfig.MenuCream,Flash*RhythmUnityConfig.NightArrivalBrightness);
            for(int i=0;i<segments;i++)
                Quad(v,Point(2*segments+1-i,0),Point(i,0),Point(i+1,0),Point(2*segments-i,0),l,r,r,l);
            Ring(v,-border/2,border/2,edge,edge);
            Ring(v,border/2,border/2+RhythmUnityConfig.NightFeather,edge,clear);
            Ring(v,-border/2-RhythmUnityConfig.NightFeather,-border/2,clear,edge);
        }
        internal void SyncHalo()
        {
            if(Halo==null) return;
            Halo.Row=Row; Halo.Playable=Playable; Halo.Inset=Inset;
            Halo.Glow=Glow; Halo.Flash=Flash; Halo.Pressed=Pressed; Halo.SetVerticesDirty();
        }
        public override bool Raycast(Vector2 screenPoint,Camera eventCamera)
        {
            if(!base.Raycast(screenPoint,eventCamera) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screenPoint,eventCamera,out var p)) return false;
            var c=RhythmUnityConfig.MenuDial.center;
            return NightSelectionLayout.Contains(p.x,Row.Top-p.y,Row,c.x,c.y,Inset);
        }
    }
    public sealed class MenuNightButton : Button
    {
        protected override void DoStateTransition(SelectionState state,bool instant)
        {
            if(targetGraphic is MenuTileGlowGraphic tile)
            {
                tile.Pressed=state==SelectionState.Pressed; tile.SetVerticesDirty(); tile.SyncHalo();
            }
        }
    }
    public sealed class MenuNightNeedleGraphic : MaskableGraphic
    {
        internal float Angle, GhostNear, GhostFar, GhostNearAlpha, GhostFarAlpha;
        private float drawn, opacity;
        private static float HalfWidth(float x)
        {
            float length=RhythmUnityConfig.NightNeedleLength;
            float start=length-RhythmUnityConfig.NightNeedleBulbStart, end=length-RhythmUnityConfig.NightNeedleBulbEnd;
            if(x<start) return RhythmUnityConfig.NightNeedleShaft;
            if(x>end) return RhythmUnityConfig.NightNeedleNeck*(length-x)/(length-end);
            // Cubic Bezier silhouette from the reference, sampled by its parameter.
            float lo=0,hi=1;
            for(int i=0;i<RhythmUnityConfig.NightNeedleBezierIterations;i++)
            {
                float t=(lo+hi)/2, u=1-t;
                float bx=u*u*u*start+3*u*u*t*(length-RhythmUnityConfig.NightNeedleControl1)+3*u*t*t*(length-RhythmUnityConfig.NightNeedleControl2)+t*t*t*end;
                if(bx<x) lo=t; else hi=t;
            }
            float p=(lo+hi)/2,q=1-p;
            return q*q*q*RhythmUnityConfig.NightNeedleShaft+3*q*q*p*RhythmUnityConfig.NightNeedleBend1+3*q*p*p*RhythmUnityConfig.NightNeedleBend2+p*p*p*RhythmUnityConfig.NightNeedleNeck;
        }
        private Vector2 Position(float x,float y)
        {
            float a=drawn*Mathf.Deg2Rad;
            var c=RhythmUnityConfig.MenuDial.center;
            return new Vector2(c.x+Mathf.Sin(a)*x+Mathf.Cos(a)*y,-c.y+Mathf.Cos(a)*x-Mathf.Sin(a)*y);
        }
        private void Strip(VertexHelper v,float x0,float x1,float low0,float low1,float high0,float high1,Color a,Color b)
        {
            int n=v.currentVertCount; a.a*=opacity; b.a*=opacity;
            v.AddVert(Position(x0,low0),a,Vector2.zero); v.AddVert(Position(x1,low1),a,Vector2.zero);
            v.AddVert(Position(x1,high1),b,Vector2.zero); v.AddVert(Position(x0,high0),b,Vector2.zero);
            v.AddTriangle(n,n+1,n+2); v.AddTriangle(n,n+2,n+3);
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Draw(v,GhostFar,GhostFarAlpha); Draw(v,GhostNear,GhostNearAlpha); Draw(v,Angle,1);
        }
        private void Draw(VertexHelper v,float angle,float alpha)
        {
            if(alpha<=0) return;
            drawn=angle; opacity=alpha; int count=RhythmUnityConfig.NightNeedleSegments;
            float length=RhythmUnityConfig.NightNeedleLength, border=RhythmUnityConfig.NightNeedleBorder/2;
            Color clear=RhythmUnityConfig.MenuRed; clear.a=0;
            for(int i=0;i<count;i++)
            {
                float x0=length*i/count,x1=length*(i+1)/count, a=HalfWidth(x0),b=HalfWidth(x1);
                Strip(v,x0,x1,-a,-b,a,b,RhythmUnityConfig.MenuCream,RhythmUnityConfig.MenuCream);
                Strip(v,x0,x1,a-border,b-border,a+border,b+border,RhythmUnityConfig.MenuRed,RhythmUnityConfig.MenuRed);
                Strip(v,x0,x1,-a-border,-b-border,-a+border,-b+border,RhythmUnityConfig.MenuRed,RhythmUnityConfig.MenuRed);
                Strip(v,x0,x1,a+border,b+border,a+border+RhythmUnityConfig.NightFeather,b+border+RhythmUnityConfig.NightFeather,RhythmUnityConfig.MenuRed,clear);
                Strip(v,x0,x1,-a-border-RhythmUnityConfig.NightFeather,-b-border-RhythmUnityConfig.NightFeather,-a-border,-b-border,clear,RhythmUnityConfig.MenuRed);
            }
            float hole=length-RhythmUnityConfig.NightNeedleHoleAt,r=RhythmUnityConfig.NightNeedleHoleRadius;
            Color holeColor=RhythmUnityConfig.MenuDialRed; holeColor.a*=opacity;
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count; int n=v.currentVertCount;
                v.AddVert(Position(hole,0),holeColor,Vector2.zero);
                v.AddVert(Position(hole+Mathf.Cos(a)*r,Mathf.Sin(a)*r),holeColor,Vector2.zero);
                v.AddVert(Position(hole+Mathf.Cos(b)*r,Mathf.Sin(b)*r),holeColor,Vector2.zero); v.AddTriangle(n,n+1,n+2);
            }
        }
    }
}
