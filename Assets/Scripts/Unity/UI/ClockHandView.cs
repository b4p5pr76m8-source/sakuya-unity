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
        private readonly RectTransform wrist,frontWrist;
        private readonly List<(UnityEngine.UI.Image image,Color color)> parts=new List<(UnityEngine.UI.Image,Color)>();
        private double lastDegrees;
        private double? lastWindAngle;
        private int? lastPress;
        private float rotation;
        public ClockHandView(UiFactory ui,Transform parent,Transform watch)
        {
            RectTransform Wrist(string name) => ui.Group(parent,name,UiFactory.R(HandSettings.Wrist.x,HandSettings.Wrist.y,0,0));
            wrist=Wrist("Sakuya wrist behind watch");
            wrist.SetSiblingIndex(watch.GetSiblingIndex());
            frontWrist=Wrist("Sakuya fingertips in front of watch");
            UnityEngine.UI.Image Part(Transform layer,string name,Rect rect,Sprite sprite,Color color,float angle=0)
            {
                var center=rect.center-HandSettings.Wrist;
                var image=ui.Image(layer,name,rect,sprite,color);
                // Image を中心で回す。UiFactory の既定の左上 pivot では指の位置がずれる。
                image.rectTransform.pivot=Vector2.one*.5f;
                image.rectTransform.anchoredPosition=new Vector2(center.x,-center.y);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
                parts.Add((image,color));return image;
            }
            if(ui.HasArt(HandSettings.ArtName))
            {
                Part(wrist,HandSettings.ArtName,HandSettings.Bounds,ui.Sprite(HandSettings.ArtName),Color.white);
                return;
            }
            Rect Inset(Rect rect,float amount)
            {
                var center=rect.center; rect.size-=Vector2.one*(amount*2);rect.center=center;return rect;
            }
            void Layer(Transform layer,string name,Rect rect,Sprite sprite,Color color,float angle=0,bool shaded=true)
            {
                Part(layer,name+" outline",rect,sprite,HandSettings.Outline,angle);
                Part(layer,name+" shadow",Inset(rect,HandSettings.OutlinePixels),sprite,shaded?HandSettings.Shade:color,angle);
                if(!shaded) return;
                var light=Inset(rect,HandSettings.ShadowInset);
                light.height-=HandSettings.ShadowDrop;
                Part(layer,name,light,sprite,color,angle);
            }
            Sprite Capsule(string name,Vector2 size) => ui.Capsule(name,size,HandSettings.RasterSamples);
            Layer(wrist,"Black sleeve",HandSettings.Cuff,ui.Polygon("Sleeve silhouette",HandSettings.SleeveShape,HandSettings.RasterSamples),HandSettings.Sleeve,shaded:false);
            var frill=Capsule("Rounded cuff frill",HandSettings.FrillSize);
            for(int i=0;i<HandSettings.Frills;i++)
            {
                var center=HandSettings.FrillStart+HandSettings.FrillStep*i;
                Layer(wrist,"Cuff frill "+i,new Rect(center-HandSettings.FrillSize*.5f,HandSettings.FrillSize),frill,HandSettings.Frill,HandSettings.FrillAngle);
            }
            Layer(wrist,"Supporting palm",HandSettings.Palm,ui.Polygon("Rounded palm",HandSettings.PalmShape,HandSettings.RasterSamples),HandSettings.Glove);
            for(int i=0;i<HandSettings.Fingers.Length;i++)
            {
                var rect=HandSettings.Fingers[i];
                Layer(frontWrist,i==0?"Thumb":"Curled finger "+i,rect,Capsule("Rounded finger "+i,rect.size),HandSettings.Glove,HandSettings.FingerAngles[i]);
            }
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
            wrist.localRotation=frontWrist.localRotation=Quaternion.Euler(0,0,stopped?0:-rotation);
            wrist.anchoredPosition=frontWrist.anchoredPosition=new Vector2(HandSettings.Wrist.x,-HandSettings.Wrist.y+(stopped?0:(float)Math.Sin(now*Math.PI*2*HandSettings.BreathHz)*HandSettings.BreathPixels));
            foreach(var p in parts)
            {
                var c=p.color;
                if(stopped) { float gray=(float)(c.r*Config.Fx.GrayWeights[0]+c.g*Config.Fx.GrayWeights[1]+c.b*Config.Fx.GrayWeights[2]);c=new Color(gray*(float)Config.Fx.BlueTint[0],gray*(float)Config.Fx.BlueTint[1],gray*(float)Config.Fx.BlueTint[2],c.a); }
                p.image.color=c;
            }
        }
    }
}
