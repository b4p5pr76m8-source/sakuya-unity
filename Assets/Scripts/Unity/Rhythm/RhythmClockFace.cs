#nullable enable
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal static class RhythmClockFace
    {
        public static RectTransform Create(Transform parent,RhythmMenuUi ui,RhythmText text,Rect bounds,float angle = 0,float faceAlpha = 1)
        {
            var graphic = RhythmMenuUi.Graphic<MenuClockGraphic>(parent,"ClockFace",bounds);
            graphic.FaceAlpha = faceAlpha;
            var dial = graphic.rectTransform;
            float scale = bounds.width/RhythmUnityConfig.MenuDialUnits;
            for (int i = 0; i < RhythmUnityConfig.MenuDialHours; i++)
            {
                float a = i*Mathf.PI*2/RhythmUnityConfig.MenuDialHours;
                Vector2 center = bounds.size/2+new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*RhythmUnityConfig.MenuDialNumeralRadius*scale;
                float size = RhythmUnityConfig.MenuDialNumeralSize*scale;
                var label = ui.Label(dial,"Hour"+i,new Rect(center.x-size,center.y-size,size*2,size*2),text.Get("clockHour"+i),size,RhythmUnityConfig.MenuGold);
                var rt = label.rectTransform; rt.pivot = RhythmUnityConfig.Center;
                rt.anchoredPosition = new Vector2(center.x,-center.y); rt.localRotation = Quaternion.Euler(0,0,-i*360f/RhythmUnityConfig.MenuDialHours);
            }
            dial.pivot = RhythmUnityConfig.Center;
            dial.anchoredPosition += new Vector2(bounds.width/2,-bounds.height/2);
            dial.localRotation = Quaternion.Euler(0,0,angle);
            return dial;
        }
    }
}
