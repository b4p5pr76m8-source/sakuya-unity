#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Fixed pools: no GameObjects, collections or materials are created by Present.
    internal sealed class SmallStopView : System.IDisposable
    {
        private readonly RectTransform root;
        private readonly RhythmArt art;
        private readonly Material silhouette;
        private readonly RawImage[] plates = new RawImage[RhythmConfig.TidyPlateCount];
        private readonly RawImage[] outlines = new RawImage[RhythmConfig.TidyPlateCount];
        private readonly RhythmDisc[] flashes = new RhythmDisc[RhythmConfig.TidyPlateCount];
        private readonly RawImage left, right, catchPose, serve;
        private readonly RawImage[] ghosts = new RawImage[RhythmUnityConfig.SmallGhostCount];
        public SmallStopView(Transform parent,RhythmArt art,Material frozen)
        {
            silhouette = new Material(frozen); silhouette.SetFloat(RhythmUnityConfig.SilhouetteProperty,1);
            this.art = art; root = RhythmVisualUi.Layer(parent,"SmallStop");
            left = RhythmVisualUi.Raw(root,"LeftFairy",art.FairyStumble,frozen);
            right = RhythmVisualUi.Raw(root,"RightFairy",art.FairyStumble,frozen);
            for (int i = 0; i < ghosts.Length; i++) ghosts[i] = RhythmVisualUi.Raw(root,"Ghost"+i,art.SakuyaDash);
            catchPose = RhythmVisualUi.Raw(root,"Catch",art.SakuyaCatch);
            serve = RhythmVisualUi.Raw(root,"Serve",art.SakuyaServe);
            for (int i = 0; i < plates.Length; i++)
            {
                outlines[i] = RhythmVisualUi.Raw(root,"Outline"+i,Food(i),silhouette);
                outlines[i].color = RhythmUnityConfig.WatchRayColor;
                flashes[i] = RhythmVisualUi.Disc(root,"ResumeGlow"+i,Vector2.zero,RhythmUnityConfig.SmallHaloRadius,
                    RhythmUnityConfig.WatchRayColor,width: RhythmUnityConfig.SmallHaloWidth);
                plates[i] = RhythmVisualUi.Raw(root,"Food"+i,Food(i));
            }
            Clear();
        }
        private Texture Food(int i) => i == 0 ? art.FoodSalad : i == 1 ? art.FoodSoup : i == 2 ? art.FoodSteak : art.FoodPudding;
        public void Clear() => root.gameObject.SetActive(false);
        public void Dispose() => Object.Destroy(silhouette);
        public void Present(RhythmSession session,double time)
        {
            TimeStop? stop = session.PendingTimeStop?.Kind == TimeStopKind.Small ? session.PendingTimeStop : null;
            // Prefer a still-visible completed stop until the next preparation starts.
            if (stop == null || time < stop.Tidy!.PreparationTime)
                for (int i = session.TimeStops.Count-1; i >= 0; i--)
                    if (session.TimeStops[i].Tidy != null) { stop = session.TimeStops[i]; break; }
            var tidy = stop?.Tidy;
            bool visible = tidy != null && time >= tidy.PreparationTime && tidy.Alpha(time) > 0;
            root.gameObject.SetActive(visible);
            if (!visible || tidy == null || stop == null) return;
            bool frozen = time >= stop.StartTime && time < tidy.ResumeTime;
            bool smile = time >= tidy.ResumeTime && time < tidy.FairyEndTime;
            left.gameObject.SetActive(tidy.ShowLeftFairy && time < tidy.FairyEndTime);
            right.gameObject.SetActive(tidy.ShowRightFairy && time < tidy.FairyEndTime);
            RhythmVisualUi.Feet(left,art.FairyStumble,(float)RhythmConfig.TidyLeftFairyX,RhythmUnityConfig.FeetY,RhythmUnityConfig.SmallFairyHeight);
            RhythmVisualUi.Feet(right,art.FairyStumble,(float)RhythmConfig.TidyRightFairyX,RhythmUnityConfig.FeetY,RhythmUnityConfig.SmallFairyHeight,true);
            var latest = tidy.LatestAt(time);
            bool catching = frozen && latest != null && time-latest.CollectedTime < RhythmUnityConfig.SmallGhostSeconds;
            catchPose.gameObject.SetActive(catching);
            foreach (var g in ghosts) g.gameObject.SetActive(catching);
            if (catching && latest != null)
            {
                var p = latest.CatchPosition;
                var offset = RhythmUnityConfig.SmallCatchOffset;
                RhythmVisualUi.Place(catchPose,art.SakuyaCatch,(float)p.x+offset.x,(float)p.y+offset.y,RhythmUnityConfig.SmallCatchHeight);
                var previous = tidy.Previous(latest);
                var from = previous?.CatchPosition ?? (RhythmConfig.TableX,RhythmConfig.TableY);
                for (int i = 0; i < ghosts.Length; i++)
                {
                    float f = (i+1f)/(ghosts.Length+1);
                    float fade = 1-(float)((time-latest.CollectedTime)/RhythmUnityConfig.SmallGhostSeconds);
                    RhythmVisualUi.Place(ghosts[i],art.SakuyaDash,Mathf.Lerp((float)from.Item1,(float)p.x,f)+offset.x,
                        Mathf.Lerp((float)from.Item2,(float)p.y,f)+offset.y,RhythmUnityConfig.SmallGhostHeight,
                        f*fade*RhythmUnityConfig.SmallGhostAlpha,p.x < from.Item1);
                }
            }
            serve.gameObject.SetActive(smile);
            if (smile) RhythmVisualUi.Place(serve,art.SakuyaServe,RhythmUnityConfig.SmallServeCenter.x,RhythmUnityConfig.SmallServeCenter.y,RhythmUnityConfig.SmallServeHeight);
            for (int i = 0; i < plates.Length; i++)
            {
                bool show = time >= tidy.LaunchTime(i);
                plates[i].gameObject.SetActive(show);
                var p = tidy.Position(i,time);
                float settled = (float)tidy.DeliveryProgress(i,time);
                float size = Mathf.Lerp(RhythmUnityConfig.SmallPlateSize,RhythmUnityConfig.SmallTablePlateSize,settled);
                float alpha = (float)tidy.Alpha(time);
                RhythmVisualUi.Place(plates[i],Food(i),(float)p.x,(float)p.y,size,alpha);
                outlines[i].gameObject.SetActive(show && frozen);
                RhythmVisualUi.Place(outlines[i],Food(i),(float)p.x,(float)p.y,size+RhythmUnityConfig.SmallHaloWidth*2,alpha);
                float glow = 1-Mathf.Clamp01((float)(time-tidy.ResumeTime)/RhythmUnityConfig.SmallResumeFlashSeconds);
                flashes[i].gameObject.SetActive(smile && glow > 0);
                var dest = RhythmConfig.TidyTablePlaces[i];
                flashes[i].rectTransform.anchoredPosition = new Vector2((float)dest.x-RhythmUnityConfig.SmallHaloRadius,-(float)dest.y+RhythmUnityConfig.SmallHaloRadius);
                RhythmVisualUi.Alpha(flashes[i],glow*RhythmUnityConfig.SmallHaloAlpha);
            }
        }
    }
}
