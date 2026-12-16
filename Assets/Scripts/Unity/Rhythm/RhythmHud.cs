#nullable enable
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmHud : MonoBehaviour
    {
        private RhythmArt art = null!;
        private RhythmText text = null!;
        private TextMeshProUGUI score = null!, recovery = null!;
        private TextMeshProUGUI[] combo = null!;
        private RectTransform comboRoot = null!, mood = null!, ready = null!;
        private UnityEngine.UI.Image moodImage = null!;
        private UnityEngine.UI.Image[] pinchEdges = null!;
        private RawImage face = null!;
        private RectTransform pinchSpeech = null!, pinchFrame = null!;
        private PocketWatchView watch = null!;
        private int lastScore = -1, lastCombo = -1, lastMood = -1, lastRecovery = -1;
        private bool lastPinch;
        internal void Initialize(RectTransform root,RhythmMenuUi ui,RhythmText text,RhythmArt art)
        {
            this.art = art; this.text = text;
            var panel = ui.Box(root,"Mood",RhythmUnityConfig.HudMood,RhythmUnityConfig.HudPanel,RhythmUnityConfig.MenuGold,RhythmUnityConfig.HudBorder);
            ui.Label(panel,"Label",RhythmUnityConfig.HudMoodLabel,text.Get("mood"),RhythmUnityConfig.HudCaptionSize,RhythmUnityConfig.MenuGold,alignment: TextAlignmentOptions.Left);
            var bar = ui.Box(panel,"Bar",RhythmUnityConfig.HudMoodBar,RhythmUnityConfig.HudBarBack,RhythmUnityConfig.MenuMutedGold,RhythmUnityConfig.HudBarBorder);
            moodImage = ui.Fill(bar,"Fill",RhythmUnityConfig.HudMoodFill,RhythmUnityConfig.MenuGold); mood = moodImage.rectTransform;
            var portrait = RhythmVisualUi.Disc(root,"Face",RhythmUnityConfig.HudFaceCenter,RhythmUnityConfig.HudFaceRadius,RhythmUnityConfig.MenuCream);
            portrait.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            float diameter = RhythmUnityConfig.HudFaceRadius*2;
            face = RhythmVisualUi.RawRect(portrait.transform,"Portrait",art.RemiliaFaceNormal,new Rect(0,0,diameter,diameter));
            RhythmVisualUi.Disc(root,"FaceBorder",RhythmUnityConfig.HudFaceCenter,RhythmUnityConfig.HudFaceRadius,RhythmUnityConfig.MenuGold,width: RhythmUnityConfig.HudFaceBorder);
            panel = ui.Box(root,"Score",RhythmUnityConfig.HudScore,RhythmUnityConfig.HudPanel,RhythmUnityConfig.MenuGold,RhythmUnityConfig.HudBorder);
            ui.Label(panel,"Label",RhythmUnityConfig.HudScoreLabel,text.Get("score"),RhythmUnityConfig.HudCaptionSize,RhythmUnityConfig.MenuGold,alignment: TextAlignmentOptions.Left);
            score = ui.Label(panel,"Value",RhythmUnityConfig.HudScoreValue,"",RhythmUnityConfig.HudScoreSize,alignment: TextAlignmentOptions.Left);
            comboRoot = RhythmVisualUi.Layer(root,"Combo");
            var value = ui.Heading(comboRoot,"Value",RhythmUnityConfig.HudComboValue,"",RhythmUnityConfig.HudComboSize,RhythmUnityConfig.HudGoldStroke,RhythmUnityConfig.HudRedStroke,0,shadowOffset: RhythmUnityConfig.HudHeadingShadow);
            combo = value.GetComponentsInChildren<TextMeshProUGUI>();
            string digits = text.Get("hudDigits");
            WarmNumber(score,digits);
            foreach (var label in combo)
            {
                label.alignment = TextAlignmentOptions.TopRight;
                WarmNumber(label,digits);
            }
            ui.Heading(comboRoot,"Label",RhythmUnityConfig.HudComboLabel,text.Get("combo"),RhythmUnityConfig.HudComboLabelSize,RhythmUnityConfig.HudSmallGoldStroke,RhythmUnityConfig.HudSmallRedStroke,0,largeFont: false,shadowOffset: RhythmUnityConfig.HudHeadingShadow);
            watch = new PocketWatchView(root,art);
            ready = ui.Heading(root,"Ready",RhythmUnityConfig.HudReady,text.Get("chargeComplete"),RhythmUnityConfig.HudReadySize,RhythmUnityConfig.HudSmallGoldStroke,RhythmUnityConfig.HudSmallRedStroke,0,largeFont: false,shadowOffset: RhythmUnityConfig.HudHeadingShadow);
            pinchFrame = RhythmVisualUi.Layer(root,"PinchFrame");
            pinchEdges = new UnityEngine.UI.Image[4];
            for (int i = 0; i < pinchEdges.Length; i++) pinchEdges[i] = ui.Fill(pinchFrame,"PinchEdge"+i,new Rect(),Color.clear);
            pinchSpeech = RhythmVisualUi.Layer(root,"PinchSpeech");
            RhythmMenuUi.Graphic<HudSpeechTail>(pinchSpeech,"Tail",RhythmUnityConfig.PinchTail);
            var bubble = ui.Box(pinchSpeech,"Bubble",RhythmUnityConfig.PinchSpeech,RhythmUnityConfig.MenuCream,RhythmUnityConfig.MenuGold,RhythmUnityConfig.HudBorder);
            ui.Label(bubble,"Line",RhythmUnityConfig.PinchSpeechBody,text.Get("pinchCall"),RhythmUnityConfig.HeadingSize,RhythmUnityConfig.MenuInk);
            // Tail is drawn last to hide the shared gold edge where it joins the bubble.
            pinchSpeech.GetChild(0).SetAsLastSibling();
            recovery = ui.Label(root,"Recovery",RhythmUnityConfig.HudRecovery,"",RhythmUnityConfig.HudReadySize,RhythmUnityConfig.MenuGold,alignment: TextAlignmentOptions.Right);
            Reset();
        }
        internal static void WarmNumber(TextMeshProUGUI label,string digits)
        {
            label.text = digits; label.ForceMeshUpdate(true);
            label.text = "";
        }
        public void Reset()
        {
            lastScore = lastCombo = lastMood = lastRecovery = -1;
            watch.Reset(); ready.gameObject.SetActive(false); comboRoot.gameObject.SetActive(false);
            pinchSpeech.gameObject.SetActive(false); recovery.gameObject.SetActive(false);
        }
        public void Present(RhythmSession session,double beat = 0,double songTime = 0,RemiliaSeatPose seat = RemiliaSeatPose.Normal)
        {
            watch.Present(session,beat,songTime);
            var pending = session.PendingTimeStop;
            bool flying = pending != null && beat >= pending.TargetBeat-RhythmConfig.HalfBeat;
            flying |= session.KungFu != null && songTime >= session.KungFu.WatchPopTime && !session.KungFu.IsPressed;
            watch.Visible(!flying);
            ready.gameObject.SetActive(session.Night.UsesComboCharge && session.HasTimeStopRight && songTime >= session.LastChargeTime &&
                songTime-session.LastChargeTime < RhythmUnityConfig.ChargeMessageSeconds);
            pinchSpeech.gameObject.SetActive(songTime >= session.LastPinchTime && songTime-session.LastPinchTime < RhythmUnityConfig.PinchSpeechSeconds);
            if (lastRecovery != session.LastRecoveryAmount)
            {
                lastRecovery = session.LastRecoveryAmount;
                recovery.text = string.Format(text.Get("moodRecovery"),lastRecovery);
            }
            recovery.gameObject.SetActive(songTime >= session.LastRecoveryTime && songTime-session.LastRecoveryTime < RhythmUnityConfig.RecoveryMessageSeconds);
            var red = RhythmUnityConfig.PinchTint;
            red.a = session.IsPinch ? Mathf.Lerp(RhythmUnityConfig.PinchAlphaMin,RhythmUnityConfig.PinchAlphaMax,
                (1+Mathf.Sin((float)beat*Mathf.PI*2/RhythmUnityConfig.PinchPulseBeats))/2) : 0;
            foreach (var edge in pinchEdges) edge.color = red;
            if (lastScore != session.Score) { lastScore = session.Score; score.text = lastScore.ToString(); }
            if (lastCombo != session.Combo)
            {
                lastCombo = session.Combo; comboRoot.gameObject.SetActive(lastCombo > 0);
                string value = lastCombo.ToString();
                foreach (var label in combo) label.text = value;
            }
            if (lastMood != session.Mood || lastPinch != session.IsPinch)
            {
                lastMood = session.Mood; lastPinch = session.IsPinch;
                mood.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,RhythmUnityConfig.HudMoodFill.width*lastMood/RhythmConfig.InitialMood);
                moodImage.color = lastPinch ? RhythmUnityConfig.HudPinchBar : RhythmUnityConfig.MenuGold;
            }
            var expression = RemiliaHudPresentation.Face(session.Mood,session.IsPinch,seat);
            var texture = expression == RemiliaHudFace.Pout ? art.RemiliaFacePout : expression == RemiliaHudFace.Happy ? art.RemiliaFaceHappy : art.RemiliaFaceNormal;
            if (face.texture != texture) face.texture = texture;
        }
        public void Fit(RhythmScreenSpace space)
        {
            space.FitViewport(pinchFrame);
            float w = pinchFrame.sizeDelta.x, h = pinchFrame.sizeDelta.y, edge = RhythmUnityConfig.PinchEdgeWidth;
            FitEdge(pinchEdges[0].rectTransform,0,0,w,edge);
            FitEdge(pinchEdges[1].rectTransform,0,h-edge,w,edge);
            FitEdge(pinchEdges[2].rectTransform,0,edge,edge,h-2*edge);
            FitEdge(pinchEdges[3].rectTransform,w-edge,edge,edge,h-2*edge);
        }
        private static void FitEdge(RectTransform rt,float x,float y,float width,float height)
        { rt.anchoredPosition = new Vector2(x,-y); rt.sizeDelta = new Vector2(width,height); }
    }
    public sealed class HudSpeechTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect;
            Triangle(vh,new Vector2(r.xMin,r.center.y),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin),RhythmUnityConfig.MenuGold);
            float inset = RhythmUnityConfig.HudBorder;
            Triangle(vh,new Vector2(r.xMin+inset*2,r.center.y),new Vector2(r.xMax,r.yMax-inset),new Vector2(r.xMax,r.yMin+inset),RhythmUnityConfig.MenuCream);
        }
        private static void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero); vh.AddTriangle(n,n+1,n+2);
        }
    }
}
