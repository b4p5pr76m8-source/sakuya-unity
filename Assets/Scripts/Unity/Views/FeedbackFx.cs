#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class FeedbackFx : IDisposable
    {
        private readonly FxPrimitives fx;
        public FeedbackFx(Transform parent,ViewSpace space,Shader shader) { fx=new FxPrimitives(parent,space,shader); }
        public void Render(GameState s,Effects e,double now)
        {
            fx.Begin();
            if(s.Screen==Sakuya.Game.Screen.Play)
            {
                double offset=e.Offset(now);
                foreach(var trouble in s.Troubles)
                    if(trouble is DishTrouble dish && trouble.Status==TroubleStatus.Active)
                        foreach(var p in dish.Plates) if(p.Status==PlateStatus.Flying)
                        {
                            var shadow=Feedback.ShadowStyle(Dish.PlateTimeToImpact(p),now);var color=UiColor.From(shadow.Tint);
                            fx.Dot(new Point(p.X+offset,Config.Layout.FloorY),shadow.Radius,Config.Fx.Brink.ShadowHeight,color,false,true,UnityConfig.ShadowOrder);
                        }
                foreach(var trouble in s.Troubles) if(trouble is SunTrouble sun && trouble.Status==TroubleStatus.Active)
                {
                    var focus=Visuals.Focus(sun,now);foreach(var corner in focus.corners) fx.Path(corner,Config.SunDraw.Focus.LineWidth,UiColor.From(focus.color));
                }
                foreach(var p in e.Particles)
                {
                    var color=UiFactory.Color(Config.Fx.Gold);color.a=(float)(p.Remaining/Config.Fx.ParticleTime);
                    for(int i=0;i<Config.Fx.ParticleCount;i++)
                    { double a=Config.FullCircle*i/Config.Fx.ParticleCount;var position=Visuals.Radial(p,Config.Fx.ParticleTime,Config.Fx.ParticleSpeed,a);fx.Dot(new Point(position.X+offset,position.Y),Config.Fx.ParticleRadius,Config.Fx.ParticleRadius,color); }
                }
                foreach(var p in e.BarrierSparks)
                {
                    var color=UiFactory.Color(Config.Reimu.Color);color.a=(float)(p.Remaining/Config.Reimu.SparkTime);
                    for(int i=0;i<Config.Reimu.SparkCount;i++) { double a=Config.FullCircle*i/Config.Reimu.SparkCount;fx.Dot(Visuals.Radial(p,Config.Reimu.SparkTime,Config.Reimu.SparkSpeed,a),Config.Reimu.SparkRadius,Config.Reimu.SparkRadius,color); }
                }
            }
            fx.End();
        }
        public void Dispose() => fx.Dispose();
    }
}
