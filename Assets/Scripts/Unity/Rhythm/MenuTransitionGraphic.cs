#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public enum MenuTransitionShape { Sector, UpperCut, LowerCut, Hands, Trail, Rim, CurtainLeft, CurtainRight, Flash }
    // All geometry uses vertex colours; no textures, temporary arrays or per-frame materials.
    public sealed class MenuTransitionGraphic : MaskableGraphic
    {
        internal MenuTransitionShape Shape;
        internal double Elapsed;
        internal double CutCenterX, CutCenterY;
        internal float Radius;
        internal Rect FlashBounds;
        internal MenuTransitionKind Kind;
        internal void Present(double elapsed) { Elapsed = elapsed; SetVerticesDirty(); }
        private static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int n = v.currentVertCount;
            v.AddVert(a,ca,Vector2.zero); v.AddVert(b,cb,Vector2.zero); v.AddVert(c,cc,Vector2.zero); v.AddVert(d,cd,Vector2.zero);
            v.AddTriangle(n,n+1,n+2); v.AddTriangle(n,n+2,n+3);
        }
        private static void Box(VertexHelper v,float x,float y,float w,float h,Color c) =>
            Quad(v,new Vector2(x,-y),new Vector2(x+w,-y),new Vector2(x+w,-y-h),new Vector2(x,-y-h),c,c,c,c);
        private static Vector2 Ray(float degrees) { float a = degrees*Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a),Mathf.Cos(a)); }
        private static void Line(VertexHelper v,Vector2 a,Vector2 b,float width,Color c)
        {
            Vector2 side = new Vector2(-(b-a).y,(b-a).x).normalized*width/2;
            Quad(v,a-side,b-side,b+side,a+side,c,c,c,c);
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var center = new Vector2(RhythmUnityConfig.ScreenSize.x/2,-RhythmUnityConfig.ScreenSize.y/2);
            float angle = (float)MenuTransition.ClockAngle(Elapsed);
            switch (Shape)
            {
                case MenuTransitionShape.Sector:
                    for (int i = 0; i < RhythmUnityConfig.TransitionSegments; i++)
                    {
                        float a = Mathf.Lerp(angle,(float)RhythmConfig.MenuFullTurn,(float)i/RhythmUnityConfig.TransitionSegments);
                        float b = Mathf.Lerp(angle,(float)RhythmConfig.MenuFullTurn,(float)(i+1)/RhythmUnityConfig.TransitionSegments);
                        int n = v.currentVertCount; v.AddVert(center,Color.white,Vector2.zero);
                        v.AddVert(center+Ray(a)*Radius,Color.white,Vector2.zero); v.AddVert(center+Ray(b)*Radius,Color.white,Vector2.zero); v.AddTriangle(n,n+1,n+2);
                    }
                    break;
                case MenuTransitionShape.UpperCut:
                case MenuTransitionShape.LowerCut:
                    float width = (float)RhythmConfig.MenuCutWidth;
                    float y0 = -(float)CutY(0), y1 = -(float)CutY(width);
                    bool upper = Shape == MenuTransitionShape.UpperCut;
                    float edge = upper ? 0 : -(float)RhythmConfig.MenuCutHeight;
                    Quad(v,new Vector2(0,edge),new Vector2(width,edge),new Vector2(width,y1),new Vector2(0,y0),Color.white,Color.white,Color.white,Color.white);
                    break;
                case MenuTransitionShape.Hands:
                    if (MenuTransition.ClockEdgesVisible(Elapsed))
                    {
                        Line(v,center,center+Ray(0)*Radius,RhythmUnityConfig.TransitionEdgeGlowWidth,new Color(1,1,1,RhythmUnityConfig.TransitionGlowAlpha));
                        Line(v,center,center+Ray(angle)*Radius,RhythmUnityConfig.TransitionEdgeGlowWidth,new Color(1,1,1,RhythmUnityConfig.TransitionGlowAlpha));
                        Line(v,center,center+Ray(0)*Radius,RhythmUnityConfig.TransitionEdgeWidth,RhythmUnityConfig.MenuGold);
                        Line(v,center,center+Ray(angle)*Radius,RhythmUnityConfig.TransitionEdgeWidth,RhythmUnityConfig.MenuCream);
                    }
                    Hand(v,center,angle,RhythmUnityConfig.TransitionHandLong,RhythmUnityConfig.TransitionHandWidth,RhythmUnityConfig.MenuCream);
                    Hand(v,center,angle/RhythmUnityConfig.MenuDialHours,RhythmUnityConfig.TransitionHandShort,RhythmUnityConfig.TransitionShortWidth,RhythmUnityConfig.MenuGold);
                    for (int i = 0; i < RhythmUnityConfig.TransitionSegments; i++)
                    {
                        int n=v.currentVertCount; v.AddVert(center,RhythmUnityConfig.MenuGold,Vector2.zero);
                        v.AddVert(center+Ray(i*(float)RhythmConfig.MenuFullTurn/RhythmUnityConfig.TransitionSegments)*RhythmUnityConfig.TransitionHubRadius,RhythmUnityConfig.MenuGold,Vector2.zero);
                        v.AddVert(center+Ray((i+1)*(float)RhythmConfig.MenuFullTurn/RhythmUnityConfig.TransitionSegments)*RhythmUnityConfig.TransitionHubRadius,RhythmUnityConfig.MenuGold,Vector2.zero); v.AddTriangle(n,n+1,n+2);
                    }
                    break;
                case MenuTransitionShape.Trail:
                    if (Elapsed < RhythmConfig.MenuKnifeStart || Elapsed > RhythmConfig.MenuKnifeSwapAt) break;
                    Trail(v,RhythmUnityConfig.TransitionTrailWidth,RhythmUnityConfig.TransitionIce);
                    Trail(v,RhythmUnityConfig.TransitionTrailCore,Color.white); break;
                case MenuTransitionShape.Rim:
                    float progress = (float)MenuTransition.Progress(Elapsed,RhythmConfig.MenuKnifeSwapAt,RhythmConfig.MenuKnifeSeconds);
                    if (progress <= 0 || progress >= 1) break;
                    Vector2 rimCenter = RhythmUnityConfig.MenuDial.center; rimCenter.y = -rimCenter.y;
                    float r = RhythmUnityConfig.MenuDial.width*RhythmUnityConfig.MenuDialRimRadius/RhythmUnityConfig.MenuDialUnits;
                    for (int i=0;i<RhythmUnityConfig.TransitionSegments;i++)
                    {
                        float a=(float)(RhythmConfig.MenuRimStartDegrees+progress*RhythmConfig.MenuRimTravelDegrees+i*RhythmConfig.MenuRimArcDegrees/RhythmUnityConfig.TransitionSegments);
                        float b=a+(float)RhythmConfig.MenuRimArcDegrees/RhythmUnityConfig.TransitionSegments;
                        Line(v,rimCenter+Ray(a)*r,rimCenter+Ray(b)*r,RhythmUnityConfig.TransitionEdgeGlowWidth,new Color(1,1,1,RhythmUnityConfig.TransitionGlowAlpha));
                        Line(v,rimCenter+Ray(a)*r,rimCenter+Ray(b)*r,RhythmUnityConfig.TransitionEdgeWidth,RhythmUnityConfig.MenuCream);
                    }
                    break;
                case MenuTransitionShape.CurtainLeft:
                case MenuTransitionShape.CurtainRight: Curtain(v); break;
                case MenuTransitionShape.Flash:
                    if (FlashBounds.width<=0 || FlashBounds.height<=0) break;
                    var flash = RhythmUnityConfig.TransitionFlashCream; flash.a = (float)MenuTransition.FlashOpacity(Kind,Elapsed);
                    var f = FlashBounds; float pad=RhythmUnityConfig.TransitionFlashPadding, border=RhythmUnityConfig.TransitionFlashBorder;
                    FlashGlow(v,new Rect(f.x-pad,f.y-pad,f.width+pad*2,f.height+pad*2),flash.a);
                    Box(v,f.x-pad,f.y-pad,f.width+pad*2,border,flash); Box(v,f.x-pad,f.yMax+pad-border,f.width+pad*2,border,flash);
                    Box(v,f.x-pad,f.y-pad,border,f.height+pad*2,flash); Box(v,f.xMax+pad-border,f.y-pad,border,f.height+pad*2,flash);
                    var fill=RhythmUnityConfig.TransitionFlashFill;
                    fill.a=flash.a*RhythmUnityConfig.TransitionFlashFillAlpha; Box(v,f.x,f.y,f.width,f.height,fill); break;
            }
        }
        private static void Hand(VertexHelper v,Vector2 center,float angle,float length,float width,Color color) =>
            Line(v,center-Ray(angle)*RhythmUnityConfig.TransitionHandTail,center+Ray(angle)*length,width,color);
        private static void FlashGlow(VertexHelper v,Rect bounds,float opacity)
        {
            float spread=RhythmUnityConfig.TransitionFlashGlowWidth;
            var inner=RhythmUnityConfig.MenuGold; inner.a=opacity*RhythmUnityConfig.TransitionFlashGlowAlpha;
            var outer=inner; outer.a=0;
            var a=new Vector2(bounds.x,-bounds.y); var b=new Vector2(bounds.xMax,-bounds.y);
            var c=new Vector2(bounds.xMax,-bounds.yMax); var d=new Vector2(bounds.x,-bounds.yMax);
            var aa=a+new Vector2(-spread,spread); var bb=b+new Vector2(spread,spread);
            var cc=c+new Vector2(spread,-spread); var dd=d+new Vector2(-spread,-spread);
            Quad(v,aa,bb,b,a,outer,outer,inner,inner);
            Quad(v,b,bb,cc,c,inner,outer,outer,inner);
            Quad(v,d,c,cc,dd,inner,inner,outer,outer);
            Quad(v,aa,a,d,dd,outer,inner,inner,outer);
        }
        private double CutY(double x) => NightSelectionLayout.CutY(x,CutCenterX,CutCenterY);
        private void Trail(VertexHelper v,float width,Color c)
        {
            float x=(float)MenuTransition.KnifeX(Elapsed), y=-(float)CutY(x), from=(float)RhythmConfig.MenuKnifeFromX;
            Quad(v,new Vector2(from,-(float)CutY(from)),new Vector2(x,y-width),
                new Vector2(x-RhythmUnityConfig.TransitionTrailTail,-(float)CutY(x-RhythmUnityConfig.TransitionTrailTail)),new Vector2(x,y+width),c,c,c,c);
        }
        private void Curtain(VertexHelper v)
        {
            var rect=rectTransform.rect; float closure=(float)MenuTransition.CurtainClosure(Elapsed);
            float width=rect.width/2, x=Shape==MenuTransitionShape.CurtainLeft ? -width*(1-closure) : rect.width-width*closure;
            // Rect's top-left is the viewport's origin; this graphic itself is fitted to the viewport.
            float y=0, h=rect.height;
            var stops=RhythmUnityConfig.CurtainFoldStops;
            var colors=RhythmUnityConfig.CurtainFoldColors;
            for(int fold=0;fold<RhythmUnityConfig.CurtainFolds;fold++)
            {
                for(int i=0;i<stops.Length-1;i++)
                {
                    float a=(fold+stops[i])/RhythmUnityConfig.CurtainFolds, b=(fold+stops[i+1])/RhythmUnityConfig.CurtainFolds;
                    Color ca=colors[i], cb=colors[i+1];
                    Quad(v,new Vector2(x+a*width,-y),new Vector2(x+b*width,-y),new Vector2(x+b*width,-h),new Vector2(x+a*width,-h),ca,cb,cb,ca);
                }
            }
            var shade=RhythmUnityConfig.TransitionDark; shade.a=RhythmUnityConfig.CurtainShadeAlpha;
            var clear=shade; clear.a=0;
            float shadeHeight=h*RhythmUnityConfig.CurtainShadeHeight;
            Quad(v,new Vector2(x,0),new Vector2(x+width,0),new Vector2(x+width,-shadeHeight),new Vector2(x,-shadeHeight),shade,shade,clear,clear);
            Quad(v,new Vector2(x,-h+shadeHeight),new Vector2(x+width,-h+shadeHeight),new Vector2(x+width,-h),new Vector2(x,-h),clear,clear,shade,shade);
            float edge=Shape==MenuTransitionShape.CurtainLeft ? x+width-RhythmUnityConfig.CurtainGoldEdge : x;
            Box(v,edge,0,RhythmUnityConfig.CurtainGoldEdge,h,RhythmUnityConfig.MenuGold);
            Box(v,x,h-RhythmUnityConfig.CurtainHem,width,RhythmUnityConfig.CurtainHem,RhythmUnityConfig.MenuMutedGold);
            Box(v,x,h-RhythmUnityConfig.CurtainHem,width,RhythmUnityConfig.CurtainHemLine,RhythmUnityConfig.MenuCream);
            for(float fx=0;fx<width;fx+=RhythmUnityConfig.CurtainFringeStep)
                Box(v,x+fx,h-RhythmUnityConfig.CurtainHem+RhythmUnityConfig.CurtainHemLine,Mathf.Min(RhythmUnityConfig.CurtainFringeWidth,width-fx),RhythmUnityConfig.CurtainHem-RhythmUnityConfig.CurtainHemLine,RhythmUnityConfig.MenuGold);
        }
    }
}
