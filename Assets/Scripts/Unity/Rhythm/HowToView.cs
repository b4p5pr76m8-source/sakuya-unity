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
        private readonly RectTransform root, blocker;
        private readonly HowToPager pager = new HowToPager();
        private readonly TextMeshProUGUI heading, body, hint, nextLabel;
        private readonly UnityEngine.UI.Button prev;
        private readonly RawImage picture, finger;
        private readonly RhythmText text;
        private readonly Texture[] pictures, fingers;
        private static readonly string[] Headings = { "howToDish", "howToCirno", "howToWatch" };
        private static readonly string[] Bodies = { "howToDishBody", "howToCirnoBody", "howToWatchBody" };
        public HowToView(Transform parent, RhythmUiFactory ui, RhythmText text, RhythmArt art, Action close)
        {
            this.text = text;
            pictures = new Texture[] { art.FoodSalad, art.CirnoBlow, art.HowToWatch };
            fingers = new Texture[] { art.FingerTap, art.FingerHold, art.FingerTap };
            root = RhythmVisualUi.Layer(parent,"HowTo");
            var shade = ui.Image(root,"InputBlocker",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim);
            shade.raycastTarget = true; blocker = shade.rectTransform;
            var panel = ui.Panel(root,"Pages",RhythmUnityConfig.HowToPanel);
            heading = ui.Text(panel,"Heading",RhythmUnityConfig.HowToHeading,"",RhythmUnityConfig.HeadingSize);
            ui.Button(panel,"Close",RhythmUnityConfig.HowToClose,text.Get("closeSymbol"),close);
            picture = RhythmVisualUi.RawRect(panel,"Picture",pictures[0],RhythmUnityConfig.HowToPicture);
            finger = RhythmVisualUi.RawRect(panel,"Finger",fingers[0],RhythmUnityConfig.HowToFinger);
            body = ui.Text(panel,"Explanation",RhythmUnityConfig.HowToBody,"",RhythmUnityConfig.ValueSize);
            body.textWrappingMode = TextWrappingModes.Normal;
            hint = ui.Text(panel,"CalibrationHint",RhythmUnityConfig.HowToHint,text.Get("howToCalibrationHint"),RhythmUnityConfig.CaptionSize);
            hint.textWrappingMode = TextWrappingModes.Normal;
            prev = ui.Button(panel,"Previous",RhythmUnityConfig.HowToPrev,text.Get("previous"),() => { pager.Prev(); Present(); });
            var next = ui.Button(panel,"Next",RhythmUnityConfig.HowToNext,"",() =>
            {
                if (pager.IsLast) close(); else { pager.Next(); Present(); }
            });
            nextLabel = next.GetComponentInChildren<TextMeshProUGUI>();
            Hide();
        }
        public void Show() { pager.Reset(); Present(); root.gameObject.SetActive(true); root.SetAsLastSibling(); }
        public void Hide() { root.gameObject.SetActive(false); }
        public void Fit(RhythmScreenSpace space) { space.FitViewport(blocker); }
        private void Present()
        {
            heading.text = text.Get(Headings[pager.Page]); body.text = text.Get(Bodies[pager.Page]);
            FitPicture(picture,pictures[pager.Page],RhythmUnityConfig.HowToPicture);
            FitPicture(finger,fingers[pager.Page],RhythmUnityConfig.HowToFinger);
            hint.gameObject.SetActive(pager.IsLast); prev.interactable = !pager.IsFirst;
            nextLabel.text = text.Get(pager.IsLast ? "close" : "next");
        }
        private static void FitPicture(RawImage image, Texture texture, Rect bounds)
        {
            float height = Mathf.Min(bounds.height,bounds.width*texture.height/texture.width);
            float width = height*texture.width/texture.height;
            image.texture = texture;
            image.rectTransform.anchoredPosition = new Vector2(bounds.x+(bounds.width-width)/2,-bounds.y-(bounds.height-height)/2);
            image.rectTransform.sizeDelta = new Vector2(width,height);
        }
    }
}
