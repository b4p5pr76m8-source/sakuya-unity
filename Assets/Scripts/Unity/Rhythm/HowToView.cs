#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class HowToView
    {
        private readonly RectTransform root, blocker, design;
        private readonly HowToPager pager = new HowToPager();
        private readonly TextMeshProUGUI heading, body, hint, nextLabel, dots;
        private readonly UnityEngine.UI.Button prev;
        private readonly CanvasGroup prevVisuals;
        private readonly RawImage picture, finger;
        private readonly RhythmText text;
        private readonly Texture[] pictures, fingers;
        private readonly GameObject outerRing, innerRing;
        private bool beforeSong;
        private static readonly string[] Headings = { "howToDish", "howToCirno", "howToWatch" };
        private static readonly string[] Bodies = { "howToDishBody", "howToCirnoBody", "howToWatchBody" };
        private static readonly string[] Dots = { "howToDots1", "howToDots2", "howToDots3" };
        public HowToView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,Action close)
        {
            this.text = text;
            pictures = new Texture[] { art.FoodSalad,art.CirnoBlow,art.HowToWatch };
            fingers = new Texture[] { art.FingerTap,art.FingerHold,art.FingerTap };
            root = RhythmVisualUi.Layer(parent,"HowTo");
            var shade = ui.Fill(root,"InputBlocker",new Rect(),RhythmUnityConfig.MenuModalDim);
            shade.raycastTarget = true; blocker = shade.rectTransform;
            design = RhythmMenuUi.Group(root,"Design");
            var panel = ui.Box(design,"Pages",RhythmUnityConfig.MenuHowToPanel,RhythmUnityConfig.MenuPanelRed,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuPanelBorder);
            heading = ui.Label(panel,"Heading",RhythmUnityConfig.MenuHowToHeading,"",RhythmUnityConfig.MenuHowToHeadingSize);
            ui.Button(panel,"Close",RhythmUnityConfig.MenuHowToClose,text.Get("closeSymbol"),close,false,RhythmUnityConfig.MenuSmallTextSize,sound: MenuSound.Back);
            outerRing = RhythmVisualUi.Disc(panel,"ApproachRing",RhythmUnityConfig.MenuHowToRingCenter,RhythmUnityConfig.MenuHowToOuterRadius,
                RhythmUnityConfig.MenuGold,null,RhythmUnityConfig.MenuHowToOuterWidth).gameObject;
            innerRing = RhythmVisualUi.Disc(panel,"TargetRing",RhythmUnityConfig.MenuHowToRingCenter,RhythmUnityConfig.MenuHowToInnerRadius,
                RhythmUnityConfig.MenuCream,null,RhythmUnityConfig.MenuHowToInnerWidth).gameObject;
            picture = RhythmVisualUi.RawRect(panel,"Picture",pictures[0],RhythmUnityConfig.MenuHowToPicture);
            finger = RhythmVisualUi.RawRect(panel,"Finger",fingers[0],RhythmUnityConfig.MenuHowToFinger);
            body = ui.Label(panel,"Explanation",RhythmUnityConfig.MenuHowToBody,"",RhythmUnityConfig.MenuHowToBodySize,null,true);
            body.textWrappingMode = TextWrappingModes.Normal;
            hint = ui.Label(panel,"CalibrationHint",RhythmUnityConfig.MenuHowToHint,text.Get("howToCalibrationHint"),RhythmUnityConfig.MenuHowToHintSize,null,true);
            hint.textWrappingMode = TextWrappingModes.Normal;
            prev = ui.Button(panel,"Previous",RhythmUnityConfig.MenuHowToPrev,text.Get("previous"),() => { pager.Prev(); Present(); });
            prevVisuals = prev.gameObject.AddComponent<CanvasGroup>();
            dots = ui.Label(panel,"PageDots",RhythmUnityConfig.MenuHowToDots,"",RhythmUnityConfig.MenuDotsSize,RhythmUnityConfig.MenuGold,true);
            var next = ui.Button(panel,"Next",RhythmUnityConfig.MenuHowToNext,"",() =>
            {
                if (pager.IsLast) close(); else { pager.Next(); Present(); }
            },true,RhythmUnityConfig.MenuPrimaryTextSize,soundKind: () => pager.IsLast ? (beforeSong ? MenuSound.Forward : MenuSound.Back) : MenuSound.Normal);
            nextLabel = next.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }
        public void Show(bool beforeSong)
        { this.beforeSong = beforeSong; pager.Reset(); Present(); root.gameObject.SetActive(true); root.SetAsLastSibling(); }
        public void Hide() => root.gameObject.SetActive(false);
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            space.FitViewport(blocker); RhythmMenuUi.Fit(space,design);
            var layout = space.MenuLayout;
            design.anchoredPosition += new Vector2((float)(layout.LeftShift(RhythmUnityConfig.MenuHowToPanel.x)+layout.RightShift(RhythmUnityConfig.MenuHowToPanel.xMax))*(float)layout.Scale,0);
        }
        private void Present()
        {
            heading.text = text.Get(Headings[pager.Page]); body.text = text.Get(Bodies[pager.Page]); dots.text = text.Get(Dots[pager.Page]);
            FitPicture(picture,pictures[pager.Page],pager.IsFirst ? RhythmUnityConfig.MenuHowToPicture : RhythmUnityConfig.MenuHowToLargePicture);
            FitPicture(finger,fingers[pager.Page],RhythmUnityConfig.MenuHowToFinger);
            outerRing.SetActive(pager.IsFirst); innerRing.SetActive(pager.IsFirst);
            hint.gameObject.SetActive(pager.IsLast); prev.interactable = !pager.IsFirst;
            prevVisuals.alpha = pager.IsFirst ? RhythmUnityConfig.MenuHowToDisabledAlpha : 1;
            Rect bounds = pager.IsLast ? RhythmUnityConfig.MenuHowToLongBody : RhythmUnityConfig.MenuHowToBody;
            body.rectTransform.anchoredPosition = new Vector2(bounds.x,-bounds.y); body.rectTransform.sizeDelta = bounds.size;
            body.fontSize = pager.IsLast ? RhythmUnityConfig.MenuHowToLongBodySize : RhythmUnityConfig.MenuHowToBodySize;
            nextLabel.text = text.Get(pager.IsLast ? (beforeSong ? "start" : "close") : "next");
        }
        private static void FitPicture(RawImage image,Texture texture,Rect bounds)
        {
            float height = Mathf.Min(bounds.height,bounds.width*texture.height/texture.width);
            float width = height*texture.width/texture.height;
            image.texture = texture;
            image.rectTransform.anchoredPosition = new Vector2(bounds.x+(bounds.width-width)/2,-bounds.y-(bounds.height-height)/2);
            image.rectTransform.sizeDelta = new Vector2(width,height);
        }
    }
}
