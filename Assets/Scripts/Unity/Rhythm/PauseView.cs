#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class PauseView
    {
        private readonly RectTransform root, button, modal, dim, menu, count;
        private readonly TextMeshProUGUI[] numbers;
        private readonly string[] countText;
        private int previousNumber = -1;
        private Rect buttonBounds;
        private readonly CanvasGroup buttonGroup;
        private bool gameplayInteractive = true;
        public PauseView(Transform parent,RhythmMenuUi ui,RhythmText text,Action pause,
            Action resume,Action retry,Action selectNight)
        {
            root = RhythmVisualUi.Layer(parent,"Pause");
            var control = ui.Button(root,"PauseButton",RhythmUnityConfig.PauseButton,"",pause,
                fill: RhythmUnityConfig.HudPanel,borderWidth: RhythmUnityConfig.HudBorder,sound: MenuSound.Normal);
            ui.Fill(control.transform,"PauseLeft",RhythmUnityConfig.PauseLeftStroke,RhythmUnityConfig.MenuGold);
            ui.Fill(control.transform,"PauseRight",RhythmUnityConfig.PauseRightStroke,RhythmUnityConfig.MenuGold);
            button = (RectTransform)control.transform.parent;
            buttonGroup = button.gameObject.AddComponent<CanvasGroup>();
            modal = RhythmVisualUi.Layer(root,"PauseModal");
            var shade = ui.Fill(modal,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.MenuModalDim);
            shade.raycastTarget = true; dim = shade.rectTransform;
            menu = RhythmVisualUi.Layer(modal,"Menu");
            RhythmClockFace.Create(menu,ui,text,RhythmUnityConfig.PauseDial,RhythmUnityConfig.MenuDialAngle);
            ui.Heading(menu,"Heading",RhythmUnityConfig.PauseHeading,text.Get("pauseHeading"),RhythmUnityConfig.PauseHeadingSize,
                RhythmUnityConfig.HudGoldStroke,RhythmUnityConfig.HudRedStroke,0,largeFont: false,shadowOffset: RhythmUnityConfig.HudHeadingShadow);
            ui.Button(menu,"Continue",RhythmUnityConfig.PauseContinue,text.Get("pauseContinue"),resume,true,RhythmUnityConfig.PausePrimaryTextSize,drop: RhythmUnityConfig.HudButtonDrop,sound: MenuSound.Normal);
            ui.Button(menu,"Retry",RhythmUnityConfig.PauseRetry,text.Get("pauseRetry"),retry,size: RhythmUnityConfig.PauseButtonTextSize,borderWidth: RhythmUnityConfig.HudBorder,sound: MenuSound.Forward);
            ui.Button(menu,"SelectNight",RhythmUnityConfig.PauseSelectNight,text.Get("pauseSelectNight"),selectNight,size: RhythmUnityConfig.PauseButtonTextSize,borderWidth: RhythmUnityConfig.HudBorder,sound: MenuSound.None);
            count = RhythmVisualUi.Layer(modal,"Count");
            RhythmClockFace.Create(count,ui,text,RhythmUnityConfig.PauseCountDial,faceAlpha: RhythmUnityConfig.PauseCountdownFaceAlpha);
            var heading = ui.Heading(count,"Countdown",RhythmUnityConfig.PauseNumber,"",RhythmUnityConfig.PauseNumberSize,
                RhythmUnityConfig.HudGoldStroke,RhythmUnityConfig.HudRedStroke,0,shadowOffset: RhythmUnityConfig.HudHeadingShadow);
            numbers = heading.GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var number in numbers)
            {
                number.alignment = TextAlignmentOptions.Top;
                RhythmHud.WarmNumber(number,text.Get("hudDigits"));
            }
            countText = new string[RhythmConfig.ResumeCountdownCount+1];
            for (int i = 1; i < countText.Length; i++) countText[i] = text.Get("pauseCount"+i);
            Hide();
        }
        public void SetGameplayAlpha(float alpha,bool interactive)
        {
            buttonGroup.alpha = alpha; buttonGroup.interactable = interactive;
            buttonGroup.blocksRaycasts = interactive; gameplayInteractive = interactive;
        }
        public void Hide() => root.gameObject.SetActive(false);
        public void Present(bool songActive,PauseCountdown countdown)
        {
            root.gameObject.SetActive(songActive);
            button.gameObject.SetActive(!countdown.IsPaused);
            modal.gameObject.SetActive(countdown.IsPaused);
            menu.gameObject.SetActive(!countdown.IsCountingDown);
            dim.gameObject.SetActive(!countdown.IsCountingDown);
            count.gameObject.SetActive(countdown.IsCountingDown);
            if (countdown.IsCountingDown && previousNumber != countdown.Number)
            {
                previousNumber = countdown.Number;
                foreach (var number in numbers) number.text = countText[previousNumber];
            }
            if (countdown.IsPaused) root.SetAsLastSibling();
        }
        public bool BlocksInput(float x,float y) => root.gameObject.activeSelf &&
            (modal.gameObject.activeSelf || gameplayInteractive && buttonBounds.Contains(new Vector2(x,y)));
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(dim);
            Vector2 safeTopRight = space.ToLogical(new Vector2(Screen.safeArea.xMax,Screen.safeArea.yMax));
            buttonBounds = RhythmUnityConfig.PauseButton;
            buttonBounds.x = Mathf.Min(buttonBounds.x,safeTopRight.x-RhythmUnityConfig.PauseSafeMargin-buttonBounds.width);
            buttonBounds.y = Mathf.Max(buttonBounds.y,safeTopRight.y+RhythmUnityConfig.PauseSafeMargin);
            button.anchoredPosition = new Vector2(buttonBounds.x,-buttonBounds.y);
        }
    }
}
