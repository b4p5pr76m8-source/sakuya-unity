#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmHud : MonoBehaviour
    {
        private RhythmUiFactory ui = null!;
        private RhythmText text = null!;
        private RectTransform root = null!;
        private TextMeshProUGUI score = null!, combo = null!, offsetNumber = null!;
        private RectTransform mood = null!, fever = null!;
        private TextMeshProUGUI ready = null!;
        private GameObject? result;
        internal void Initialize(RectTransform root, RhythmUiFactory ui, RhythmText text)
        {
            this.root = root; this.ui = ui; this.text = text;
            var m = ui.Panel(root,"Mood",RhythmUnityConfig.MoodPanel);
            ui.Text(m,"Label",RhythmUnityConfig.PanelLabel,text.Get("mood"),RhythmUnityConfig.CaptionSize);
            mood = Bar(m,RhythmUnityConfig.MoodBar,RhythmUnityConfig.Mood);
            var f = ui.Panel(root,"Fever",RhythmUnityConfig.FeverPanel);
            ui.Text(f,"Label",RhythmUnityConfig.PanelLabel,text.Get("fever"),RhythmUnityConfig.CaptionSize);
            fever = Bar(f,RhythmUnityConfig.FeverBar,RhythmUnityConfig.Gold);
            ready = ui.Text(f,"Ready",RhythmUnityConfig.GaugeReadyRect,text.Get("feverReady"),RhythmUnityConfig.CaptionSize,RhythmUnityConfig.Gold);
            ready.outlineWidth = RhythmUnityConfig.JudgeOutline; ready.outlineColor = RhythmUnityConfig.Ink;
            ready.gameObject.SetActive(false);
            score = Value("Score","score",RhythmUnityConfig.ScorePanel);
            combo = Value("Combo","combo",RhythmUnityConfig.ComboPanel);
        }
        private RectTransform Bar(Transform parent, Rect rect, Color color)
        {
            var back = ui.Image(parent,"BarBack",rect,RhythmUnityConfig.BarBack,true);
            return ui.Image(back.transform,"Fill",new Rect(0,0,rect.width,rect.height),color,true).rectTransform;
        }
        private TextMeshProUGUI Value(string name, string key, Rect rect)
        {
            var p = ui.Panel(root,name,rect);
            // Each caption fits the narrower score/combo board.
            var label = RhythmUnityConfig.PanelLabel; label.width = rect.width-2*label.x;
            ui.Text(p,"Label",label,text.Get(key),RhythmUnityConfig.CaptionSize);
            var value = RhythmUnityConfig.PanelValue; value.width = label.width;
            return ui.Text(p,"Value",value,"",RhythmUnityConfig.ValueSize);
        }
        public void Present(RhythmSession session, double beat = 0, double songTime = 0)
        {
            bool full = session.FeverGauge == RhythmConfig.FeverGaugeMax;
            ready.gameObject.SetActive(full && !session.IsFrozen(songTime));
            float glow = RhythmUnityConfig.GaugeGlowMinimum+(1-RhythmUnityConfig.GaugeGlowMinimum)*(1+Mathf.Sin((float)beat*Mathf.PI*2/RhythmUnityConfig.GaugeGlowBeats))/2;
            fever.GetComponent<UnityEngine.UI.Image>().color = full ? Color.Lerp(RhythmUnityConfig.Gold,Color.white,glow) : RhythmUnityConfig.Gold;
            score.text = session.Score.ToString(); combo.text = session.Combo.ToString();
            mood.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,RhythmUnityConfig.MoodBar.width*session.Mood/RhythmConfig.InitialMood);
            fever.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,RhythmUnityConfig.FeverBar.width*session.FeverGauge/RhythmConfig.FeverGaugeMax);
        }
        public void HideResult() { if (result != null) Destroy(result); result = null; }
        public void ShowResult(RhythmSession s, int offset, Action<int> changeOffset, Action retry, Action selectNight, NightAchievement newlyEarned)
        {
            HideResult();
            var layer = RhythmUiFactory.Rect(root.parent,"Result",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize)); result = layer.gameObject;
            var dim = ui.Image(layer,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim); dim.raycastTarget = true;
            var panel = ui.Panel(layer,"ResultPanel",RhythmUnityConfig.ResultPanel);
            ui.Text(panel,"Title",RhythmUnityConfig.ResultTitle,text.Get(s.Failed ? "failed" : "result"),RhythmUnityConfig.HeadingSize);
            string rank = s.Failed ? text.Get("failed") : text.Get("rank"+s.FinalRank);
            string[] rows = { text.Stat("score",s.Score),text.Stat("perfect",s.PerfectCount),text.Stat("good",s.GoodCount),text.Stat("miss",s.MissCount),text.Stat("maxCombo",s.MaxCombo),text.Stat("rank",rank) };
            for (int i = 0; i < rows.Length; i++)
                ui.Text(panel,"Stat"+i,new Rect(RhythmUnityConfig.ResultPadding,RhythmUnityConfig.ResultRowY+i*RhythmUnityConfig.ResultRowStep,RhythmUnityConfig.ResultRowWidth,RhythmUnityConfig.ResultRowStep),rows[i],RhythmUnityConfig.ValueSize);
            if (newlyEarned != NightAchievement.None)
            {
                var achievementPanel = ui.Panel(layer,"NewAchievements",RhythmUnityConfig.ResultAchievementsPanel);
                int row = 0;
                foreach (var definition in RhythmAchievements.All)
                {
                    if ((newlyEarned & definition.Flag) == 0) continue;
                    var rect = RhythmUnityConfig.ResultAchievementCell;
                    rect.y += row++*RhythmUnityConfig.ResultAchievementStep;
                    var label = ui.Text(achievementPanel,"Achievement"+row,rect,
                        string.Format(text.Get("achievementNew"),text.Get(definition.TextKey)),RhythmUnityConfig.CaptionSize);
                    label.textWrappingMode = TextWrappingModes.Normal;
                }
            }
            ui.Text(panel,"OffsetLabel",RhythmUnityConfig.OffsetLabel,text.Get("offset"),RhythmUnityConfig.CaptionSize);
            offsetNumber = ui.Text(panel,"Offset",RhythmUnityConfig.OffsetNumber,"",RhythmUnityConfig.ValueSize); SetOffset(offset);
            ui.Button(panel,"Minus",RhythmUnityConfig.MinusButton,text.Get("minus"),() => changeOffset(-RhythmConfig.CalibrationStepMs));
            ui.Button(panel,"Plus",RhythmUnityConfig.PlusButton,text.Get("plus"),() => changeOffset(RhythmConfig.CalibrationStepMs));
            ui.Button(panel,"Retry",RhythmUnityConfig.ResultRetryRect,text.Get("retry"),retry);
            ui.Button(panel,"Title",RhythmUnityConfig.ResultTitleButtonRect,text.Get("selectNight"),selectNight);
        }
        public void SetOffset(int value) => offsetNumber.text = string.Format(text.Get("offsetValue"),value);
    }
}
