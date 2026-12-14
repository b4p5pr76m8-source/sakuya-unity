#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class PauseView
    {
        private readonly RectTransform root, button, modal, dim, menu;
        private readonly TextMeshProUGUI number;
        private readonly RhythmText text;
        private Rect buttonBounds;
        public PauseView(Transform parent, RhythmUiFactory ui, RhythmText text, Action pause,
            Action resume, Action retry, Action selectNight)
        {
            this.text = text;
            root = RhythmVisualUi.Layer(parent,"Pause");
            var control = ui.Button(root,"PauseButton",RhythmUnityConfig.PauseButton,text.Get("pauseSymbol"),pause);
            var label = control.GetComponentInChildren<TextMeshProUGUI>();
            // The bundled Japanese fonts do not contain the pause symbol. Draw its two
            // strokes as UI geometry when the localized symbol has no font glyph.
            if (label.text.Length == 1 && label.text[0] == RhythmUnityConfig.PauseSymbolCodePoint &&
                !label.font.HasCharacters(label.text,out uint[] _,true,true))
            {
                label.gameObject.SetActive(false);
                ui.Image(control.transform,"PauseLeft",RhythmUnityConfig.PauseLeftStroke,RhythmUnityConfig.Ink);
                ui.Image(control.transform,"PauseRight",RhythmUnityConfig.PauseRightStroke,RhythmUnityConfig.Ink);
            }
            button = (RectTransform)control.transform.parent;
            modal = RhythmVisualUi.Layer(root,"PauseModal");
            var shade = ui.Image(modal,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim);
            shade.raycastTarget = true; dim = shade.rectTransform;
            menu = ui.Panel(modal,"Menu",RhythmUnityConfig.PausePanel);
            ui.Button(menu,"Continue",RhythmUnityConfig.PauseContinue,text.Get("pauseContinue"),resume);
            ui.Button(menu,"Retry",RhythmUnityConfig.PauseRetry,text.Get("pauseRetry"),retry);
            ui.Button(menu,"SelectNight",RhythmUnityConfig.PauseSelectNight,text.Get("pauseSelectNight"),selectNight);
            number = ui.Text(modal,"Countdown",RhythmUnityConfig.PauseNumber,"",RhythmUnityConfig.PauseNumberSize,RhythmUnityConfig.Cream);
            number.outlineWidth = RhythmUnityConfig.JudgeOutline; number.outlineColor = RhythmUnityConfig.Ink;
            Hide();
        }
        public void Hide() => root.gameObject.SetActive(false);
        public void Present(bool songActive, PauseCountdown countdown)
        {
            root.gameObject.SetActive(songActive);
            button.gameObject.SetActive(!countdown.IsPaused);
            modal.gameObject.SetActive(countdown.IsPaused);
            menu.gameObject.SetActive(!countdown.IsCountingDown);
            dim.gameObject.SetActive(!countdown.IsCountingDown);
            number.gameObject.SetActive(countdown.IsCountingDown);
            if (countdown.IsCountingDown) number.text = text.Get("pauseCount"+countdown.Number);
            if (countdown.IsPaused) root.SetAsLastSibling();
        }
        public bool BlocksInput(float x, float y) => root.gameObject.activeSelf &&
            (modal.gameObject.activeSelf || buttonBounds.Contains(new Vector2(x,y)));
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(dim);
            // Keep the button below the existing HUD and inside both the logical stage and the safe area.
            Vector2 safeTopRight = space.ToLogical(new Vector2(Screen.safeArea.xMax,Screen.safeArea.yMax));
            buttonBounds = RhythmUnityConfig.PauseButton;
            buttonBounds.x = Mathf.Min(buttonBounds.x,safeTopRight.x-RhythmUnityConfig.PauseSafeMargin-buttonBounds.width);
            buttonBounds.y = Mathf.Max(buttonBounds.y,safeTopRight.y+RhythmUnityConfig.PauseSafeMargin);
            button.anchoredPosition = new Vector2(buttonBounds.x,-buttonBounds.y);
        }
    }
}
