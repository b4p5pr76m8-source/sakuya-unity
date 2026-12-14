#nullable enable
using System;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class TitleView
    {
        private readonly RectTransform root;
        private readonly UnityEngine.UI.RawImage keyVisual;
        private readonly RectTransform dim, disclaimerBand;
        public TitleView(Transform parent, RhythmUiFactory ui, RhythmText text, RhythmArt art, Action start, Action calibrate)
        {
            root = RhythmVisualUi.Layer(parent,"Title");
            keyVisual = RhythmVisualUi.RawRect(root,"KeyVisual",art.KeyVisual,new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            var dimImage = ui.Image(root,"Dim",RhythmUnityConfig.TitleDimRect,new Color(0,0,0,RhythmUnityConfig.TitleDimAlpha)); dimImage.raycastTarget = true;
            dim = dimImage.rectTransform;
            var heading = ui.Text(root,"Title",RhythmUnityConfig.TitleHeadingRect,text.Get("title"),RhythmUnityConfig.TitleSize,RhythmUnityConfig.Cream);
            heading.outlineWidth = RhythmUnityConfig.JudgeOutline; heading.outlineColor = RhythmUnityConfig.Ink;
            ui.Text(root,"Subtitle",RhythmUnityConfig.TitleSubtitleRect,text.Get("subtitle"),RhythmUnityConfig.SubtitleSize,RhythmUnityConfig.Cream);
            ui.Button(root,"Start",RhythmUnityConfig.StartButtonRect,text.Get("start"),start);
            ui.Button(root,"Calibration",RhythmUnityConfig.CalibrationTitleButton,text.Get("calibrationTitle"),calibrate);
            disclaimerBand = ui.Image(root,"DisclaimerBand",RhythmUnityConfig.DisclaimerBandRect,new Color(0,0,0,RhythmUnityConfig.DisclaimerBandAlpha)).rectTransform;
            ui.Text(root,"Disclaimer",RhythmUnityConfig.DisclaimerRect,text.Get("disclaimer"),RhythmUnityConfig.CaptionSize,RhythmUnityConfig.White);
        }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitCover(keyVisual,(float)keyVisual.texture.width / keyVisual.texture.height);
            space.FitFullWidth(dim,RhythmUnityConfig.TitleDimRect);
            space.FitFullWidth(disclaimerBand,RhythmUnityConfig.DisclaimerBandRect);
        }
        public void Show(bool value) { root.gameObject.SetActive(value); if (value) root.SetAsLastSibling(); }
    }
}
