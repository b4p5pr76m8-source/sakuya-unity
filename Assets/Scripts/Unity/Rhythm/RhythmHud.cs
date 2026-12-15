#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmHud : MonoBehaviour
    {
        private RhythmUiFactory ui = null!;
        private RhythmText text = null!;
        private RectTransform root = null!;
        private TextMeshProUGUI score = null!, combo = null!;
        private RectTransform mood = null!, chargePanel = null!;
        private RhythmDisc[] dots = Array.Empty<RhythmDisc>();
        private UnityEngine.UI.Image chargeBorder = null!;
        private UnityEngine.UI.Image[] pinchEdges = null!;
        private RectTransform pinchSpeech = null!, pinchFrame = null!;
        private TextMeshProUGUI recovery = null!;
        private TextMeshProUGUI ready = null!;
        internal void Initialize(RectTransform root, RhythmUiFactory ui, RhythmText text)
        {
            this.root = root; this.ui = ui; this.text = text;
            var m = ui.Panel(root,"Mood",RhythmUnityConfig.MoodPanel);
            ui.Text(m,"Label",RhythmUnityConfig.PanelLabel,text.Get("mood"),RhythmUnityConfig.CaptionSize);
            mood = Bar(m,RhythmUnityConfig.MoodBar,RhythmUnityConfig.Mood);
            var f = ui.Panel(root,"Fever",RhythmUnityConfig.FeverPanel);
            ui.Text(f,"Label",RhythmUnityConfig.PanelLabel,text.Get("pocketWatch"),RhythmUnityConfig.CaptionSize);
            chargePanel = f;
            chargeBorder = f.Find("Border").GetComponent<UnityEngine.UI.Image>();
            ready = ui.Text(f,"Ready",RhythmUnityConfig.ChargeReadyRect,text.Get("chargeComplete"),RhythmUnityConfig.CaptionSize,RhythmUnityConfig.Gold);
            ready.outlineWidth = RhythmUnityConfig.JudgeOutline; ready.outlineColor = RhythmUnityConfig.Ink;
            ready.gameObject.SetActive(false);
            score = Value("Score","score",RhythmUnityConfig.ScorePanel);
            combo = Value("Combo","combo",RhythmUnityConfig.ComboPanel);
            pinchFrame = RhythmVisualUi.Layer(root,"PinchFrame");
            pinchEdges = new UnityEngine.UI.Image[4];
            float w = RhythmUnityConfig.ScreenSize.x, h = RhythmUnityConfig.ScreenSize.y, edge = RhythmUnityConfig.PinchEdgeWidth;
            Rect[] edges = { new Rect(0,0,w,edge), new Rect(0,h-edge,w,edge), new Rect(0,edge,edge,h-2*edge), new Rect(w-edge,edge,edge,h-2*edge) };
            for (int i = 0; i < edges.Length; i++) pinchEdges[i] = ui.Image(pinchFrame,"PinchEdge"+i,edges[i],Color.clear);
            pinchSpeech = RhythmVisualUi.Layer(root,"PinchSpeech");
            RhythmUiFactory.Rect(pinchSpeech,"Tail",RhythmUnityConfig.PinchTail).gameObject.AddComponent<EpisodeSpeechTail>().raycastTarget = false;
            var bubble = ui.Panel(pinchSpeech,"Bubble",RhythmUnityConfig.PinchSpeech);
            ui.Text(bubble,"Line",RhythmUnityConfig.PinchSpeechBody,text.Get("pinchCall"),RhythmUnityConfig.HeadingSize);
            pinchSpeech.gameObject.SetActive(false);
            recovery = ui.Text(root,"Recovery",RhythmUnityConfig.MoodRecoveryText,
                string.Format(text.Get("moodRecovery"),RhythmConfig.TimeStopMoodRecovery),RhythmUnityConfig.HeadingSize,RhythmUnityConfig.Gold);
            recovery.outlineWidth = RhythmUnityConfig.JudgeOutline; recovery.outlineColor = RhythmUnityConfig.Ink;
            recovery.gameObject.SetActive(false);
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
            if (dots.Length != session.ChargeCombo)
            {
                foreach (var dot in dots) Destroy(dot.gameObject);
                dots = new RhythmDisc[session.ChargeCombo];
                float width = RhythmUnityConfig.FeverPanel.width-2*RhythmUnityConfig.ChargeDotPadding;
                float radius = Mathf.Min(RhythmUnityConfig.ChargeDotRadius,width/session.ChargeCombo/2);
                for (int i = 0; i < dots.Length; i++)
                    dots[i] = RhythmVisualUi.Disc(chargePanel,"Charge"+i,
                        new Vector2(RhythmUnityConfig.ChargeDotPadding+width*(i+0.5f)/dots.Length,RhythmUnityConfig.ChargeDotY),radius,RhythmUnityConfig.BarBack);
            }
            bool full = session.HasTimeStopRight;
            bool flash = songTime >= session.LastChargeTime && songTime-session.LastChargeTime < RhythmUnityConfig.ChargeFlashSeconds;
            ready.gameObject.SetActive(songTime >= session.LastChargeTime && songTime-session.LastChargeTime < RhythmUnityConfig.ChargeMessageSeconds);
            float glow = RhythmUnityConfig.ChargeGlowMinimum+(1-RhythmUnityConfig.ChargeGlowMinimum)*(1+Mathf.Sin((float)beat*Mathf.PI*2/RhythmUnityConfig.ChargeGlowBeats))/2;
            float anticipation = (float)session.AnticipationProgress(songTime);
            float pulse = 1-Mathf.Repeat((float)beat,1);
            chargeBorder.color = full ? Color.Lerp(RhythmUnityConfig.Gold,Color.white,flash ? 1 : Mathf.Clamp01(glow+anticipation*pulse)) : RhythmUnityConfig.Ink;
            for (int i = 0; i < dots.Length; i++)
                dots[i].color = i < session.ChargeStreak ? (flash ? Color.white : RhythmUnityConfig.Gold) : RhythmUnityConfig.BarBack;
            pinchSpeech.gameObject.SetActive(songTime >= session.LastPinchTime && songTime-session.LastPinchTime < RhythmUnityConfig.PinchSpeechSeconds);
            recovery.text = string.Format(text.Get("moodRecovery"),session.LastRecoveryAmount);
            recovery.gameObject.SetActive(songTime >= session.LastRecoveryTime && songTime-session.LastRecoveryTime < RhythmUnityConfig.RecoveryMessageSeconds);
            var red = RhythmUnityConfig.PinchTint;
            red.a = session.IsPinch ? Mathf.Lerp(RhythmUnityConfig.PinchAlphaMin,RhythmUnityConfig.PinchAlphaMax,
                (1+Mathf.Sin((float)beat*Mathf.PI*2/RhythmUnityConfig.PinchPulseBeats))/2) : 0;
            foreach (var edge in pinchEdges) edge.color = red;
            score.text = session.Score.ToString(); combo.text = session.Combo.ToString();
            mood.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,RhythmUnityConfig.MoodBar.width*session.Mood/RhythmConfig.InitialMood);
        }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(pinchFrame);
            float w = pinchFrame.sizeDelta.x, h = pinchFrame.sizeDelta.y, edge = RhythmUnityConfig.PinchEdgeWidth;
            Rect[] edges = { new Rect(0,0,w,edge), new Rect(0,h-edge,w,edge), new Rect(0,edge,edge,h-2*edge), new Rect(w-edge,edge,edge,h-2*edge) };
            for (int i = 0; i < edges.Length; i++)
            {
                pinchEdges[i].rectTransform.anchoredPosition = new Vector2(edges[i].x,-edges[i].y);
                pinchEdges[i].rectTransform.sizeDelta = edges[i].size;
            }
        }

    }
}
