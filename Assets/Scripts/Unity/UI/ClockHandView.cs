#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity
{
    internal sealed class ClockHandView
    {
        private readonly RectTransform wrist;
        private readonly List<(UnityEngine.UI.Image image,Color color)> parts=new List<(UnityEngine.UI.Image,Color)>();
        private double lastDegrees;
        private double? lastWindAngle;
        private int? lastPress;
        private float rotation;
        public ClockHandView(UiFactory ui,Transform parent)
        {
            wrist=ui.Group(parent,"Sakuya wrist",UiFactory.R(HandSettings.Wrist.x,HandSettings.Wrist.y,0,0));
            UnityEngine.UI.Image Part(string name,Rect rect,Sprite sprite,Color color,float angle=0)
            {
                rect.position-=HandSettings.Wrist;
                var image=ui.Image(wrist,name,rect,sprite,color);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
                parts.Add((image,color));return image;
            }
            if(ui.HasArt(HandSettings.ArtName)) { Part(HandSettings.ArtName,HandSettings.Bounds,ui.Sprite(HandSettings.ArtName),Color.white);return; }
            var palm=ui.Polygon("Glove palm",HandSettings.Silhouette);
            var finger=ui.Polygon("Glove finger",HandSettings.FingerShape);
            void Layer(string name,Rect rect,Sprite sprite,Color color,float angle=0)
            {
                Part(name+" edge",rect,sprite,HandSettings.Shade,angle);
                var inset=rect;inset.size*=HandSettings.EdgeInset;inset.center=rect.center;
                Part(name,inset,sprite,color,angle);
            }
            Layer("Black sleeve",HandSettings.Cuff,palm,HandSettings.Sleeve);
            for(int i=0;i<HandSettings.Frills;i++)
            {
                var r=new Rect(HandSettings.Cuff.x+i*HandSettings.Cuff.width/HandSettings.Frills,HandSettings.Cuff.y-HandSettings.FrillRise,HandSettings.FrillWidth,HandSettings.FrillHeight);
                Layer("Cuff frill",r,finger,HandSettings.Glove,(i-HandSettings.Frills*.5f)*HandSettings.FrillAngle);
            }
            Layer("Palm",HandSettings.Palm,palm,HandSettings.Glove);
            for(int i=0;i<HandSettings.Fingers.Length;i++) Layer("Curled finger "+i,HandSettings.Fingers[i],finger,HandSettings.Glove,HandSettings.FingerAngles[i]);
        }
        public void Render(GameState state,double now)
        {
            bool stopped=state.Mode==TimeMode.Stopped;
            double delta=state.WindDegrees-lastDegrees;lastDegrees=state.WindDegrees;
            double? angle=state.Wind?.Angle;
            double signed=angle.HasValue && lastWindAngle.HasValue && state.Wind?.PressId==lastPress
                ? (angle.Value-lastWindAngle.Value+Config.HalfTurnDegrees+Config.DegreesPerTurn)%Config.DegreesPerTurn-Config.HalfTurnDegrees:0;
            lastWindAngle=angle; lastPress=state.Wind?.PressId;
            float target=state.Wind!=null && delta>0?Mathf.Clamp((float)signed*HandSettings.WindResponse,-HandSettings.WristDegrees,HandSettings.WristDegrees):0;
            rotation=Mathf.Lerp(rotation,target,1-Mathf.Exp(-Time.unscaledDeltaTime/HandSettings.WindResponse));
            wrist.localRotation=Quaternion.Euler(0,0,stopped?0:-rotation);
            wrist.anchoredPosition=new Vector2(HandSettings.Wrist.x,-HandSettings.Wrist.y+(stopped?0:(float)Math.Sin(now*Math.PI*2*HandSettings.BreathHz)*HandSettings.BreathPixels));
            foreach(var p in parts)
            {
                var c=p.color;
                if(stopped) { float gray=(float)(c.r*Config.Fx.GrayWeights[0]+c.g*Config.Fx.GrayWeights[1]+c.b*Config.Fx.GrayWeights[2]);c=new Color(gray*(float)Config.Fx.BlueTint[0],gray*(float)Config.Fx.BlueTint[1],gray*(float)Config.Fx.BlueTint[2],c.a); }
                p.image.color=c;
            }
        }
    }
}
