#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class DashView : IDisposable
    {
        private readonly ViewSpace space;
        private readonly Transform parent;
        private readonly Shader shader;
        private readonly Dictionary<string,Texture2D> art;
        private readonly List<CharacterView> boards=new List<CharacterView>();
        private readonly FxPrimitives fx;
        private int used;
        public DashView(Transform parent,ViewSpace space,Shader shader,Texture2D[] textures)
        { this.parent=parent;this.space=space;this.shader=shader;art=textures.ToDictionary(t=>t.name);fx=new FxPrimitives(parent,space,shader); }
        private void Show(Point position,DashPose pose,double alpha)
        {
            var visual=new DashVisual(position,pose,alpha);
            if(!art.TryGetValue(visual.Pose.Frame,out var texture)) { var color=UiFactory.Color(Config.StrokeDraw.OrbColor);color.a=(float)alpha;fx.Dot(position,visual.FallbackRadius,visual.FallbackRadius,color);return; }
            if(used==boards.Count) boards.Add(new CharacterView(parent,shader));
            var rect=visual.Rect;
            boards[used++].Show(space,texture,RoomView.Rect(rect.X,rect.Y,rect.Width,rect.Height),UnityConfig.DishDepth,visual.Pose.Flipped,alpha:visual.Alpha,fixable:true,sortingOrder:UnityConfig.DashOrder,unlit:true);
        }
        public void Render(GameState s,Effects effects)
        {
            used=0;fx.Begin();
            if(s.Screen==Sakuya.Game.Screen.Play)
            {
                foreach(var t in effects.DashTrails) Show(t.Position,t.Pose,Poses.TrailAlpha(t.Remaining));
                if(s.Dash!=null) Show(Stroke.StrokePosition(s.Stroke,s.Dash.Elapsed/s.Dash.Duration),Poses.DashPose(s.Stroke,s.Dash.Elapsed,s.Dash.Duration),1);
                foreach(var spark in effects.DashSparks)
                {
                    var position=Visuals.Radial(spark,Config.StrokeDraw.SparkTime,Config.StrokeDraw.SparkSpeed,spark.Angle);
                    var color=UiFactory.Color(Config.StrokeDraw.Color);color.a=(float)(spark.Remaining/Config.StrokeDraw.SparkTime);
                    fx.Dot(position,Config.StrokeDraw.SparkRadius,Config.StrokeDraw.SparkRadius,color);
                }
            }
            fx.End();for(int i=used;i<boards.Count;i++) boards[i].Hide();
        }
        public void Dispose() { foreach(var b in boards) b.Dispose();fx.Dispose(); }
    }
}
