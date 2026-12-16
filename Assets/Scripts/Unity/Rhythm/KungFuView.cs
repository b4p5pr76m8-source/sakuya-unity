#nullable enable
using System.Linq;
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Night 2's finale and closing. Every position comes from MeilingFinale; this only draws it.
    internal sealed class KungFuView
    {
        private readonly RectTransform root, portrait, band;
        private readonly CanvasGroup cutin;
        private readonly RhythmArt art;
        private readonly KungFuBackdropGraphic backdrop;
        private readonly KungFuPathGraphic paths;
        private readonly KungFuTargetGraphic targets;
        private readonly RawImage meiling, serve;
        private readonly RawImage[] ghosts = new RawImage[RhythmUnityConfig.KungFuAfterimageCount];
        // Four layers of reusable plates: far behind, in her hands or stacked, on a path, on the table.
        private readonly RawImage[] waiting, held, onPath, table;
        private readonly int[] tableRow;
        private readonly double[] tableY;
        private readonly RawImage[][] pools;
        private readonly RectTransform[] names = new RectTransform[RhythmConfig.KungFuTechniqueCount];
        public Transform Root => root;
        public KungFuView(Transform parent,Transform cutinRoot,RhythmMenuUi ui,RhythmText text,RhythmArt art)
        {
            this.art = art; root = RhythmVisualUi.Layer(parent,"KungFu");
            var screen = new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize);
            backdrop = RhythmMenuUi.Graphic<KungFuBackdropGraphic>(root,"Stage",screen);
            waiting = Plates("Waiting",RhythmConfig.KungFuFoodCount);
            for (int i = ghosts.Length-1; i >= 0; i--) ghosts[i] = RhythmVisualUi.Raw(root,"Afterimage"+i,art.MeilingKungFu);
            meiling = RhythmVisualUi.Raw(root,"Meiling",art.MeilingCarry);
            serve = RhythmVisualUi.Raw(root,"Sakuya",art.SakuyaServe);
            held = Plates("Held",RhythmConfig.KungFuFoodCount);
            table = Plates("Table",RhythmConfig.FeastPlateCount);
            // Back row first; places are numbered left to right by the logic.
            var places = RhythmConfig.FeastTablePlaces.OrderBy(p => p.x).ToArray();
            tableRow = new int[places.Length]; tableY = places.Select(p => p.y).ToArray();
            int next = 0;
            foreach (int place in Enumerable.Range(0,places.Length).OrderBy(i => places[i].y)) tableRow[place] = next++;
            paths = RhythmMenuUi.Graphic<KungFuPathGraphic>(root,"Paths",screen);
            onPath = Plates("OnPath",RhythmConfig.KungFuFoodCount);
            pools = new[] { waiting,held,onPath,table };
            for (int i = 0; i < names.Length; i++)
                names[i] = ui.Heading(root,"Name"+i,RhythmUnityConfig.KungFuNameRects[i],text.Get("kungFu"+(i+1)),RhythmUnityConfig.KungFuNameSize,
                    RhythmUnityConfig.KungFuNameGold,RhythmUnityConfig.KungFuNameRed,0,clampDilate: true);
            targets = RhythmMenuUi.Graphic<KungFuTargetGraphic>(root,"Targets",screen);
            var layer = RhythmVisualUi.Layer(cutinRoot,"MeilingCutin");
            layer.SetAsFirstSibling();
            cutin = layer.gameObject.AddComponent<CanvasGroup>(); cutin.blocksRaycasts = false;
            band = RhythmVisualUi.RawRect(layer,"Band",art.Band,RhythmUnityConfig.CutinBandRect).rectTransform;
            portrait = RhythmVisualUi.RawRect(layer,"Portrait",art.MeilingCutin,RhythmUnityConfig.CutinPortraitRect).rectTransform;
            Clear();
        }
        private RawImage[] Plates(string name,int count) => Enumerable.Range(0,count)
            .Select(i => RhythmVisualUi.Raw(root,name+i,art.FoodSteak)).ToArray();
        public void Clear() { root.gameObject.SetActive(false); cutin.alpha = 0; }
        public void Present(RhythmSession session,ChartData chart,double time,RhythmScreenSpace space)
        {
            var f = session.KungFu;
            bool visible = f != null && !session.Failed && time >= f.EnterTime;
            root.gameObject.SetActive(visible); cutin.alpha = 0;
            if (!visible || f == null) return;
            float stage = (float)f.StageAlpha(time);
            backdrop.gameObject.SetActive(stage > 0);
            // Behind the cut-in only the darkness rises; the rainbow starts with the pose.
            backdrop.Present(space.Viewport,stage,(float)(time-f.StageTime)*RhythmUnityConfig.KungFuRayDegreesPerSecond,time >= f.StageTime);
            Character(f,time);
            serve.gameObject.SetActive(f.SakuyaServing(time));
            RhythmVisualUi.Place(serve,art.SakuyaServe,(float)RhythmConfig.TowerServeX,(float)RhythmConfig.TowerServeY,RhythmUnityConfig.TowerServeSize);
            Foods(f,time);
            bool tracing = time >= f.StageTime && time < f.ServeTime;
            paths.gameObject.SetActive(tracing); targets.gameObject.SetActive(tracing);
            if (tracing)
            {
                paths.Present(f,time,BeatMath.BeatSecondsAt(chart,f.Beat)); targets.Present(f,time,space.Viewport);
            }
            for (int i = 0; i < names.Length; i++)
            {
                bool show = f.NameVisible(i,time); names[i].gameObject.SetActive(show);
                if (show) names[i].localScale = Vector3.one*Mathf.SmoothStep(0.6f,1,
                    (float)(time-f.Techniques[i].PathAppearTime)/RhythmUnityConfig.KungFuNamePop);
            }
            if (!f.IsCutIn(time)) return;
            cutin.alpha = 1;
            float slide = Mathf.SmoothStep(0,1,(float)(time-f.PressTime)/RhythmUnityConfig.KungFuCutinSlideSeconds);
            var b = RhythmUnityConfig.CutinBandRect; var p = RhythmUnityConfig.CutinPortraitRect;
            band.anchoredPosition = new Vector2(b.x-(1-slide)*RhythmUnityConfig.CutinTravel,-b.y);
            portrait.anchoredPosition = new Vector2(p.x+(1-slide)*RhythmUnityConfig.CutinTravel,-p.y);
        }
        private void Character(MeilingFinale f,double time)
        {
            var pose = f.PoseAt(time); bool fighting = pose == FinalePose.KungFu;
            meiling.gameObject.SetActive(pose != FinalePose.Hidden);
            for (int i = 0; i < ghosts.Length; i++)
            {
                double then = time-(i+1)*RhythmUnityConfig.KungFuAfterimageSeconds;
                ghosts[i].gameObject.SetActive(fighting && then >= f.StageTime);
                if (fighting) Fighter(ghosts[i],f,then,RhythmUnityConfig.KungFuAfterimageAlpha/(i+1));
            }
            meiling.rectTransform.localScale = Vector3.one;
            if (fighting) Fighter(meiling,f,time,1);
            else if (pose == FinalePose.Trip)
                RhythmVisualUi.Place(meiling,art.MeilingTrip,RhythmUnityConfig.KungFuTripCenter.x,RhythmUnityConfig.KungFuTripCenter.y,RhythmUnityConfig.KungFuTripSize);
            else if (pose != FinalePose.Hidden)
            {
                bool empty = pose == FinalePose.Empty;
                float size = RhythmUnityConfig.TowerMeilingSize*(empty ? RhythmUnityConfig.TowerEmptyScale : 1);
                float y = (float)TowerPresentation.CenterY(RhythmUnityConfig.TowerFloor-f.CarryHop(time),size,RhythmUnityConfig.CharacterCanvasSize,
                    empty ? RhythmUnityConfig.TowerEmptySoleY : RhythmUnityConfig.TowerSoleY);
                RhythmVisualUi.Place(meiling,empty ? art.MeilingEmpty : art.MeilingCarry,(float)f.X(time),y,size,flip: empty);
            }
        }
        private void Fighter(RawImage image,MeilingFinale f,double time,float alpha)
        {
            RhythmVisualUi.Place(image,art.MeilingKungFu,(float)RhythmConfig.KungFuX,(float)(RhythmConfig.KungFuY-f.Hop(time)),
                (float)RhythmConfig.KungFuSize,alpha);
            image.rectTransform.localScale = new Vector3((float)f.Facing(time),1,1);
        }
        private void Foods(MeilingFinale f,double time)
        {
            foreach (var pool in pools) foreach (var image in pool) image.gameObject.SetActive(false);
            for (int i = 0; i < RhythmConfig.KungFuFoodCount; i++)
            {
                var food = f.FoodAt(i,time);
                if (food.Place == FinaleFoodPlace.Gone) continue;
                int place = f.Foods[i].TablePlace;
                var image = food.Place == FinaleFoodPlace.Waiting ? waiting[i] : food.Place == FinaleFoodPlace.Path ? onPath[i] :
                    food.Place == FinaleFoodPlace.Table && place >= 0 ? table[tableRow[place]] :
                    held[food.Place == FinaleFoodPlace.Stack || food.Place == FinaleFoodPlace.Table ? f.Foods[i].Order : i];
                image.gameObject.SetActive(true);
                float scale = RhythmUnityConfig.CharacterCanvasSize/RhythmUnityConfig.TowerPlateArtWidth, stacked = (float)food.Stacked;
                float size = (float)food.Width*scale;
                if (food.Place == FinaleFoodPlace.Table && place >= 0)
                    size = Mathf.Lerp(size,tableY[place] < RhythmUnityConfig.FeastFrontRowY ?
                        RhythmUnityConfig.FeastBackWidth : RhythmUnityConfig.FeastFrontWidth,(float)food.Served);
                RhythmVisualUi.Place(image,MeilingTowerView.Food(art,i),(float)food.X,(float)food.Y,size,(float)food.Alpha);
                var bottom = new Vector2(RhythmUnityConfig.TowerPlateAnchor.x/RhythmUnityConfig.CharacterCanvasSize,
                    1-RhythmUnityConfig.TowerPlateAnchor.y/RhythmUnityConfig.CharacterCanvasSize);
                image.rectTransform.pivot = Vector2.Lerp(RhythmUnityConfig.Center,bottom,stacked);
                float tilt = food.Place == FinaleFoodPlace.Carried ? (float)f.CarryTilt(time)*RhythmUnityConfig.TowerPlateAngle : 0;
                image.rectTransform.localRotation = Quaternion.Euler(0,0,-RhythmUnityConfig.TowerPlateBaseAngle*stacked-tilt);
            }
        }
    }
}
