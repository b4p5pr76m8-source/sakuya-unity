#nullable enable
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class FinaleView
    {
        private readonly RawImage throwing, flash;
        private readonly RectTransform layer;
        private readonly TextMeshProUGUI message;
        private readonly RhythmArt art;
        private readonly RhythmText text;
        private readonly RawImage[] knives = new RawImage[RhythmConfig.MaxKnives];
        private readonly RhythmDisc[] sparks = new RhythmDisc[RhythmConfig.MaxKnives];
        private int displayedBonus = -1;
        public FinaleView(Transform parent, RhythmUiFactory ui, RhythmText text, RhythmArt art)
        {
            this.art = art; this.text = text;
            layer = RhythmVisualUi.Layer(parent,"Finale");
            var group = layer.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            throwing = RhythmVisualUi.Raw(layer,"SakuyaThrow",art.SakuyaThrow);
            RhythmVisualUi.Place(throwing,art.SakuyaThrow,RhythmUnityConfig.FinaleThrowPosition.x,
                RhythmUnityConfig.FinaleThrowPosition.y,RhythmUnityConfig.FinaleThrowHeight);
            flash = RhythmVisualUi.RawRect(layer,"FinaleFlash",Texture2D.whiteTexture,
                new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            message = ui.Text(layer,"FinaleBonus",RhythmUnityConfig.FinaleMessageRect,"",
                RhythmUnityConfig.HeadingSize,RhythmUnityConfig.Gold);
            message.outlineWidth = RhythmUnityConfig.JudgeOutline; message.outlineColor = RhythmUnityConfig.Ink;
            for (int i = 0; i < knives.Length; i++)
            {
                knives[i] = RhythmVisualUi.Raw(layer,"FinaleKnife"+i,art.KnifeFly);
                knives[i].rectTransform.SetSiblingIndex(flash.transform.GetSiblingIndex());
                sparks[i] = RhythmVisualUi.Disc(layer,"KnifeImpact"+i,Vector2.zero,RhythmUnityConfig.KnifeSparkRadius,Color.white);
                sparks[i].transform.SetSiblingIndex(flash.transform.GetSiblingIndex());
            }
            Clear();
        }
        public void Clear()
        {
            foreach (var knife in knives) knife.gameObject.SetActive(false);
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            throwing.gameObject.SetActive(false); displayedBonus = -1;
            flash.gameObject.SetActive(false); message.gameObject.SetActive(false);
        }
        public void Present(RhythmSession session, double time, RhythmScreenSpace space)
        {
            var active = session.ActiveFeverAt(time);
            bool showThrow = active?.Kind == TimeStopKind.Large && !session.IsCutIn(time);
            throwing.gameObject.SetActive(showThrow);
            bool facesLeft = false;
            int last = session.Knives.Count-1;
            if (showThrow && last >= 0 && session.Knives[last].ReleaseTime == active!.EndTime)
                facesLeft = session.Knives[last].FacesLeft;
            if (showThrow) RhythmVisualUi.Place(throwing,art.SakuyaThrow,RhythmUnityConfig.FinaleThrowPosition.x,
                RhythmUnityConfig.FinaleThrowPosition.y,RhythmUnityConfig.FinaleThrowHeight,flip: facesLeft);
            int first = last;
            while (first > 0 && session.Knives[first-1].SectionIndex == session.Knives[last].SectionIndex) first--;
            for (int i = 0; i < knives.Length; i++)
            {
                int index = first+i;
                bool exists = last >= 0 && index <= last;
                if (!exists) { knives[i].gameObject.SetActive(false); sparks[i].gameObject.SetActive(false); continue; }
                FinaleKnife knife = session.Knives[index];
                bool visible = time >= knife.CreatedTime && time < knife.ReleaseTime + RhythmConfig.FinaleKnifeFlightSeconds;
                knives[i].gameObject.SetActive(visible);
                double impactElapsed = time - knife.ImpactTime;
                sparks[i].gameObject.SetActive(visible && time < knife.ReleaseTime &&
                    impactElapsed >= 0 && impactElapsed < RhythmUnityConfig.KnifeSparkSeconds);
                Color tint = knife.Golden ? RhythmUnityConfig.FinaleKnifeGold : Color.white;
                knives[i].color = tint;
                if (sparks[i].gameObject.activeSelf)
                {
                    sparks[i].rectTransform.anchoredPosition = new Vector2((float)knife.X-RhythmUnityConfig.KnifeSparkRadius,
                        -(float)knife.Y+RhythmUnityConfig.KnifeSparkRadius);
                    tint.a = 1 - (float)(impactElapsed / RhythmUnityConfig.KnifeSparkSeconds);
                    sparks[i].color = tint;
                }
                if (!visible) continue;
                var position = knife.Position(time);
                float height = RhythmUnityConfig.FinaleKnifeSize*art.KnifeFly.height/art.KnifeFly.width;
                RhythmVisualUi.Place(knives[i],art.KnifeFly,(float)position.x,(float)position.y,height);
                knives[i].rectTransform.localRotation = Quaternion.Euler(0,0,-(float)knife.AngleDegrees);
            }
            KnifeRelease? release = session.KnifeReleases.Count == 0 ? (KnifeRelease?)null :
                session.KnifeReleases[session.KnifeReleases.Count - 1];
            double elapsed = release.HasValue ? time - release.Value.Time : double.NegativeInfinity;
            bool released = release.HasValue && elapsed >= 0;
            flash.gameObject.SetActive(released && elapsed < RhythmUnityConfig.FinaleFlashSeconds);
            if (flash.gameObject.activeSelf)
            {
                space.FitViewport(flash.rectTransform);
                RhythmVisualUi.Alpha(flash,RhythmUnityConfig.FinaleFlashAlpha *
                    (1 - (float)(elapsed / RhythmUnityConfig.FinaleFlashSeconds)));
            }
            message.gameObject.SetActive(released && release!.Value.IsFinale && elapsed < RhythmUnityConfig.FinaleMessageSeconds);
            if (message.gameObject.activeSelf && displayedBonus != session.FinaleBonus)
            { displayedBonus = session.FinaleBonus; message.text = string.Format(text.Get("finaleBonus"),displayedBonus); }
        }
    }
}
