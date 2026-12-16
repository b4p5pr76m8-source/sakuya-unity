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
        private readonly RhythmDisc[] dust = new RhythmDisc[RhythmUnityConfig.DustCount];
        private readonly RectTransform portrait, band;
        private readonly RectTransform nowPrompt = null!;
        private readonly PocketWatchView flyingWatch = null!;
        private readonly RawImage[] trail = new RawImage[RhythmUnityConfig.FlyingTrailCount];
        private readonly RectTransform stage;
        private readonly WatchRaysGraphic burstRays = null!;
        private readonly RhythmDisc burstFlash = null!;
        private ChartData chart;
        public void UseChart(ChartData value) { Clear(); chart = value; }
        private readonly RhythmDisc ripple;
        private int previousCount;
        private double start;
        private float strength;
        public FeverView(Transform roomRoot, RhythmArt art, ChartData chart)
        {
            this.chart = chart; stage = (RectTransform)roomRoot;
            RoomMaterial = new Material(art.FrozenShader);
            RoomMaterial.SetColor("_FrozenTint",RhythmUnityConfig.FrozenTint);
            Shader.SetGlobalColor(RhythmUnityConfig.FrozenAmberColor,RhythmUnityConfig.FrozenAmber);
            Shader.SetGlobalColor(RhythmUnityConfig.FrozenMidColor,RhythmUnityConfig.FrozenMid);
            Shader.SetGlobalColor(RhythmUnityConfig.FrozenCreamColor,RhythmUnityConfig.FrozenCream);
            var layer = RhythmVisualUi.Layer(roomRoot,"FrozenWorld");
            overlay = layer.gameObject.AddComponent<CanvasGroup>(); overlay.blocksRaycasts = false;
            // A local seed keeps retries identical and never touches Unity's global random state.
            uint seed = (uint)RhythmUnityConfig.Seed;
            for (int i = 0; i < RhythmUnityConfig.DustCount; i++)
            {
                float x = Next(ref seed)*RhythmUnityConfig.ScreenSize.x, y = Next(ref seed)*RhythmUnityConfig.ScreenSize.y;
                float r = Mathf.Lerp(RhythmUnityConfig.DustRadiusMin,RhythmUnityConfig.DustRadiusMax,Next(ref seed));
                var color = Color.white; color.a = RhythmUnityConfig.DustAlpha;
                dust[i] = RhythmVisualUi.Disc(layer,"Dust"+i,new Vector2(x,y),r,color);
            }
            ripple = RhythmVisualUi.Disc(layer,"WatchRipple",new Vector2((float)RhythmConfig.WatchX,(float)RhythmConfig.WatchY),1,Color.white,null,RhythmUnityConfig.RippleWidth);
            // The layer is moved below notes after all room graphics have been constructed.
            Clear();
            portrait = band = null!; cutin = null!;
        }
        private static float Next(ref uint seed) { seed = unchecked(seed*1664525u+1013904223u); return (seed >> 8)/(float)16777216; }
        // Cut-in is created after HUD, independently of the frozen-world layer.
        public FeverView(Transform roomRoot, Transform cutinRoot, RhythmUiFactory ui, RhythmMenuUi menuUi, RhythmText text, RhythmArt art, ChartData chart)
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
            for (int i = 0; i < trail.Length; i++)
            {
                trail[i] = RhythmVisualUi.Raw(cutinRoot,"WatchTrail"+i,art.HudWatchGlow);
                trail[i].color = RhythmUnityConfig.WatchGlowColor;
            }
            float burstSize = RhythmUnityConfig.StopBurstRayMajor*2;
            var center = RhythmUnityConfig.FlyingWatchCenter;
            burstRays = RhythmMenuUi.Graphic<WatchRaysGraphic>(cutinRoot,"StopBurstRays",
                new Rect(center.x-burstSize/2,center.y-burstSize/2,burstSize,burstSize));
            burstRays.ConfigureBurst();
            burstFlash = RhythmVisualUi.Disc(cutinRoot,"StopBurstFlash",center,RhythmUnityConfig.StopBurstFlashRadius,Color.white);
            flyingWatch = new PocketWatchView(cutinRoot,art);
            nowPrompt = menuUi.Heading(cutinRoot,"Now",RhythmUnityConfig.NowTextRect,text.Get("timeStopNow"),
                RhythmUnityConfig.NowTextSize,RhythmUnityConfig.NowGoldStroke,RhythmUnityConfig.NowRedStroke,0,clampDilate: true);
            nowPrompt.gameObject.SetActive(false);
            flyingWatch.Visible(false);
        }
        public void PlaceOverlayBefore(Transform notes)
        {
            int index = notes.GetSiblingIndex();
            if (overlay.transform.GetSiblingIndex() < index) index--;
            overlay.transform.SetSiblingIndex(index);
        }
        public void Clear()
        {
            strength = 0; previousCount = 0; start = double.NegativeInfinity;
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenGold,0); Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,0); overlay.alpha = 0;
            if (cutin != null) cutin.alpha = 0;
            if (burstRays != null) burstRays.gameObject.SetActive(false);
            if (burstFlash != null) burstFlash.gameObject.SetActive(false);
            if (nowPrompt != null) nowPrompt.gameObject.SetActive(false);
            if (flyingWatch != null) { flyingWatch.Reset(); flyingWatch.Visible(false); }
            foreach (var image in trail) if (image != null) image.gameObject.SetActive(false);
        }
        public void Present(RhythmSession session, double time)
        {
            double currentBeat = BeatMath.SecondsToBeat(chart,time);
            var pending = session.PendingTimeStop;
            var kungFu = session.KungFu;
            bool kungFuWatch = kungFu != null && !session.Failed && time >= kungFu.WatchPopTime && !kungFu.IsPressed;
            double flightBeat = kungFuWatch ? kungFu!.Beat : pending?.TargetBeat ?? 0;
            bool flying = kungFuWatch || (pending != null && currentBeat >= flightBeat-RhythmConfig.HalfBeat);
            nowPrompt.gameObject.SetActive(session.IsNowWindow(time) || (kungFu != null && kungFu.IsNowWindow(time)));
            if (session.TimeStopCount != previousCount) start = session.LastTimeStopTime;
            previousCount = session.TimeStopCount;
            bool towerStop = session.TimeStops.Count > 0 && session.TimeStops[session.TimeStops.Count-1].Tower != null;
            bool kungFuBurst = kungFu != null && time >= kungFu.PressTime;
            if (kungFuBurst) { start = kungFu!.PressTime; towerStop = false; }
            bool burst = !towerStop && time >= start && time-start < RhythmUnityConfig.WatchBurstSeconds;
            float burstAlpha = burst ? 1-Mathf.Clamp01((float)(time-start)/RhythmUnityConfig.WatchBurstSeconds) : 0;
            burstRays.gameObject.SetActive(burst); burstFlash.gameObject.SetActive(burst);
            var rayColor = RhythmUnityConfig.WatchRayColor; rayColor.a = burstAlpha;
            burstRays.Tint(rayColor);
            RhythmVisualUi.Alpha(burstFlash,burstAlpha*RhythmUnityConfig.StopBurstFlashAlpha);
            flyingWatch.Alpha(flying ? 1 : burstAlpha);
            flyingWatch.Present(session,currentBeat,time);
            flyingWatch.Visible(flying || burst);
            if (flying || burst)
            {
                float progress = flying ? Mathf.Clamp01((float)((currentBeat-flightBeat+RhythmConfig.HalfBeat)/RhythmConfig.HalfBeat)) : 1;
                var c = Flight(progress);
                float scale = Mathf.Lerp(1,RhythmUnityConfig.FlyingWatchScale,progress);
                if (flying) scale *= 1+(float)Motion.Pulse(currentBeat%1)*RhythmUnityConfig.NowPulseScale*progress;
                flyingWatch.SetFlight(c,scale,true);
            }
            for (int i = 0; i < trail.Length; i++)
            {
                var image = trail[i]; image.gameObject.SetActive(flying || burst);
                if (!flying && !burst) continue;
                float p = (i+1f)/(trail.Length+1);
                var c = flying ? Flight(p*Mathf.Clamp01((float)((currentBeat-flightBeat+RhythmConfig.HalfBeat)/RhythmConfig.HalfBeat))) : RhythmUnityConfig.FlyingWatchCenter;
                float alpha = flying ? p*RhythmUnityConfig.FlyingTrailAlpha : 1-Mathf.Clamp01((float)(time-start)/RhythmUnityConfig.WatchBurstSeconds);
                float size = RhythmUnityConfig.HudWatchArt.width*(burst ? RhythmUnityConfig.WatchBurstScale : p);
                RhythmVisualUi.Place(image,(Texture)image.texture,c.x,c.y,size,burst ? alpha/trail.Length : alpha);
                image.rectTransform.pivot = RhythmUnityConfig.WatchArtPivot;
            }
            var active = session.ActiveFeverAt(time);
            var latest = session.TimeStops.Count > 0 ? session.TimeStops[session.TimeStops.Count-1] : null;
            strength = active != null ? 1 : latest == null ? 0 :
                1-Mathf.Clamp01((float)(time-latest.EndTime)/RhythmUnityConfig.FrozenReturnSeconds);
            bool golden = (active ?? latest)?.IsFinale == true && strength > 0;
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenGold,golden ? 1 : 0);
            var dustColor = golden ? RhythmUnityConfig.FinaleKnifeGold : Color.white;
            dustColor.a = RhythmUnityConfig.DustAlpha;
            for (int i = 0; i < dust.Length; i++) dust[i].color = dustColor;
            float spread = Mathf.Clamp01((float)(time-start)/RhythmUnityConfig.FrozenSpreadSeconds);
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,strength);
            // Screen pixels preserve circles on both the extended phone and tablet viewport.
            Vector2 origin = towerStop ? MeilingTowerView.FreezeFocus(session.TimeStops[session.TimeStops.Count-1].Tower!) : RhythmUnityConfig.FlyingWatchCenter;
            var center = RectTransformUtility.WorldToScreenPoint(null,stage.TransformPoint(
                new Vector3(origin.x,-origin.y,0)));
            Shader.SetGlobalVector(RhythmUnityConfig.FrozenCenter,new Vector4(center.x,center.y,0,0));
            float farX = Mathf.Max(center.x,Screen.width-center.x), farY = Mathf.Max(center.y,Screen.height-center.y);
            Shader.SetGlobalFloat(RhythmUnityConfig.FrozenRadius,spread*Mathf.Sqrt(farX*farX+farY*farY));
            overlay.alpha = FrozenAmount;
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
            ripple.rectTransform.anchoredPosition = new Vector2(origin.x-radius,-origin.y+radius);
            RhythmVisualUi.Alpha(ripple,1-wave);
        }
        private static Vector2 Flight(float progress)
        {
            var a = RhythmUnityConfig.HudWatchCenter; var b = RhythmUnityConfig.FlyingWatchCenter;
            var p = Motion.Arc((a.x,a.y),(b.x,b.y),progress,RhythmUnityConfig.WatchTravelArc);
            return new Vector2((float)p.x,(float)p.y);
        }
        public void Dispose() { Shader.SetGlobalFloat(RhythmUnityConfig.FrozenGold,0); Shader.SetGlobalFloat(RhythmUnityConfig.FrozenStrength,0); UnityEngine.Object.Destroy(RoomMaterial); }
    }
}
