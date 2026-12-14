#nullable enable
using System;
using Sakuya.Rhythm;
using Motion = Sakuya.Rhythm.Motion;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class FeverView : IDisposable
    {
        public Material RoomMaterial { get; }
        public float FrozenAmount => Mathf.SmoothStep(0,1,strength);
        private readonly CanvasGroup overlay, cutin;
        private readonly RectTransform portrait, band;
        private readonly RectTransform nowPrompt = null!;
        private readonly ChartData chart;
        private readonly RhythmDisc ripple;
        private int previousCount;
        private double start, lastTime;
        private float strength;
        public FeverView(Transform roomRoot, RhythmArt art, ChartData chart)
        {
            this.chart = chart;
            RoomMaterial = new Material(art.FrozenShader);
            RoomMaterial.SetColor("_FrozenTint",RhythmUnityConfig.FrozenTint);
            var layer = RhythmVisualUi.Layer(roomRoot,"FrozenWorld");
            overlay = layer.gameObject.AddComponent<CanvasGroup>(); overlay.blocksRaycasts = false;
            // A local seed keeps retries identical and never touches Unity's global random state.
            uint seed = (uint)RhythmUnityConfig.Seed;
            for (int i = 0; i < RhythmUnityConfig.DustCount; i++)
            {
                float x = Next(ref seed)*RhythmUnityConfig.ScreenSize.x, y = Next(ref seed)*RhythmUnityConfig.ScreenSize.y;
                float r = Mathf.Lerp(RhythmUnityConfig.DustRadiusMin,RhythmUnityConfig.DustRadiusMax,Next(ref seed));
                var color = Color.white; color.a = RhythmUnityConfig.DustAlpha;
                RhythmVisualUi.Disc(layer,"Dust"+i,new Vector2(x,y),r,color);
            }
            ripple = RhythmVisualUi.Disc(layer,"WatchRipple",new Vector2((float)RhythmConfig.WatchX,(float)RhythmConfig.WatchY),1,Color.white,null,RhythmUnityConfig.RippleWidth);
            // The layer is moved below notes after all room graphics have been constructed.
            Clear();
            portrait = band = null!; cutin = null!;
        }
        private static float Next(ref uint seed) { seed = unchecked(seed*1664525u+1013904223u); return (seed >> 8)/(float)16777216; }
        // Cut-in is created after HUD, independently of the frozen-world layer.
        public FeverView(Transform roomRoot, Transform cutinRoot, RhythmUiFactory ui, RhythmText text, RhythmArt art, ChartData chart)
            : this(roomRoot,art,chart)
        {
            var layer = RhythmVisualUi.Layer(cutinRoot,"FeverCutin");
            cutin = layer.gameObject.AddComponent<CanvasGroup>(); cutin.blocksRaycasts = false;
            var strip = RhythmVisualUi.Raw(layer,"Band",art.Band); band = strip.rectTransform;
            band.pivot = RhythmUnityConfig.TopLeft; band.sizeDelta = RhythmUnityConfig.CutinBandRect.size;
            var image = RhythmVisualUi.Raw(layer,"SakuyaCutin",art.Cutin); portrait = image.rectTransform;
            portrait.pivot = RhythmUnityConfig.TopLeft;
            // Fit the portrait without distorting the source illustration.
            portrait.sizeDelta = new Vector2(RhythmUnityConfig.CutinPortraitRect.height*art.Cutin.width/art.Cutin.height,RhythmUnityConfig.CutinPortraitRect.height);
            var label = ui.Text(layer,"TimeStop",RhythmUnityConfig.CutinTextRect,text.Get("timeStop"),RhythmUnityConfig.CutinTitleSize,RhythmUnityConfig.White);
            label.outlineWidth = RhythmUnityConfig.JudgeOutline; label.outlineColor = RhythmUnityConfig.Ink;
            cutin.alpha = 0;
            nowPrompt = RhythmUiFactory.Rect(cutinRoot,"NowPrompt",RhythmUnityConfig.NowPromptRect);
            nowPrompt.pivot = RhythmUnityConfig.Center;
            nowPrompt.anchoredPosition = RhythmUnityConfig.NowPromptCenter;
            var group = nowPrompt.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            var watch = RhythmVisualUi.RawRect(nowPrompt,"Watch",art.HowToWatch,RhythmUnityConfig.NowWatchRect);
            watch.raycastTarget = false;
            var now = ui.Text(nowPrompt,"Now",RhythmUnityConfig.NowTextRect,text.Get("timeStopNow"),RhythmUnityConfig.CutinTitleSize,RhythmUnityConfig.Gold);
            now.outlineWidth = RhythmUnityConfig.JudgeOutline; now.outlineColor = RhythmUnityConfig.Ink;
            nowPrompt.gameObject.SetActive(false);
        }
        public void PlaceOverlayBefore(Transform notes)
        {
            int index = notes.GetSiblingIndex();
            if (overlay.transform.GetSiblingIndex() < index) index--;
            overlay.transform.SetSiblingIndex(index);
        }
        public void Clear()
        {
            strength = 0; previousCount = 0; lastTime = 0; start = double.NegativeInfinity;
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,0); overlay.alpha = 0;
            if (cutin != null) cutin.alpha = 0;
            if (nowPrompt != null) nowPrompt.gameObject.SetActive(false);
        }
        public void Present(RhythmSession session, double time)
        {
            nowPrompt.gameObject.SetActive(session.IsNowWindow(time));
            float pulse = (float)Motion.Pulse(BeatMath.SecondsToBeat(chart,time) % 1);
            nowPrompt.localScale = Vector3.one * (1 + pulse * RhythmUnityConfig.NowPulseScale);
            if (session.TimeStopCount != previousCount) start = session.LastTimeStopTime;
            previousCount = session.TimeStopCount;
            float delta = (float)Math.Max(0,time-lastTime); lastTime = time;
            strength = Mathf.MoveTowards(strength,session.IsFrozen(time) || session.IsCutIn(time) ? 1 : 0,delta/RhythmUnityConfig.FrozenFadeSeconds);
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,Mathf.SmoothStep(0,1,strength));
            overlay.alpha = Mathf.SmoothStep(0,1,strength);
            float elapsed = (float)(time-start);
            float beat = (float)(session.CutInEndTime-session.LastTimeStopTime);
            cutin.alpha = session.IsCutIn(time) ? 1 : 0;
            if (cutin.alpha > 0)
            {
                float progress = Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/(beat*RhythmUnityConfig.CutinSlideFraction)));
                band.anchoredPosition = new Vector2(RhythmUnityConfig.CutinBandRect.x-(1-progress)*RhythmUnityConfig.CutinTravel,-RhythmUnityConfig.CutinBandRect.y);
                portrait.anchoredPosition = new Vector2(RhythmUnityConfig.CutinPortraitRect.x+(1-progress)*RhythmUnityConfig.CutinTravel,-RhythmUnityConfig.CutinPortraitRect.y);
            }
            float wave = Mathf.Clamp01(elapsed/RhythmUnityConfig.RippleSeconds);
            float radius = Mathf.Lerp((float)RhythmConfig.WatchTargetRadius,RhythmUnityConfig.RippleRadius,wave);
            ripple.rectTransform.sizeDelta = Vector2.one*radius*2;
            ripple.rectTransform.anchoredPosition = new Vector2((float)RhythmConfig.WatchX-radius,-(float)RhythmConfig.WatchY+radius);
            RhythmVisualUi.Alpha(ripple,1-wave);
        }
        public void Dispose() { Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,0); UnityEngine.Object.Destroy(RoomMaterial); }
    }
}
