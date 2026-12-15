#nullable enable
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Shared hall, veil and clock. Foreground artwork belongs to each screen.
    internal sealed class RhythmMenuBackdrop
    {
        public RectTransform Design { get; }
        private readonly RawImage background;
        private readonly RectTransform veil;
        public RhythmMenuBackdrop(Transform root,RhythmMenuUi ui,RhythmText text,RhythmArt art)
        {
            background = RhythmVisualUi.RawRect(root,"Hall",art.HallBackground,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            background.color = new Color(RhythmUnityConfig.MenuRoomBrightness,RhythmUnityConfig.MenuRoomBrightness,RhythmUnityConfig.MenuRoomBrightness);
            veil = RhythmMenuUi.Graphic<MenuGradientGraphic>(root,"Veil",new Rect()).rectTransform;
            var design = RhythmMenuUi.Group(root,"Design");
            var dial = RhythmMenuUi.Graphic<MenuClockGraphic>(design,"ClockFace",RhythmUnityConfig.MenuDial).rectTransform;
            float dialScale = RhythmUnityConfig.MenuDial.width/RhythmUnityConfig.MenuDialUnits;
            for (int i = 0; i < RhythmUnityConfig.MenuDialHours; i++)
            {
                float a = i*Mathf.PI*2/RhythmUnityConfig.MenuDialHours;
                Vector2 center = RhythmUnityConfig.MenuDial.size/2 + new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*RhythmUnityConfig.MenuDialNumeralRadius*dialScale;
                float size = RhythmUnityConfig.MenuDialNumeralSize*dialScale;
                var label = ui.Label(dial,"Hour"+i,new Rect(center.x-size,center.y-size,size*2,size*2),text.Get("clockHour"+i),size,RhythmUnityConfig.MenuGold);
                var rt = label.rectTransform; rt.pivot = RhythmUnityConfig.Center;
                rt.anchoredPosition = new Vector2(center.x,-center.y); rt.localRotation = Quaternion.Euler(0,0,-i*360f/RhythmUnityConfig.MenuDialHours);
            }
            dial.pivot = RhythmUnityConfig.Center;
            dial.anchoredPosition += new Vector2(dial.sizeDelta.x/2,-dial.sizeDelta.y/2);
            dial.localRotation = Quaternion.Euler(0,0,RhythmUnityConfig.MenuDialAngle);
            Design = design;
        }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitCover(background,(float)background.texture.width/background.texture.height);
            float overflow = background.rectTransform.rect.height-space.Viewport.height;
            background.rectTransform.anchoredPosition -= new Vector2(0,overflow*(0.5f-RhythmUnityConfig.MenuRoomAlignmentY));
            space.FitViewport(veil);
            RhythmMenuUi.Fit(space,Design);
        }
    }
}
