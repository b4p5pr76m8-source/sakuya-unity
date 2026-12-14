#nullable enable
using System;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Runtime-only geometry, using the same stencil-capable UI base as the existing rings.
    public sealed class EpisodeSpeechTail : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            Triangle(vh,new Vector2(r.xMin,r.center.y),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin),RhythmUnityConfig.Ink);
            float inset = RhythmUnityConfig.PanelBorder*2;
            Triangle(vh,new Vector2(r.xMin+inset,r.center.y),new Vector2(r.xMax,r.yMax-inset),new Vector2(r.xMax,r.yMin+inset),RhythmUnityConfig.Cream);
        }
        private static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a,color,Vector2.zero); vh.AddVert(b,color,Vector2.zero); vh.AddVert(c,color,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);
        }
    }
    internal sealed class EpisodeCardView
    {
        private readonly RectTransform root, dim, sakuya;
        private readonly RectTransform[] signs;
        private readonly CanvasGroup controls;
        private readonly RawImage[] plaques;
        private float enteredAt;
        public EpisodeCardView(Transform parent, RhythmUiFactory ui, RhythmText text, RhythmArt art,
            Action howTo, Action<NightDefinition> select, Action toTitle)
        {
            root = RhythmVisualUi.Layer(parent,"NightSelection");
            var shade = ui.Image(root,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim);
            shade.raycastTarget = true; dim = shade.rectTransform;
            controls = root.gameObject.AddComponent<CanvasGroup>();
            sakuya = RhythmVisualUi.RawRect(root,"Sakuya",art.SakuyaStand,RhythmUnityConfig.EpisodeSakuyaRect).rectTransform;
            RhythmVisualUi.RawRect(root,"ChapterPlaque",art.PlaqueTag,RhythmUnityConfig.ChapterPlaqueRect);
            Heading(ui,root,text.Get("chapter1"),RhythmUnityConfig.ChapterLabelRect,RhythmUnityConfig.SubtitleSize);
            signs = new RectTransform[NightCatalog.All.Count]; plaques = new RawImage[signs.Length];
            for (int i = 0; i < signs.Length; i++)
            {
                NightDefinition night = NightCatalog.All[i];
                var rect = RhythmUnityConfig.NightSignRect; rect.y += i*RhythmUnityConfig.NightSignStep;
                var sign = RhythmUiFactory.Rect(root,"Night"+night.Number,rect); signs[i] = sign;
                var plaque = RhythmVisualUi.RawRect(sign,"Plaque",art.PlaqueMain,new Rect(Vector2.zero,rect.size));
                plaques[i] = plaque; plaque.raycastTarget = true;
                var button = plaque.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = plaque;
                button.interactable = night.Playable;
                var colors = button.colors; colors.disabledColor = RhythmUnityConfig.LockedNightTint;
                colors.highlightedColor = RhythmUnityConfig.Gold; colors.pressedColor = RhythmUnityConfig.Bonus; button.colors = colors;
                button.onClick.AddListener(() => select(night));
                Heading(ui,sign,string.Format(text.Get("nightHeading"),text.Get(night.NumberKey),text.Get(night.TitleKey)),
                    RhythmUnityConfig.NightSignLabel,RhythmUnityConfig.ValueSize,night.Playable);
            }
            var face = RhythmVisualUi.Disc(root,"RemiliaMask",RhythmUnityConfig.EpisodeFaceCenter,
                RhythmUnityConfig.EpisodeFaceRadius,RhythmUnityConfig.Cream);
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            float diameter = RhythmUnityConfig.EpisodeFaceRadius*2;
            RhythmVisualUi.RawRect(face.transform,"RemiliaFace",art.RemiliaFaceNormal,new Rect(0,0,diameter,diameter));
            RhythmVisualUi.Disc(root,"GoldFrame",RhythmUnityConfig.EpisodeFaceCenter,
                RhythmUnityConfig.EpisodeFaceRadius,RhythmUnityConfig.Gold,null,RhythmUnityConfig.EpisodeFaceBorder);
            var tail = RhythmUiFactory.Rect(root,"SpeechTail",RhythmUnityConfig.EpisodeSpeechTailRect);
            tail.gameObject.AddComponent<EpisodeSpeechTail>().raycastTarget = false;
            var bubble = ui.Panel(root,"Speech",RhythmUnityConfig.EpisodeSpeechRect);
            var speech = ui.Text(bubble,"Line",RhythmUnityConfig.EpisodeSpeechTextRect,text.Get("episodeLine"),RhythmUnityConfig.CaptionSize);
            speech.textWrappingMode = TextWrappingModes.Normal;
            ui.Button(root,"HowTo",RhythmUnityConfig.EpisodeHowToButton,text.Get("howTo"),howTo);
            ui.Button(root,"ToTitle",RhythmUnityConfig.EpisodeTitleButton,text.Get("toTitle"),toTitle);
            Show(false);
        }
        private static void Heading(RhythmUiFactory ui, Transform parent, string value, Rect rect, float size, bool available = true)
        {
            var label = ui.Text(parent,"Heading",rect,value,size,available ? RhythmUnityConfig.Cream : RhythmUnityConfig.LockedNightTint);
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = RhythmUnityConfig.JudgeOutline; label.outlineColor = RhythmUnityConfig.Ink;
        }
        public void Show(bool value)
        {
            root.gameObject.SetActive(value);
            if (!value) return;
            root.SetAsLastSibling(); enteredAt = Time.unscaledTime; Present();
        }
        public void SetHowToOpen(bool value) { controls.interactable = controls.blocksRaycasts = !value; }
        public void Fit(RhythmScreenSpace space) { space.FitViewport(dim); }
        public void Present()
        {
            if (!root.gameObject.activeSelf) return;
            float elapsed = Time.unscaledTime-enteredAt;
            for (int i = 0; i < signs.Length; i++)
            {
                float t = Entrance(elapsed-i*RhythmUnityConfig.NightEntranceDelay);
                Rect rect = RhythmUnityConfig.NightSignRect;
                signs[i].anchoredPosition = new Vector2(rect.x,-rect.y-i*RhythmUnityConfig.NightSignStep+(1-t)*RhythmUnityConfig.EpisodeSignTravel);
                if (NightCatalog.All[i].Playable)
                {
                    // Alpha pulse keeps Selectable hover/press colors working.
                    var minimum = RhythmUnityConfig.NightGlowMinimum;
                    float glow = minimum+(1-minimum)*(1+Mathf.Sin(elapsed*Mathf.PI*2/RhythmUnityConfig.NightGlowSeconds))/2;
                    plaques[i].canvasRenderer.SetAlpha(glow);
                }
            }
            Rect cr = RhythmUnityConfig.EpisodeSakuyaRect;
            sakuya.anchoredPosition = new Vector2(cr.x+(1-Entrance(elapsed))*RhythmUnityConfig.EpisodeSakuyaTravel,-cr.y);
        }
        private static float Entrance(float elapsed) =>
            Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/RhythmUnityConfig.EpisodeEntranceSeconds));
    }
}
