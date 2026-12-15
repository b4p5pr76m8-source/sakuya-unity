#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // All images and the single path mesh are allocated once, before playback.
    internal sealed class FeastView : System.IDisposable
    {
        private readonly RectTransform root;
        public Transform Root => root;
        public void PlaceServeAbove(Transform parent) => serve.transform.SetParent(parent,false);
        private readonly RhythmArt art;
        private readonly Material silhouette;
        private readonly RawImage[] unhit = new RawImage[RhythmConfig.FeastPlateCount];
        private readonly RawImage[] food = new RawImage[RhythmConfig.FeastPlateCount];
        private readonly RawImage[] outline = new RawImage[RhythmConfig.FeastPlateCount];
        private readonly RhythmDisc[] glow = new RhythmDisc[RhythmConfig.FeastPlateCount];
        private readonly RawImage[] fairies = new RawImage[RhythmUnityConfig.FeastFairyCount];
        private readonly RawImage serve;
        private readonly FeastPathsGraphic paths;
        public FeastView(Transform parent,RhythmArt art,Material frozen)
        {
            this.art = art;
            silhouette = new Material(frozen); silhouette.SetFloat(RhythmUnityConfig.SilhouetteProperty,1);
            root = RhythmVisualUi.Layer(parent,"Feast");
            for (int i = 0; i < fairies.Length; i++)
                fairies[i] = RhythmVisualUi.Raw(root,"FeastFairy"+i,i%2 == 0 ? art.FairyStumble : art.FairyFall,frozen);
            for (int i = 0; i < unhit.Length; i++) unhit[i] = RhythmVisualUi.Raw(root,"Unhit"+i,Food(i),frozen);
            paths = RhythmMenuUi.Graphic<FeastPathsGraphic>(root,"FeastPaths",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            // Fixed painter order: back row first, then both front rows, even during flight.
            for (int row = 0; row < RhythmUnityConfig.FeastTableRowCount; row++)
                for (int i = 0; i < food.Length; i++)
                {
                    if (TableRow(i) != row) continue;
                    outline[i] = RhythmVisualUi.Raw(root,"FeastOutline"+i,Food(i),silhouette);
                    outline[i].color = RhythmUnityConfig.WatchRayColor;
                    glow[i] = RhythmVisualUi.Disc(root,"FeastArrival"+i,Vector2.zero,RhythmUnityConfig.FeastHaloRadius,
                        RhythmUnityConfig.WatchRayColor,width: RhythmUnityConfig.FeastHaloWidth);
                    food[i] = RhythmVisualUi.Raw(root,"FeastFood"+i,Food(i));
                }
            serve = RhythmVisualUi.Raw(root,"FeastServe",art.SakuyaServe);
            Clear();
        }
        private static int TableRow(int i) => RhythmConfig.FeastTablePlaces[i].y < RhythmUnityConfig.FeastFrontRowY ? 0 :
            RhythmConfig.FeastTablePlaces[i].y == RhythmConfig.FeastTablePlaces[1].y ? 1 : 2;
        private Texture Food(int i) => i%RhythmConfig.TidyPlateCount == 0 ? art.FoodSalad :
            i%RhythmConfig.TidyPlateCount == 1 ? art.FoodSoup : i%RhythmConfig.TidyPlateCount == 2 ? art.FoodSteak : art.FoodPudding;
        public void Clear() { root.gameObject.SetActive(false); serve.gameObject.SetActive(false); paths.Clear(); }
        public void Dispose() => Object.Destroy(silhouette);
        public void Present(RhythmSession session,double time)
        {
            TimeStop? stop = session.PendingTimeStop?.Kind == TimeStopKind.Large ? session.PendingTimeStop : null;
            if (stop == null || time < stop.Feast!.PreparationTime)
                for (int i = session.TimeStops.Count-1; i >= 0; i--)
                    if (session.TimeStops[i].Feast != null) { stop = session.TimeStops[i]; break; }
            var feast = stop?.Feast;
            bool visible = feast != null && time >= feast.PreparationTime && feast.Alpha(time) > 0;
            root.gameObject.SetActive(visible);
            if (!visible || feast == null || stop == null) { serve.gameObject.SetActive(false); return; }
            bool resumed = time >= feast.ResumeTime;
            for (int i = 0; i < fairies.Length; i++)
            {
                bool left = i < fairies.Length/2, fallen = i%2 != 0;
                bool celebration = stop.IsFinale && time >= feast.CelebrationFairyTime;
                bool show = celebration ? !fallen :
                    (left ? feast.ShowLeftFairy : feast.ShowRightFairy) && time < feast.FairyEndTime;
                if (stop.IsFinale && resumed && !celebration) show = false;
                fairies[i].gameObject.SetActive(show);
                if (!show) continue;
                float x = (float)(left ? (fallen ? RhythmConfig.FeastLeftFallenX : RhythmConfig.FeastLeftFairyX) :
                    (fallen ? RhythmConfig.FeastRightFallenX : RhythmConfig.FeastRightFairyX));
                RhythmVisualUi.Place(fairies[i],resumed ? art.FairyWalk1 : fallen ? art.FairyFall : art.FairyStumble,x,
                    fallen && !resumed ? RhythmUnityConfig.FeastFallenCenterY : RhythmUnityConfig.FeastFairyCenterY,
                    fallen && !resumed ? RhythmUnityConfig.FeastFallenHeight : RhythmUnityConfig.FeastFairyHeight,flip: !left);
            }
            bool serving = resumed && time < feast.ServeEndTime && !session.IsBowing(time);
            serve.gameObject.SetActive(serving);
            if (serving) RhythmVisualUi.Place(serve,art.SakuyaServe,RhythmUnityConfig.FeastServeCenter.x,
                RhythmUnityConfig.FeastServeCenter.y,RhythmUnityConfig.FeastServeHeight);
            for (int i = 0; i < food.Length; i++)
            {
                bool show = time >= feast.LaunchTime(i);
                bool hit = time >= feast.Plates[i].ImpactTime;
                unhit[i].gameObject.SetActive(show && !hit && !resumed);
                food[i].gameObject.SetActive(show && (hit || resumed));
                outline[i].gameObject.SetActive(show && hit && time < feast.ArrivalTime);
                var p = feast.Position(i,time); var texture = Food(i);
                float alpha = (float)feast.Alpha(time);
                float tableWidth = TableRow(i) == 0 ? RhythmUnityConfig.FeastBackWidth : RhythmUnityConfig.FeastFrontWidth;
                float width = Mathf.Lerp(RhythmUnityConfig.FeastPlateWidth,tableWidth,(float)feast.DeliveryProgress(time));
                // Mockup dimensions are widths; Place expects height and preserves source aspect.
                float height = width*texture.height/texture.width;
                RhythmVisualUi.Place(unhit[i],texture,(float)p.x,(float)p.y,height,alpha);
                RhythmVisualUi.Place(food[i],texture,(float)p.x,(float)p.y,height,alpha);
                RhythmVisualUi.Place(outline[i],texture,(float)p.x,(float)p.y,height+RhythmUnityConfig.FeastHaloWidth*2,alpha);
                float flash = 1-Mathf.Clamp01((float)(time-feast.ArrivalTime)/RhythmUnityConfig.SmallResumeFlashSeconds);
                glow[i].gameObject.SetActive(time >= feast.ArrivalTime && flash > 0);
                var dest = RhythmConfig.FeastTablePlaces[i];
                glow[i].rectTransform.anchoredPosition = new Vector2((float)dest.x-RhythmUnityConfig.FeastHaloRadius,
                    -(float)dest.y-RhythmUnityConfig.FeastHaloOffsetY+RhythmUnityConfig.FeastHaloRadius);
                RhythmVisualUi.Alpha(glow[i],flash*RhythmUnityConfig.FeastHaloAlpha);
            }
            paths.Present(feast,time);
        }
    }
    public sealed class FeastPathsGraphic : MaskableGraphic
    {
        private FeastPlates? feast;
        private double songTime;
        internal void Clear() { feast = null; SetVerticesDirty(); }
        internal void Present(FeastPlates value,double time)
        { feast = value; songTime = time; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var f = feast;
            if (f == null || songTime >= f.ArrivalTime) return;
            bool tail = songTime >= f.ResumeTime;
            float progress = (float)f.DeliveryProgress(songTime);
            for (int i = 0; i < RhythmConfig.FeastPlateCount; i++)
            {
                if (songTime < f.Plates[i].ImpactTime) continue;
                if (tail)
                {
                    Draw(vh,f,i,Mathf.Max(0,progress-RhythmUnityConfig.FeastTailFraction),progress,
                        RhythmUnityConfig.FeastTailWidth,RhythmUnityConfig.WatchRayColor,RhythmUnityConfig.FeastTailAlpha,false);
                    Draw(vh,f,i,Mathf.Max(0,progress-RhythmUnityConfig.FeastTailFraction),progress,
                        RhythmUnityConfig.FeastTailCoreWidth,Color.white,RhythmUnityConfig.FeastGuideAlpha,false);
                }
                else Draw(vh,f,i,0,1,RhythmUnityConfig.FeastGuideWidth,RhythmUnityConfig.WatchRayColor,RhythmUnityConfig.FeastGuideAlpha,true);
            }
        }
        private static Vector2 Point(FeastPlates f,int i,float t)
        { var p = f.ArcPosition(i,t); return new Vector2((float)p.x,-(float)p.y); }
        private static void Draw(VertexHelper vh,FeastPlates f,int index,float start,float end,float width,Color tint,float alpha,bool dotted)
        {
            tint.a *= alpha;
            Vector2 previous = Point(f,index,start);
            float distance = 0;
            for (int j = 1; j <= RhythmUnityConfig.FeastPathSegments; j++)
            {
                Vector2 next = Point(f,index,Mathf.Lerp(start,end,j/(float)RhythmUnityConfig.FeastPathSegments));
                float length = Vector2.Distance(previous,next);
                if (!dotted) Segment(vh,previous,next,width,tint);
                else
                {
                    float cursor = 0;
                    while (cursor < length)
                    {
                        float cycle = (distance+cursor)%(RhythmUnityConfig.FeastDotLength+RhythmUnityConfig.FeastDotGap);
                        bool dot = cycle < RhythmUnityConfig.FeastDotLength;
                        float part = Mathf.Min(length-cursor,(dot ? RhythmUnityConfig.FeastDotLength :
                            RhythmUnityConfig.FeastDotLength+RhythmUnityConfig.FeastDotGap)-cycle);
                        if (dot && part > 0) Segment(vh,Vector2.Lerp(previous,next,cursor/length),Vector2.Lerp(previous,next,(cursor+part)/length),width,tint);
                        if (part <= Mathf.Epsilon) break;
                        cursor += part;
                    }
                }
                distance += length; previous = next;
            }
        }
        private static void Segment(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            Vector2 d = b-a; if (d.sqrMagnitude <= Mathf.Epsilon) return;
            Vector2 n = new Vector2(-d.y,d.x).normalized*(width/2);
            int v = vh.currentVertCount;
            vh.AddVert(a-n,color,Vector2.zero); vh.AddVert(a+n,color,Vector2.zero);
            vh.AddVert(b+n,color,Vector2.zero); vh.AddVert(b-n,color,Vector2.zero);
            vh.AddTriangle(v,v+1,v+2); vh.AddTriangle(v,v+2,v+3);
        }
    }
}
