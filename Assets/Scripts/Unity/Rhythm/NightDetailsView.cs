#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class NightDetailsView
    {
        private readonly RectTransform root, dim;
        private readonly CanvasGroup controls;
        private readonly TextMeshProUGUI title, synopsis;
        private readonly TextMeshProUGUI[] achievements;
        private readonly RhythmText text;
        public NightDetailsView(Transform parent, RhythmUiFactory ui, RhythmText text, RhythmArt art,
            Action back, Action start, Action howTo)
        {
            this.text = text;
            root = RhythmVisualUi.Layer(parent,"NightDetails");
            controls = root.gameObject.AddComponent<CanvasGroup>();
            var shade = ui.Image(root,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim);
            shade.raycastTarget = true; dim = shade.rectTransform;
            RhythmVisualUi.RawRect(root,"Sakuya",art.SakuyaStand,RhythmUnityConfig.NightDetailsSakuya);
            title = ui.Text(root,"Heading",RhythmUnityConfig.NightDetailsTitle,"",RhythmUnityConfig.HeadingSize,RhythmUnityConfig.Cream);
            title.fontStyle = FontStyles.Bold;
            title.outlineWidth = RhythmUnityConfig.JudgeOutline; title.outlineColor = RhythmUnityConfig.Ink;
            var tail = RhythmUiFactory.Rect(root,"SpeechTail",RhythmUnityConfig.NightDetailsTail);
            // Mirror the left-pointing tail so its point faces Sakuya on the right.
            tail.pivot = RhythmUnityConfig.Center;
            tail.anchoredPosition += new Vector2(tail.sizeDelta.x/2,-tail.sizeDelta.y/2);
            tail.localScale = new Vector3(-1,1,1);
            tail.gameObject.AddComponent<EpisodeSpeechTail>().raycastTarget = false;
            var bubble = ui.Panel(root,"Synopsis",RhythmUnityConfig.NightDetailsSpeech);
            synopsis = ui.Text(bubble,"Body",RhythmUnityConfig.NightDetailsBody,"",RhythmUnityConfig.ValueSize);
            synopsis.textWrappingMode = TextWrappingModes.Normal;
            synopsis.alignment = TextAlignmentOptions.MidlineLeft;
            ui.Text(root,"ClearCondition",RhythmUnityConfig.NightClearCondition,text.Get("nightClearCondition"),RhythmUnityConfig.ValueSize,RhythmUnityConfig.Cream);
            var panel = ui.Panel(root,"Achievements",RhythmUnityConfig.NightAchievementsPanel);
            float border = RhythmUnityConfig.PanelBorder;
            var bounds = RhythmUnityConfig.NightAchievementsPanel;
            ui.Image(panel,"DarkBacking",new Rect(border,border,bounds.width-2*border,bounds.height-2*border),RhythmUnityConfig.Ink,true);
            ui.Text(panel,"Heading",RhythmUnityConfig.NightAchievementsTitle,text.Get("achievements"),RhythmUnityConfig.ValueSize,RhythmUnityConfig.Gold);
            achievements = new TextMeshProUGUI[RhythmAchievements.All.Count];
            for (int i = 0; i < achievements.Length; i++)
            {
                var rect = RhythmUnityConfig.NightAchievementCell;
                rect.x += i%RhythmUnityConfig.NightAchievementColumns*RhythmUnityConfig.NightAchievementColumnStep;
                rect.y += i/RhythmUnityConfig.NightAchievementColumns*RhythmUnityConfig.NightAchievementRowStep;
                achievements[i] = ui.Text(panel,"Achievement"+i,rect,"",RhythmUnityConfig.CaptionSize);
            }
            ui.Button(root,"Back",RhythmUnityConfig.NightBackButton,text.Get("nightBack"),back);
            ui.Button(root,"Start",RhythmUnityConfig.NightStartButton,text.Get("nightStart"),start);
            ui.Button(root,"HowTo",RhythmUnityConfig.NightHelpButton,text.Get("howTo"),howTo);
            Hide();
        }
        public void Show(NightDefinition night)
        {
            // Reload on every visit, including after a result has saved new achievements.
            NightAchievement saved = NightAchievementStore.Load(night.Id);
            title.text = string.Format(text.Get("nightHeading"),text.Get(night.NumberKey),text.Get(night.TitleKey));
            synopsis.text = text.Get(night.SynopsisKey);
            for (int i = 0; i < achievements.Length; i++)
            {
                var definition = RhythmAchievements.All[i]; bool earned = (saved & definition.Flag) != 0;
                achievements[i].text = string.Format(text.Get(earned ? "achievementEarned" : "achievementUnearned"),text.Get(definition.TextKey));
                achievements[i].color = earned ? RhythmUnityConfig.Cream : RhythmUnityConfig.UnearnedAchievement;
            }
            SetHowToOpen(false); root.gameObject.SetActive(true); root.SetAsLastSibling();
        }
        public void Hide() => root.gameObject.SetActive(false);
        public void SetHowToOpen(bool value) { controls.interactable = controls.blocksRaycasts = !value; }
        public void Fit(RhythmScreenSpace space) => space.FitViewport(dim);
    }
}
