#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public sealed class ResultSpeechTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect;
            vh.AddVert(new Vector2(r.xMin,r.yMin),RhythmUnityConfig.MenuGold,Vector2.zero);
            vh.AddVert(new Vector2(r.center.x,r.yMax),RhythmUnityConfig.MenuGold,Vector2.zero);
            vh.AddVert(new Vector2(r.xMax,r.yMin),RhythmUnityConfig.MenuGold,Vector2.zero);
            vh.AddTriangle(0,1,2);
        }
    }
    internal sealed class ResultView
    {
        private readonly RectTransform root, left, remilia, speech, blocker, rankHeading, failedHeading, achievements;
        private readonly RhythmMenuBackdrop backdrop;
        private readonly RhythmText text;
        private readonly RhythmArt art;
        private readonly RhythmMenuUi ui;
        private readonly RawImage portrait, shadow;
        private readonly TextMeshProUGUI heading, score, offsetValue;
        private readonly TextMeshProUGUI[] stats, achievementLabels, reviewLines;
        private readonly UnityEngine.UI.Button[] buttons;
        private double openedAt;
        public ResultView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,Action<int> changeOffset,Action retry,Action selectNight)
        {
            this.text = text; this.art = art; this.ui = ui;
            root = RhythmVisualUi.Layer(parent,"Result");
            // Opaque viewport backing prevents both gameplay bleed-through and clicks behind the menu.
            var cover = ui.Fill(root,"BlockGameplay",new Rect(),RhythmUnityConfig.MenuRed);
            cover.raycastTarget = true; blocker = cover.rectTransform;
            backdrop = new RhythmMenuBackdrop(root,ui,text,art);
            var design = backdrop.Design;
            remilia = RhythmMenuUi.Group(design,"RemiliaEntrance");
            var shadowRect = RhythmUnityConfig.MenuResultRemilia; shadowRect.position += RhythmUnityConfig.MenuSakuyaShadow;
            shadow = RhythmVisualUi.RawRect(remilia,"Shadow",art.RemiliaBigHappy,shadowRect); shadow.color = RhythmUnityConfig.MenuSakuyaShadowColor;
            portrait = RhythmVisualUi.RawRect(remilia,"Remilia",art.RemiliaBigHappy,RhythmUnityConfig.MenuResultRemilia);
            left = RhythmMenuUi.Group(design,"Left");
            heading = Label(left,"Heading",RhythmUnityConfig.MenuResultHeading,"",RhythmUnityConfig.MenuResultHeadingSize,RhythmUnityConfig.MenuGold);
            rankHeading = ui.Heading(left,"Rank",RhythmUnityConfig.MenuResultRank,"",RhythmUnityConfig.MenuResultRankSize,
                RhythmUnityConfig.MenuResultGoldWidth,RhythmUnityConfig.MenuResultRedWidth,RhythmUnityConfig.MenuHeadingAngle);
            // Preserve the failure CSS's heading origin while keeping the smaller word inside it.
            failedHeading = RhythmUiFactory.Rect(left,"FailedHeading",RhythmUnityConfig.MenuResultFailedHeading);
            failedHeading.pivot = Vector2.zero; failedHeading.anchoredPosition += new Vector2(0,-failedHeading.sizeDelta.y);
            failedHeading.localRotation = Quaternion.Euler(0,0,RhythmUnityConfig.MenuHeadingAngle);
            ui.Heading(failedHeading,"Failed",RhythmUnityConfig.MenuResultFailedText,text.Get("failed"),RhythmUnityConfig.MenuResultFailedSize,
                RhythmUnityConfig.MenuResultFailedGoldWidth,RhythmUnityConfig.MenuResultFailedRedWidth,0,
                shadowSize: RhythmUnityConfig.MenuResultFailedShadowSize,shadowTopOffset: RhythmUnityConfig.MenuResultFailedShadowTop);
            Label(left,"ScoreCaption",RhythmUnityConfig.MenuResultScoreCaption,text.Get("score"),RhythmUnityConfig.MenuResultScoreCaptionSize,RhythmUnityConfig.MenuGold);
            score = Label(left,"Score",RhythmUnityConfig.MenuResultScore,"",RhythmUnityConfig.MenuResultScoreSize);
            stats = new TextMeshProUGUI[RhythmUnityConfig.MenuResultStats.Length];
            string[] keys = { "perfect","","maxCombo","","good","","miss","" };
            for (int i = 0; i < stats.Length; i++)
                stats[i] = Label(left,"Stat"+i,RhythmUnityConfig.MenuResultStats[i],text.Get(keys[i]),RhythmUnityConfig.MenuResultStatSize,
                    i%2 == 0 ? RhythmUnityConfig.MenuGold : RhythmUnityConfig.MenuCream,true);
            achievements = RhythmUiFactory.Rect(left,"NewAchievements",RhythmUnityConfig.MenuResultAchievements);
            ui.Fill(achievements,"Line",RhythmUnityConfig.MenuResultAchievementLine,RhythmUnityConfig.MenuMutedGold);
            Label(achievements,"Heading",RhythmUnityConfig.MenuResultAchievementHeading,text.Get("resultAchievements"),RhythmUnityConfig.MenuResultAchievementSize,RhythmUnityConfig.MenuGold,true);
            achievementLabels = new TextMeshProUGUI[RhythmUnityConfig.MenuResultAchievementCells.Length];
            for (int i = 0; i < achievementLabels.Length; i++)
                achievementLabels[i] = Label(achievements,"Achievement"+i,RhythmUnityConfig.MenuResultAchievementCells[i],"",RhythmUnityConfig.MenuResultAchievementSize,null,true);
            buttons = new UnityEngine.UI.Button[4];
            buttons[0] = ui.Button(left,"Retry",RhythmUnityConfig.MenuResultRetry,text.Get("retry"),() => Invoke(retry),true,RhythmUnityConfig.MenuPrimaryTextSize,accepts: () => AcceptsInput);
            buttons[1] = ui.Button(left,"SelectNight",RhythmUnityConfig.MenuResultSelect,text.Get("selectNight"),() => Invoke(selectNight),sound: MenuSound.None,accepts: () => AcceptsInput);
            var adjustment = ui.Box(left,"Adjustment",RhythmUnityConfig.MenuResultAdjustment,RhythmUnityConfig.MenuTileBack,RhythmUnityConfig.MenuMutedGold,RhythmUnityConfig.MenuBorder);
            buttons[2] = ui.Button(adjustment,"Minus",RhythmUnityConfig.MenuResultMinus,text.Get("minus"),() => Invoke(() => changeOffset(-RhythmConfig.CalibrationStepMs)),
                size: RhythmUnityConfig.MenuResultAdjustButtonSize,border: RhythmUnityConfig.MenuRed,fill: RhythmUnityConfig.MenuRed,accepts: () => AcceptsInput);
            buttons[3] = ui.Button(adjustment,"Plus",RhythmUnityConfig.MenuResultPlus,text.Get("plus"),() => Invoke(() => changeOffset(RhythmConfig.CalibrationStepMs)),
                size: RhythmUnityConfig.MenuResultAdjustButtonSize,border: RhythmUnityConfig.MenuRed,fill: RhythmUnityConfig.MenuRed,accepts: () => AcceptsInput);
            ui.Fill(adjustment,"MinusDivider",RhythmUnityConfig.MenuResultMinusDivider,RhythmUnityConfig.MenuMutedGold);
            ui.Fill(adjustment,"PlusDivider",RhythmUnityConfig.MenuResultPlusDivider,RhythmUnityConfig.MenuMutedGold);
            buttons[2].GetComponentInChildren<TextMeshProUGUI>().color = RhythmUnityConfig.MenuGold;
            buttons[3].GetComponentInChildren<TextMeshProUGUI>().color = RhythmUnityConfig.MenuGold;
            offsetValue = Label(adjustment,"Value",RhythmUnityConfig.MenuResultOffset,"",RhythmUnityConfig.MenuResultOffsetSize,null,true);
            offsetValue.alignment = TextAlignmentOptions.Center;
            speech = RhythmMenuUi.Group(design,"Review");
            RhythmMenuUi.Graphic<ResultSpeechTail>(speech,"Tail",RhythmUnityConfig.MenuResultTail);
            var bubble = ui.Box(speech,"Bubble",RhythmUnityConfig.MenuResultReview,RhythmUnityConfig.MenuCream,RhythmUnityConfig.MenuGold,RhythmUnityConfig.MenuPanelBorder);
            // Explicit line boxes reproduce CSS line-height:1.5 without TMP font-dependent leading.
            reviewLines = new TextMeshProUGUI[2];
            for (int i = 0; i < reviewLines.Length; i++)
            {
                var rect = RhythmUnityConfig.MenuResultReviewBody;
                rect.y += i*RhythmUnityConfig.MenuResultReviewLineHeight; rect.height = RhythmUnityConfig.MenuResultReviewLineHeight;
                reviewLines[i] = Label(bubble,"Line"+i,rect,"",RhythmUnityConfig.MenuResultReviewSize,RhythmUnityConfig.MenuInk);
            }
            Hide();
        }
        private TextMeshProUGUI Label(Transform parent,string name,Rect rect,string value,float size,Color? color = null,bool body = false)
        {
            var label = ui.Label(parent,name,rect,value,size,color,body,TextAlignmentOptions.Left);
            label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = size*RhythmUnityConfig.MenuResultMinFontRatio;
            label.overflowMode = TextOverflowModes.Truncate;
            return label;
        }
        private bool AcceptsInput => root.gameObject.activeSelf && RhythmResultPresentation.CanUseButtons(Time.realtimeSinceStartupAsDouble-openedAt);
        private void Invoke(Action action) { if (AcceptsInput) action(); }
        public void Show(RhythmSession session,NightDefinition night,int offset,NightAchievement newlyEarned)
        {
            heading.text = string.Format(text.Get("resultHeading"),text.Get(night.NumberKey));
            rankHeading.gameObject.SetActive(!session.Failed); failedHeading.gameObject.SetActive(session.Failed);
            foreach (var label in rankHeading.GetComponentsInChildren<TextMeshProUGUI>(true)) label.text = text.Get("rank"+session.FinalRank);
            Texture2D texture;
            switch (RhythmResultPresentation.Expression(session.FinalRank,session.Failed))
            {
                case ResultExpression.Happy: texture = art.RemiliaBigHappy; break;
                case ResultExpression.Pout: texture = art.RemiliaBigPout; break;
                default: texture = art.RemiliaBigNormal; break;
            }
            portrait.texture = shadow.texture = texture;
            score.text = session.Score.ToString();
            stats[1].text = session.PerfectCount.ToString(); stats[3].text = session.MaxCombo.ToString();
            stats[5].text = session.GoodCount.ToString(); stats[7].text = session.MissCount.ToString();
            int row = 0;
            foreach (var definition in RhythmAchievements.All)
                if ((newlyEarned & definition.Flag) != 0) achievementLabels[row++].text = string.Format(text.Get("resultAchievement"),text.Get(definition.TextKey));
            for (int i = row; i < achievementLabels.Length; i++) achievementLabels[i].text = string.Empty;
            achievements.gameObject.SetActive(row > 0);
            var lines = text.Get(session.Failed ? "reviewFailed" : "review"+session.FinalRank).Split('\n');
            for (int i = 0; i < reviewLines.Length; i++) reviewLines[i].text = i < lines.Length ? lines[i] : string.Empty;
            SetOffset(offset); openedAt = Time.realtimeSinceStartupAsDouble;
            root.gameObject.SetActive(true); root.SetAsLastSibling(); Present();
        }
        public void SetOffset(int value) => offsetValue.text = string.Format(text.Get("resultOffset"),value);
        public void Hide() => root.gameObject.SetActive(false);
        public void Fit(RhythmScreenSpace space)
        {
            if (!root.gameObject.activeSelf) return;
            space.FitViewport(blocker); backdrop.Fit(space);
            var layout = space.MenuLayout;
            left.anchoredPosition = new Vector2((float)layout.LeftShift(RhythmUnityConfig.MenuResultLeftEdge),0);
            speech.anchoredPosition = new Vector2((float)layout.RightShift(RhythmUnityConfig.MenuResultRightEdge),0);
        }
        public void Present()
        {
            if (!root.gameObject.activeSelf) return;
            foreach (var button in buttons) button.interactable = AcceptsInput;
            float t = Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(Time.realtimeSinceStartupAsDouble-openedAt)/RhythmUnityConfig.MenuEnterSeconds));
            remilia.anchoredPosition = new Vector2((1-t)*RhythmUnityConfig.MenuEnterRightTravel,0);
        }
    }
}
