#nullable enable
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class TitleView
    {
        private readonly RectTransform root, top, bottom, left, right, fade;
        private readonly RawImage keyVisual;
        internal RectTransform Root => root;
        public TitleView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,Action start,Action calibrate)
        {
            root = RhythmVisualUi.Layer(parent,"Title");
            keyVisual = RhythmVisualUi.RawRect(root,"KeyVisual",art.KeyVisual,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            var gradient = RhythmMenuUi.Graphic<MenuGradientGraphic>(keyVisual.transform,"TopFade",new Rect());
            fade = gradient.rectTransform; gradient.TitleFade = true;
            top = RhythmMenuUi.Group(root,"Top"); bottom = RhythmMenuUi.Group(root,"Bottom");
            ui.Heading(top,"Title",RhythmUnityConfig.MenuTitleHeading,text.Get("title"),RhythmUnityConfig.MenuTitleSize,
                RhythmUnityConfig.MenuTitleGoldWidth,RhythmUnityConfig.MenuTitleRedWidth,RhythmUnityConfig.MenuTitleAngle,false,true,largeFont: false);
            ui.OutlinedLabel(top,"Subtitle",RhythmUnityConfig.MenuTitleSubtitle,text.Get("subtitle"),RhythmUnityConfig.MenuSubtitleSize,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuSubtitleStroke);
            left = RhythmMenuUi.Group(bottom,"Left"); right = RhythmMenuUi.Group(bottom,"Right");
            ui.Button(right,"Start",RhythmUnityConfig.MenuTitleStart,text.Get("start"),start,true,RhythmUnityConfig.MenuPrimaryTextSize,sound: MenuSound.None);
            ui.Button(left,"Calibration",RhythmUnityConfig.MenuTitleCalibration,text.Get("calibrationTitle"),calibrate,false,RhythmUnityConfig.MenuSmallTextSize,sound: MenuSound.None);
            ui.OutlinedLabel(bottom,"Disclaimer",RhythmUnityConfig.MenuDisclaimer,text.Get("disclaimer"),RhythmUnityConfig.MenuDisclaimerSize,RhythmUnityConfig.MenuCream,RhythmUnityConfig.MenuDisclaimerStroke,true);
        }
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            space.FitCover(keyVisual,(float)keyVisual.texture.width/keyVisual.texture.height);
            var imageSize = keyVisual.rectTransform.rect.size;
            fade.sizeDelta = new Vector2(imageSize.x,imageSize.y*RhythmUnityConfig.MenuTitleFadeEnd);
            RhythmMenuUi.Fit(space,top,true); RhythmMenuUi.Fit(space,bottom);
            var layout = space.MenuLayout;
            top.anchoredPosition += new Vector2((float)layout.LeftShift(RhythmUnityConfig.MenuTitleLeftEdge)*(float)layout.Scale+(float)layout.RightShift(RhythmUnityConfig.MenuTitleRightEdge)*(float)layout.Scale,0);
            left.anchoredPosition = new Vector2((float)layout.LeftShift(RhythmUnityConfig.MenuTitleCalibration.x),0);
            right.anchoredPosition = new Vector2((float)layout.RightShift(RhythmUnityConfig.MenuTitleStart.xMax),0);
        }
        public void Show(bool value) { root.gameObject.SetActive(value); if (value) root.SetAsLastSibling(); }
    }
}
