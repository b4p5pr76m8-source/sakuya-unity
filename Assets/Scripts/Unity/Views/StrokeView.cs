#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class StrokeView : IDisposable
    {
        private readonly FxPrimitives fx;
        public StrokeView(Transform parent,ViewSpace space,Shader shader) { fx=new FxPrimitives(parent,space,shader); }
        public void Render(GameState s,double now)
        {
            fx.Begin();
            if(s.Screen==Sakuya.Game.Screen.Play && s.Mode==TimeMode.Stopped)
            {
                Color gold=UiFactory.Color(Config.StrokeDraw.Color);
                // 広い薄光と4pxの芯。部屋の上の Fixable カメラに描く。
                var halo=gold;halo.a=UnityConfig.StrokeHaloAlpha;fx.Path(s.Stroke,Config.StrokeDraw.Width+UnityConfig.StrokeHaloWidth,halo,additive:true);
                fx.Path(s.Stroke,Config.StrokeDraw.Width,gold);
                if(s.Dash!=null) fx.Path(Poses.Visited(s),Config.StrokeDraw.Width,UiFactory.Color(Config.StrokeDraw.OrbColor));
                else if(s.Stroke.Count>0)
                {
                    foreach(var t in s.Troubles)
                    {
                        if(t.Status!=TroubleStatus.Active) continue;
                        if(t is DishTrouble d) foreach(var p in d.Plates) if(p.Status==PlateStatus.Flying && Stroke.StrokeReaches(s.Stroke,new Point(p.X,p.Y))) fx.Ring(new Point(p.X,p.Y),Config.StrokeDraw.RingRadius,Config.StrokeDraw.RingWidth,Color.white);
                        if(t is ChandelierTrouble c)
                        {
                            double progress=Math.Min(1,Chandelier.LoopDegrees(s.Stroke,new Point(c.X,c.Y))/Config.ChandelierLoopDegrees);
                            if(progress>0) fx.Ring(new Point(c.X,c.Y),Config.Chandelier.RingRadius,Config.StrokeDraw.RingWidth,progress>=1?Color.white:gold,progress);
                        }
                        if(t is MarisaTrouble m && Stroke.StrokeReaches(s.Stroke,new Point(m.X,m.Y),Config.MarisaReach)) fx.Ring(new Point(m.X,m.Y),Config.MarisaReach,Config.StrokeDraw.RingWidth,Color.white);
                        if(t is SunTrouble && Stroke.StrokeCrossesCurtain(s.Stroke)) fx.Ring(new Point((Config.StrokeCurtain.MinX+Config.StrokeCurtain.MaxX)*Config.Half,(Config.StrokeCurtain.MinY+Config.StrokeCurtain.MaxY)*Config.Half),Config.StrokeDraw.RingRadius,Config.StrokeDraw.RingWidth,Color.white);
                    }
                    var tip=s.Stroke[s.Stroke.Count-1];fx.Dot(tip,Config.StrokeDraw.Width*UnityConfig.TipSparkScale,Config.StrokeDraw.Width*UnityConfig.TipSparkScale,UiFactory.Color(Config.StrokeDraw.OrbColor),additive:true,soft:true,priority:true);
                    double angle=now*UnityConfig.TipSparkSpeed;
                    fx.Dot(new Point(tip.X+Math.Cos(angle)*UnityConfig.TipSparkOrbit,tip.Y+Math.Sin(angle)*UnityConfig.TipSparkOrbit),Config.StrokeDraw.SparkRadius*UnityConfig.TipSparkScale,Config.StrokeDraw.SparkRadius*UnityConfig.TipSparkScale,gold,additive:true,soft:true,priority:true);
                }
            }
            fx.End();
        }
        public void Dispose() => fx.Dispose();
    }
}
