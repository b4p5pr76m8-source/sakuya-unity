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
            RhythmClockFace.Create(design,ui,text,RhythmUnityConfig.MenuDial,RhythmUnityConfig.MenuDialAngle);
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
