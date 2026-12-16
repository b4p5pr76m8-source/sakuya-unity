#nullable enable
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class FinaleCelebrationView
    {
        private readonly FinaleLightGraphic light;
        private readonly FinaleConfettiGraphic confetti;
        private readonly RectTransform title, bonus;
        private readonly TextMeshProUGUI[] bonusLayers;
        private readonly string bonusFormat;
        private int displayedBonus = -1;
        public FinaleCelebrationView(Transform parent,RhythmMenuUi ui,RhythmText text)
        {
            light = RhythmMenuUi.Graphic<FinaleLightGraphic>(parent,"ChandelierLight",RhythmUnityConfig.CelebrationLightRect);
            light.color = RhythmUnityConfig.CelebrationLightColor;
            confetti = RhythmMenuUi.Graphic<FinaleConfettiGraphic>(parent,"FinaleConfetti",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            title = ui.Heading(parent,"FinaleTitle",RhythmUnityConfig.FinaleTitleRect,text.Get("finaleTitle"),RhythmUnityConfig.FinaleTitleSize,
                RhythmUnityConfig.FinaleGoldStroke,RhythmUnityConfig.FinaleRedStroke,0,clampDilate: true,maxDilate: RhythmUnityConfig.FinaleMaxDilate);
            bonus = ui.Heading(parent,"FinaleBonus",RhythmUnityConfig.FinaleBonusRect,"",RhythmUnityConfig.FinaleBonusSize,
                RhythmUnityConfig.FinaleBonusGoldStroke,RhythmUnityConfig.FinaleBonusRedStroke,0,clampDilate: true,maxDilate: RhythmUnityConfig.FinaleMaxDilate);
            bonusLayers = bonus.GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var label in bonusLayers) label.alignment = TextAlignmentOptions.Top;
            bonusFormat = text.Get("finaleBonus");
            Clear();
        }
        public void PlaceAround(Transform feast)
        {
            light.transform.SetSiblingIndex(feast.GetSiblingIndex());
            confetti.transform.SetAsLastSibling(); title.SetAsLastSibling(); bonus.SetAsLastSibling();
        }
        public void BringTextToFront() { title.SetAsLastSibling(); bonus.SetAsLastSibling(); }
        public void Clear()
        {
            light.gameObject.SetActive(false); confetti.gameObject.SetActive(false);
            title.gameObject.SetActive(false); bonus.gameObject.SetActive(false); displayedBonus = -1;
        }
        // Headings are pivoted at their bottom left.
        private static void Arrange(RectTransform rt,Rect home,Vector2? center)
        {
            float scale = center.HasValue ? RhythmUnityConfig.KungFuTitleScale : 1;
            rt.localScale = Vector3.one*scale;
            rt.anchoredPosition = center.HasValue ? new Vector2(center.Value.x-home.width*scale/2,-center.Value.y-home.height*scale/2) :
                new Vector2(home.x,-home.y-home.height);
        }
        public void PlaceBelow(Transform stage) => stage.SetSiblingIndex(confetti.transform.GetSiblingIndex());
        public void Present(RhythmSession session,double time,RhythmScreenSpace space)
        {
            FeastPlates? feast = null;
            for (int i = session.TimeStops.Count-1; i >= 0; i--)
                if (session.TimeStops[i].IsFinale) { feast = session.TimeStops[i].Feast; break; }
            var kungFu = session.KungFu != null && session.KungFu.Climaxed ? session.KungFu : null;
            double start = kungFu?.ClimaxTime ?? feast?.ResumeTime ?? 0, end = kungFu?.SongEndTime ?? feast?.SongEndTime ?? 0;
            double messageStart = kungFu?.ClimaxTime ?? feast?.ArrivalTime ?? 0, messageEnd = kungFu?.TitleEndTime ?? feast?.MessageEndTime ?? 0;
            int points = kungFu?.Bonus ?? session.FinaleBonus;
            bool visible = !session.Failed && !session.Finished && (feast != null || kungFu != null) && time >= start && time < end;
            light.gameObject.SetActive(visible); confetti.gameObject.SetActive(visible);
            bool message = visible && time >= messageStart && time < messageEnd;
            title.gameObject.SetActive(message); bonus.gameObject.SetActive(message);
            if (!visible) return;
            // Beside Meiling's pose, never over her face.
            Arrange(title,RhythmUnityConfig.FinaleTitleRect,kungFu != null ? RhythmUnityConfig.KungFuTitleCenter : (Vector2?)null);
            Arrange(bonus,RhythmUnityConfig.FinaleBonusRect,kungFu != null ? RhythmUnityConfig.KungFuBonusCenter : (Vector2?)null);
            confetti.Present(session.Seed,time-start,space.Viewport);
            if (message && displayedBonus != points)
            {
                displayedBonus = points;
                string value = string.Format(bonusFormat,displayedBonus);
                foreach (var label in bonusLayers) label.text = value;
            }
        }
    }
    public sealed class FinaleLightGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect;
            vh.AddVert(r.center,color,Vector2.zero);
            // Shared concentric rings approximate (1-r)^2 instead of a linear fan.
            for (int ring = 1; ring <= RhythmUnityConfig.CelebrationLightRings; ring++)
            {
                float radius = (float)ring/RhythmUnityConfig.CelebrationLightRings;
                var tint = color; tint.a *= (1-radius)*(1-radius);
                for (int segment = 0; segment < RhythmUnityConfig.CelebrationSegments; segment++)
                {
                    float angle = segment*Mathf.PI*2/RhythmUnityConfig.CelebrationSegments;
                    vh.AddVert(r.center+new Vector2(Mathf.Cos(angle)*r.width/2,Mathf.Sin(angle)*r.height/2)*radius,tint,Vector2.zero);
                    int current = 1+(ring-1)*RhythmUnityConfig.CelebrationSegments+segment;
                    int next = 1+(ring-1)*RhythmUnityConfig.CelebrationSegments+(segment+1)%RhythmUnityConfig.CelebrationSegments;
                    if (ring == 1) vh.AddTriangle(0,current,next);
                    else
                    {
                        int inner = current-RhythmUnityConfig.CelebrationSegments;
                        int innerNext = next-RhythmUnityConfig.CelebrationSegments;
                        vh.AddTriangle(inner,current,next); vh.AddTriangle(inner,next,innerNext);
                    }
                }
            }
        }
    }
    public sealed class FinaleConfettiGraphic : MaskableGraphic
    {
        private int seed;
        private double elapsed;
        private Rect viewport;
        internal void Present(int seed,double elapsed,Rect viewport)
        { this.seed = seed; this.elapsed = elapsed; this.viewport = viewport; SetVerticesDirty(); }
        private static bool Near(Vector2 p,Vector2 center,Vector2 radius)
        { var d = p-center; return d.x*d.x/(radius.x*radius.x)+d.y*d.y/(radius.y*radius.y) < 1; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < RhythmConfig.ConfettiCount; i++)
            {
                var p = FinaleConfetti.At(i,seed,elapsed,viewport.x,viewport.y,viewport.width,viewport.height);
                if (!p.Visible) continue;
                var tint = RhythmUnityConfig.ConfettiColors[p.ColorIndex];
                var point = new Vector2((float)p.X,(float)p.Y);
                if (Near(point,RhythmUnityConfig.ConfettiFaceGuard,RhythmUnityConfig.ConfettiFaceRadius) ||
                    Near(point,RhythmUnityConfig.ConfettiServeGuard,RhythmUnityConfig.ConfettiServeRadius)) tint.a = RhythmUnityConfig.ConfettiFaceAlpha;
                float angle = (float)p.AngleDegrees*Mathf.Deg2Rad;
                float w = (RhythmUnityConfig.ConfettiWidth+i%RhythmUnityConfig.ConfettiSizeVariants*RhythmUnityConfig.ConfettiWidthStep)/2;
                float h = (RhythmUnityConfig.ConfettiHeight+i%RhythmUnityConfig.ConfettiSizeVariants*RhythmUnityConfig.ConfettiHeightStep)/2;
                Vector2 x = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*w;
                Vector2 y = new Vector2(-Mathf.Sin(angle),Mathf.Cos(angle))*h;
                point.y = -point.y;
                int n = vh.currentVertCount;
                vh.AddVert(point-x-y,tint,Vector2.zero); vh.AddVert(point-x+y,tint,Vector2.zero);
                vh.AddVert(point+x+y,tint,Vector2.zero); vh.AddVert(point+x-y,tint,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
        }
    }
}
