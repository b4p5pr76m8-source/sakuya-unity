#nullable enable
using System.Collections.Generic;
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
        private readonly List<RawImage> knives = new List<RawImage>();
        private readonly List<RhythmDisc> sparks = new List<RhythmDisc>();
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
            Clear();
        }
        public void Clear()
        {
            foreach (var knife in knives) UnityEngine.Object.Destroy(knife.gameObject);
            foreach (var spark in sparks) UnityEngine.Object.Destroy(spark.gameObject);
            sparks.Clear(); knives.Clear(); throwing.gameObject.SetActive(false);
            flash.gameObject.SetActive(false); message.gameObject.SetActive(false);
        }
        public void Present(RhythmSession session, double time, RhythmScreenSpace space)
        {
            throwing.gameObject.SetActive(session.ActiveFeverAt(time)?.Kind == TimeStopKind.Large && !session.IsCutIn(time));
            while (knives.Count < session.Knives.Count)
            {
                var image = RhythmVisualUi.Raw(layer,"FinaleKnife" + knives.Count,art.KnifeFly);
                image.color = session.Knives[knives.Count].Golden ? RhythmUnityConfig.FinaleKnifeGold : Color.white;
                image.rectTransform.SetSiblingIndex(flash.transform.GetSiblingIndex());
                var knife = session.Knives[knives.Count];
                var spark = RhythmVisualUi.Disc(layer,"KnifeImpact" + knives.Count,
                    new Vector2((float)knife.X,(float)knife.Y),RhythmUnityConfig.KnifeSparkRadius,image.color);
                spark.transform.SetSiblingIndex(flash.transform.GetSiblingIndex());
                sparks.Add(spark); knives.Add(image);
            }
            for (int i = 0; i < knives.Count; i++)
            {
                FinaleKnife knife = session.Knives[i];
                bool visible = time >= knife.CreatedTime && time < knife.ReleaseTime + RhythmConfig.FinaleKnifeFlightSeconds;
                knives[i].gameObject.SetActive(visible);
                double impactElapsed = time - knife.ImpactTime;
                sparks[i].gameObject.SetActive(visible && time < knife.ReleaseTime &&
                    impactElapsed >= 0 && impactElapsed < RhythmUnityConfig.KnifeSparkSeconds);
                if (sparks[i].gameObject.activeSelf)
                    RhythmVisualUi.Alpha(sparks[i],1 - (float)(impactElapsed / RhythmUnityConfig.KnifeSparkSeconds));
                if (!visible) continue;
                var position = knife.Position(time);
                RhythmVisualUi.Place(knives[i],art.KnifeFly,(float)position.x,(float)position.y,RhythmUnityConfig.FinaleKnifeSize);
                // Source artwork points right. Convert logical clockwise to UI counterclockwise.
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
            if (message.gameObject.activeSelf) message.text = string.Format(text.Get("finaleBonus"),session.FinaleBonus);
        }
    }
}
