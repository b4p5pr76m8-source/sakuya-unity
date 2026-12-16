#nullable enable
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // One reusable cast and plate pool. Present only changes transforms and visibility.
    internal sealed class MeilingTowerView
    {
        private readonly RectTransform root, caption, speech;
        private readonly RawImage meiling, crushed, sakuya;
        private readonly RawImage[] plates, shards, served;
        private readonly RhythmDisc[] flashes;
        private readonly RhythmArt art;
        private readonly TMPro.TextMeshProUGUI[] captionLabels;
        private readonly RhythmText text;
        private string captionKey = "";
        public MeilingTowerView(Transform parent,RhythmMenuUi ui,RhythmText text,RhythmArt art,Material frozen)
        {
            this.art = art; this.text = text;
            root = RhythmVisualUi.Layer(parent,"MeilingTower");
            meiling = RhythmVisualUi.Raw(root,"Meiling",art.MeilingCarry,frozen);
            crushed = RhythmVisualUi.Raw(root,"Crushed",art.MeilingCrushed);
            sakuya = RhythmVisualUi.Raw(root,"Sakuya",art.SakuyaCatch);
            plates = new RawImage[RhythmUnityConfig.TowerPoolPlates];
            for (int i=0;i<plates.Length;i++) plates[i] = RhythmVisualUi.Raw(root,"Plate"+i,Food(art,i));
            shards = new RawImage[RhythmUnityConfig.TowerShardCount];
            for (int i=0;i<shards.Length;i++) shards[i] = RhythmVisualUi.Raw(root,"Broken"+i,Spill(art,i));
            served = new RawImage[RhythmConfig.FeastPlateCount];
            flashes = new RhythmDisc[RhythmConfig.FeastPlateCount];
            var tableRoot=RhythmVisualUi.Layer(root,"ServedFood");
            for(int row=0;row<RhythmUnityConfig.FeastTableRowCount;row++)
            for(int i=0;i<served.Length;i++)
            {
                if(TableRow(i)!=row) continue;
                flashes[i]=RhythmVisualUi.Disc(tableRoot,"Transfer"+i,Vector2.zero,RhythmUnityConfig.TowerFlashRadius,
                    RhythmUnityConfig.WatchRayColor,width:RhythmUnityConfig.TowerFlashWidth);
                served[i]=RhythmVisualUi.Raw(tableRoot,"Food"+i,Food(art,i));
            }
            caption = ui.Heading(root,"TowerCall",new Rect(0,0,RhythmUnityConfig.TowerCaptionWidth,RhythmUnityConfig.TowerCaptionHeight),"",
                RhythmUnityConfig.TowerCaptionSize,RhythmUnityConfig.TowerCaptionGoldStroke,RhythmUnityConfig.TowerCaptionRedStroke,0,largeFont:false);
            captionLabels = caption.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
            speech = RhythmUiFactory.Rect(root,"Surprise",new Rect(0,0,RhythmUnityConfig.TowerBubbleWidth,RhythmUnityConfig.TowerBubbleHeight));
            var bubble = ui.Box(speech,"Bubble",new Rect(0,0,RhythmUnityConfig.TowerBubbleWidth,RhythmUnityConfig.TowerBubbleHeight),
                RhythmUnityConfig.MenuCream,RhythmUnityConfig.MenuGold,RhythmUnityConfig.HudBorder);
            ui.Label(bubble,"Line",new Rect(0,0,RhythmUnityConfig.TowerBubbleWidth,RhythmUnityConfig.TowerBubbleHeight),
                text.Get("meilingTowerSurprise"),RhythmUnityConfig.TowerBubbleSize,RhythmUnityConfig.MenuInk);
            var tail = RhythmMenuUi.Graphic<HudSpeechTail>(speech,"Tail",new Rect(0,0,
                RhythmUnityConfig.TowerBubbleTailHeight,RhythmUnityConfig.TowerBubbleTailWidth));
            tail.rectTransform.pivot=RhythmUnityConfig.Center;
            tail.rectTransform.anchoredPosition=new Vector2(RhythmUnityConfig.TowerBubbleWidth/2,
                -RhythmUnityConfig.TowerBubbleHeight-RhythmUnityConfig.TowerBubbleTailHeight/2);
            tail.rectTransform.localRotation=Quaternion.Euler(0,0,RhythmUnityConfig.TowerBubbleTailRotation);
            Clear();
        }
        public void Clear() => root.gameObject.SetActive(false);
        public void Present(RhythmSession session,double time)
        {
            MeilingTower? tower = null;
            foreach (var t in session.Towers)
                if (t.PoseAt(time) != MeilingPose.Hidden || t.SakuyaPoseAt(time) != TowerSakuyaPose.Hidden) { tower=t; break; }
            root.gameObject.SetActive(tower != null);
            if (tower == null) return;
            var pose = tower.PoseAt(time); var sak = tower.SakuyaPoseAt(time);
            bool carrying = pose == MeilingPose.Carry, empty = pose == MeilingPose.Empty;
            bool rubble = pose == MeilingPose.Crushed, table = tower.FoodVisible(time);
            bool flip = !tower.FromLeft;
            float x=(float)tower.X(time);
            float size=RhythmUnityConfig.TowerMeilingSize*(empty ? RhythmUnityConfig.TowerEmptyScale : 1);
            float floor=RhythmUnityConfig.TowerFloor-(carrying ? (float)tower.Hop(time)*RhythmUnityConfig.TowerHop : 0);
            float y=(float)TowerPresentation.CenterY(floor,size,RhythmUnityConfig.CharacterCanvasSize,
                empty ? RhythmUnityConfig.TowerEmptySoleY : RhythmUnityConfig.TowerSoleY);
            meiling.gameObject.SetActive(carrying || empty);
            RhythmVisualUi.Place(meiling,empty ? art.MeilingEmpty : art.MeilingCarry,x,y,size,flip:flip);
            var palm=TowerPresentation.PlateBase(x,y,size,RhythmUnityConfig.CharacterCanvasSize,
                RhythmUnityConfig.TowerPalm.x,RhythmUnityConfig.TowerPalm.y,RhythmUnityConfig.TowerPlateForwardOffset,flip);
            double tilt=tower.Tilt(time);
            var serveCenter=TowerPresentation.ServeCenter(tower.FromLeft);

            for (int i=0;i<plates.Length;i++)
            {
                bool show=i<tower.Plates && carrying;
                plates[i].gameObject.SetActive(show);
                if (show) PlacePlate(plates[i],Food(art,tower.FoodKind(i)),palm.x,palm.y,i,tower.Plates,tilt,
                    RhythmUnityConfig.TowerPlateWidth,(float)RhythmConfig.TowerGap(tower.Plates),RhythmUnityConfig.TowerMaxShift);
            }
            sakuya.gameObject.SetActive(sak != TowerSakuyaPose.Hidden);
            var focus=FreezeFocus(tower);
            if (sak == TowerSakuyaPose.Catch)
                RhythmVisualUi.Place(sakuya,art.SakuyaCatch,focus.x+(flip ? -1 : 1)*RhythmUnityConfig.TowerCatchOffset.x,
                    focus.y+RhythmUnityConfig.TowerCatchOffset.y,RhythmUnityConfig.TowerCatchSize);
            else if (sak == TowerSakuyaPose.Serve)
                RhythmVisualUi.Place(sakuya,art.SakuyaServe,(float)serveCenter.x,(float)serveCenter.y,RhythmUnityConfig.TowerServeSize,flip:flip);
            float crashX=(float)TowerPresentation.CollapseCenter(tower.CollapseX,RhythmUnityConfig.TowerCrushedMinX,RhythmUnityConfig.TowerCrushedMaxX);
            crushed.gameObject.SetActive(rubble);
            if (rubble) RhythmVisualUi.Place(crushed,art.MeilingCrushed,crashX,RhythmUnityConfig.TowerCrushedY,RhythmUnityConfig.TowerCrushedSize);
            for (int i=0;i<shards.Length;i++)
            {
                shards[i].gameObject.SetActive(rubble);
                if (!rubble) continue;
                float angle=(i-1)*RhythmUnityConfig.TowerShardAngle;
                var shard=TowerPresentation.ShardPosition(crashX,i,RhythmUnityConfig.TowerShardSize,angle,RhythmUnityConfig.TowerCaptionMargin,
                    RhythmUnityConfig.TowerCrushedY,RhythmUnityConfig.TowerCrushedSize,RhythmUnityConfig.CharacterCanvasSize);
                RhythmVisualUi.Place(shards[i],Spill(art,i),(float)shard.x,(float)shard.y,RhythmUnityConfig.TowerShardSize);
                shards[i].rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            }
            string key=tower.IsCrashCaption(time) ? "meilingTowerCrash" : tower.IsCalling(time) && !rubble ? tower.CallKey : "";
            caption.gameObject.SetActive(key.Length>0);
            if (captionKey!=key) { captionKey=key; foreach(var label in captionLabels) label.text=text.Get(key); }
            var call=rubble
                ? TowerPresentation.CrashCallPosition(crashX,RhythmUnityConfig.TowerCrushedSize,RhythmUnityConfig.CharacterCanvasSize,
                    tower.FromLeft,RhythmUnityConfig.TowerCaptionWidth,RhythmUnityConfig.TowerCaptionHeight,RhythmUnityConfig.TowerCaptionMargin)
                : TowerPresentation.CallPosition(x,y,size,tower.FromLeft,RhythmUnityConfig.TowerCaptionWidth,
                    RhythmUnityConfig.TowerCaptionHeight,RhythmUnityConfig.TowerCaptionMargin);
            // Heading's pivot is bottom-left; logic returns the top-left of the text box.
            caption.anchoredPosition=new Vector2((float)call.x,-(float)call.y-RhythmUnityConfig.TowerCaptionHeight);
            speech.gameObject.SetActive(tower.IsSurprised(time));
            speech.anchoredPosition=new Vector2(Mathf.Clamp(x-RhythmUnityConfig.TowerBubbleWidth/2,0,
                RhythmUnityConfig.ScreenSize.x-RhythmUnityConfig.TowerBubbleWidth),-RhythmUnityConfig.TowerBubbleY);
            float p=Mathf.Clamp01((float)(time-tower.TransferTime)/RhythmUnityConfig.TowerFlashSeconds);
            for(int slot=0;slot<served.Length;slot++)
            { served[slot].gameObject.SetActive(false); flashes[slot].gameObject.SetActive(false); }
            for(int i=0;i<tower.Plates;i++)
            {
                int slot=tower.TableIndex(i); var dest=tower.TablePlace(i);
                served[slot].gameObject.SetActive(table);
                if(!table) continue;
                float width=TableRow(slot)==0 ? RhythmUnityConfig.FeastBackWidth : RhythmUnityConfig.FeastFrontWidth;
                var texture=Food(art,tower.FoodKind(i));
                RhythmVisualUi.Place(served[slot],texture,(float)dest.x,(float)dest.y,width*texture.height/texture.width);
                var flash=flashes[slot]; flash.gameObject.SetActive(p<1);
                float radius=RhythmUnityConfig.TowerFlashRadius+p*RhythmUnityConfig.TowerFlashExpand;
                flash.rectTransform.sizeDelta=Vector2.one*radius*2;
                flash.rectTransform.anchoredPosition=new Vector2((float)dest.x-radius,-(float)dest.y+radius);
                RhythmVisualUi.Alpha(flash,1-p);
            }
        }
        private static int TableRow(int i) => RhythmConfig.FeastTablePlaces[i].y < RhythmUnityConfig.FeastFrontRowY ? 0 :
            RhythmConfig.FeastTablePlaces[i].y == RhythmConfig.FeastTablePlaces[1].y ? 1 : 2;
        internal static Texture Food(RhythmArt art,int i) => (i%RhythmConfig.TowerFoodKinds) switch
        { 0 => art.FoodSteak, 1 => art.FoodSoup, 2 => art.FoodSalad, _ => art.FoodPudding };
        private static Texture Spill(RhythmArt art,int i) => (i%RhythmConfig.TowerFoodKinds) switch
        { 0 => art.SpillSteak, 1 => art.SpillSoup, 2 => art.SpillSalad, _ => art.SpillPudding };

        internal static Vector2 FreezeFocus(MeilingTower tower)
        {
            float size=RhythmUnityConfig.TowerMeilingSize;
            double y=TowerPresentation.CenterY(RhythmUnityConfig.TowerFloor,size,RhythmUnityConfig.CharacterCanvasSize,RhythmUnityConfig.TowerSoleY);
            var palm=TowerPresentation.PlateBase(tower.X(tower.FreezeTime),y,size,RhythmUnityConfig.CharacterCanvasSize,
                RhythmUnityConfig.TowerPalm.x,RhythmUnityConfig.TowerPalm.y,RhythmUnityConfig.TowerPlateForwardOffset,!tower.FromLeft);
            return new Vector2((float)palm.x,(float)palm.y-(tower.Plates-1)*(float)RhythmConfig.TowerGap(tower.Plates)/2);
        }
        internal static void PlacePlate(RawImage plate,Texture texture,double x,double y,int index,int count,double tilt,float width,float gap,float shift)
        {
            var p=TowerPresentation.PlateOffset(index,count,tilt,shift,gap);
            float size=width*RhythmUnityConfig.CharacterCanvasSize/RhythmUnityConfig.TowerPlateArtWidth;
            RhythmVisualUi.Place(plate,texture,(float)(x+p.x),(float)(y+p.y),size);
            plate.rectTransform.pivot=new Vector2(RhythmUnityConfig.TowerPlateAnchor.x/RhythmUnityConfig.CharacterCanvasSize,
                1-RhythmUnityConfig.TowerPlateAnchor.y/RhythmUnityConfig.CharacterCanvasSize);
            plate.rectTransform.localRotation=Quaternion.Euler(0,0,-RhythmUnityConfig.TowerPlateBaseAngle-(float)tilt*RhythmUnityConfig.TowerPlateAngle);
        }
    }
}
