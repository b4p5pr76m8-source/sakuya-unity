#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using Motion = Sakuya.Rhythm.Motion;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    internal sealed class TroubleView
    {
        private sealed class Item
        {
            public Trouble Trouble = null!;
            public RawImage? Fairy, Plate, Curtain, Cirno, Daiyousei, Frost;
            public RectTransform? CurtainMask;
            public FoodKind Food;
            public Vector2 Destination;
            public double EndFairyX;
            public double End = double.NaN;
            public (double x, double y) EndPlate;
        }
        private readonly Dictionary<int,Item> items = new Dictionary<int,Item>();
        private readonly RectTransform outside, frostLayer, curtainLayer, fairyLayer;
        private readonly RawImage remilia, serve;
        private readonly RhythmArt art;
        private readonly Material material;
        private double reactionEnd, poseChangedAt, lastMiss = double.NegativeInfinity;
        private int deliveryIndex;
        private Texture? previousRemilia;
        public RemiliaSeatPose SeatPose { get; private set; }
        private bool grumpy;
        private int combo;
        public TroubleView(Chapter1RoomView room, RhythmArt art, Material material)
        {
            this.art = art; this.material = material;
            outside = room.Outside; frostLayer = room.FrostLayer;
            curtainLayer = room.CurtainLayer; fairyLayer = room.FairyLayer;
            remilia = RhythmVisualUi.Raw(room.RemiliaLayer,"Remilia",art.RemiliaSit,material);
            serve = RhythmVisualUi.Raw(room.RemiliaLayer,"SakuyaServe",art.SakuyaServe,material);
            serve.gameObject.SetActive(false);
        }
        public void Clear()
        {
            foreach (Transform layer in new Transform[] { outside,frostLayer,curtainLayer,fairyLayer })
                for (int i = layer.childCount-1; i >= 0; i--)
                    if (layer.GetChild(i) != serve.transform) UnityEngine.Object.Destroy(layer.GetChild(i).gameObject);
            serve.gameObject.SetActive(false); deliveryIndex = 0; lastMiss = double.NegativeInfinity;
            SeatPose = RemiliaSeatPose.Normal;
            items.Clear(); reactionEnd = 0; combo = 0; previousRemilia = null; remilia.gameObject.SetActive(false);
        }
        private Item Create(Trouble t, ChartData chart, NightDefinition night)
        {
            var item = new Item { Trouble = t, Food = FoodCourse.AtJudgementBeat(BeatMath.SecondsToBeat(chart,t.CloseTime),night) };
            if (t.Kind == "dish")
            {
                item.Fairy = RhythmVisualUi.Raw(fairyLayer,"Fairy"+t.Id,art.FairyWalk1,material);
                item.Plate = RhythmVisualUi.Raw(fairyLayer,"Plate"+t.Id,FoodTexture(item.Food,false),material);
            }
            else
            {
                // Both characters stay behind the wall/glass and inside the existing window mask.
                item.Daiyousei = RhythmVisualUi.Raw(outside,"Daiyousei"+t.Id,art.DaiyouseiWorry,material);
                item.Cirno = RhythmVisualUi.Raw(outside,"Cirno"+t.Id,art.CirnoBlow,material);
                var frostMask = Chapter1RoomView.Window(frostLayer,"FrostMask"+t.Id);
                item.Frost = WindowImage(frostMask,"Frost",art.Frost);
                item.CurtainMask = Chapter1RoomView.Window(curtainLayer,"CurtainReveal"+t.Id);
                item.Curtain = WindowImage(item.CurtainMask,"Curtain",art.CurtainLeftClosed);
            }
            items.Add(t.Id,item); return item;
        }
        private RawImage WindowImage(Transform mask, string name, Texture texture) =>
            RhythmVisualUi.RawRect(mask,name,texture,new Rect(-RhythmUnityConfig.WindowGlass.x,-RhythmUnityConfig.WindowGlass.y,
                RhythmUnityConfig.ScreenSize.x,RhythmUnityConfig.ScreenSize.y),material);
        public void Judge(RhythmSession session, ChartData chart, JudgeEvent e, double songTime)
        {
            Note n = session.Notes[e.NoteId];
            if (n.Tower != null)
            {
                if (n.Tower.State == MeilingTowerState.Collapsed)
                { lastMiss = session.WorldTime(songTime); grumpy = true; reactionEnd = lastMiss+RhythmUnityConfig.ReactionSeconds; }
                return;
            }
            if (n.TroubleId < 0) return;
            Trouble t = session.Troubles[n.TroubleId];
            if (!items.TryGetValue(t.Id,out var item)) item = Create(t,chart,session.Night);
            double world = session.WorldTime(songTime);
            item.End = world; item.EndPlate = t.PlateAt(session.TroubleTime(songTime)); item.EndFairyX = t.FairyAt(session.TroubleTime(songTime)).x;
            if (t.Kind == "dish" && e.Result != Judgement.Miss)
            {
                item.Destination = RhythmUnityConfig.DeliveryPlaces[deliveryIndex];
                deliveryIndex = (deliveryIndex+1) % RhythmUnityConfig.DeliveryPlaces.Length;
            }
            if (e.Result == Judgement.Miss) { lastMiss = world; combo = 0; grumpy = true; reactionEnd = world+RhythmUnityConfig.ReactionSeconds; }
            else if (++combo % RhythmUnityConfig.HappyComboStep == 0)
            { grumpy = false; reactionEnd = world+RhythmUnityConfig.ReactionSeconds; }
        }
        public void Present(RhythmSession session, ChartData chart, double songTime)
        {
            double world = session.WorldTime(songTime);
            remilia.gameObject.SetActive(true);
            double beat = BeatMath.SecondsToBeat(chart,world);
            bool yummy = false;
            Item? serving = null;
            double latestArrival = double.NegativeInfinity;
            foreach (var item in items.Values)
            {
                if (item.Trouble.Kind != "dish" || item.Trouble.State != TroubleState.Resolved || double.IsNaN(item.End)) continue;
                double arrival = item.End + RhythmUnityConfig.PlateDeliverySeconds;
                if (arrival >= lastMiss && world >= arrival && world < arrival + item.Trouble.BeatSeconds*RhythmUnityConfig.PlateStayBeats) yummy = true;
                if (world >= arrival && world < arrival + RhythmUnityConfig.ServeSeconds && arrival >= latestArrival)
                { serving = item; latestArrival = arrival; }
            }
            // The center delivery uses only the flying dish to keep Remilia's face clear.
            bool showServe = !session.IsBowing(songTime) && !StopServing(session,songTime) && serving != null && serving.Destination.x != RhythmUnityConfig.RemiliaHandsPosition.x;
            serve.gameObject.SetActive(showServe);
            if (showServe && serving != null)
            {
                Vector2 d = serving.Destination, palm = RhythmUnityConfig.ServePalm;
                bool flip = d.x > RhythmUnityConfig.RemiliaHandsPosition.x;
                float palmX = flip ? RhythmUnityConfig.CharacterCanvasSize-palm.x : palm.x;
                var center = Motion.CenterForPalm(d.x,d.y,palmX,palm.y,RhythmUnityConfig.CharacterCanvasSize,RhythmUnityConfig.ServeHeight);
                RhythmVisualUi.Place(serve,art.SakuyaServe,(float)center.x,(float)center.y,RhythmUnityConfig.ServeHeight,flip: flip);
            }
            bool recovered = session.IsRecoverySmile(songTime);
            var pose = session.IsBowing(songTime) || recovered || yummy ? RemiliaSeatPose.Happy : world < reactionEnd ?
                (grumpy ? RemiliaSeatPose.Pout : RemiliaSeatPose.Eating) : RemiliaSeatPose.Normal;
            SeatPose = RemiliaHudPresentation.Seat(session.IsPinch,pose);
            Texture2D remiliaPose = SeatPose == RemiliaSeatPose.Happy ? art.RemiliaYummy :
                SeatPose == RemiliaSeatPose.Pout ? art.RemiliaGrumpy : SeatPose == RemiliaSeatPose.Eating ? art.RemiliaEat : art.RemiliaSit;
            if (previousRemilia != remiliaPose) { previousRemilia = remiliaPose; poseChangedAt = world; }
            bool standing = remiliaPose == art.RemiliaGrumpy;
            float bounce = (float)Motion.Pulse((world-poseChangedAt)/RhythmUnityConfig.RemiliaReactionHopSeconds)*RhythmUnityConfig.RemiliaReactionHop;
            if (!standing) bounce += (float)Motion.Hop(beat/RhythmConfig.WalkHopsPerBeat)*RhythmUnityConfig.RemiliaBreath;
            if (standing)
            {
                Vector2 feet = RhythmUnityConfig.RemiliaStandingFeet;
                RhythmVisualUi.Feet(remilia,remiliaPose,feet.x,feet.y-bounce,RhythmUnityConfig.RemiliaStandingHeight);
            }
            else
            {
                Vector2 hands = RhythmUnityConfig.RemiliaHands, target = RhythmUnityConfig.RemiliaHandsPosition;
                var center = Motion.CenterForPalm(target.x,target.y,hands.x,hands.y,
                    RhythmUnityConfig.CharacterCanvasSize,RhythmUnityConfig.RemiliaHeight);
                // Feet() changes the pivot for the standing pose; restore it when sitting again.
                remilia.rectTransform.pivot = RhythmUnityConfig.Center;
                RhythmVisualUi.Place(remilia,remiliaPose,(float)center.x,(float)center.y-bounce,RhythmUnityConfig.RemiliaHeight);
            }
            double troubleTime = session.TroubleTime(songTime);
            double troubleBeat = BeatMath.SecondsToBeat(chart,troubleTime);
            foreach (Trouble t in session.Troubles)
            {
                if (troubleTime < t.StartTime) continue;
                if (!items.TryGetValue(t.Id,out var item))
                {
                    if (t.State == TroubleState.Removed && t.SmallRemoval == null) continue;
                    item = Create(t,chart,session.Night);
                }
                bool removed = t.State == TroubleState.Removed;
                var active = session.ActiveFeverAt(songTime);
                bool visible = !removed || (active != null && t.CloseTime >= active.StartTime && t.CloseTime <= active.RemovalEndTime);
                double elapsed = double.IsNaN(item.End) ? 0 : Math.Max(0,world-item.End);
                double tail = t.Kind == "dish" && t.State == TroubleState.Resolved ?
                    RhythmUnityConfig.PlateDeliverySeconds + t.BeatSeconds*RhythmUnityConfig.PlateStayBeats + RhythmUnityConfig.PlateFadeSeconds : RhythmUnityConfig.TroubleTail;
                visible &= double.IsNaN(item.End) || elapsed < tail;
                if (t.Kind == "dish" && t.SmallRemoval != null)
                {
                    PresentSmallRemoved(item,songTime);
                    continue;
                }
                if (t.Kind == "dish") PresentDish(item,troubleTime,troubleBeat,elapsed,visible);
                else PresentCirno(item,troubleTime,elapsed,visible,removed);
            }
        }
        private static bool StopServing(RhythmSession session,double time)
        {
            for (int i = 0; i < session.TimeStops.Count; i++)
            {
                var stop = session.TimeStops[i];
                if (time >= stop.EndTime && ((stop.Tidy != null && time < stop.Tidy.FairyEndTime) ||
                    (stop.Feast != null && time < stop.Feast.ServeEndTime))) return true;
            }
            return false;
        }
        private void PresentSmallRemoved(Item item,double time)
        {
            var t = item.Trouble; var stop = t.SmallRemoval!;
            if (time < stop.EndTime)
            {
                PresentDish(item,stop.StartTime,stop.StartBeat,0,true);
                return;
            }
            double elapsed = time-stop.EndTime;
            var p = t.RemovedPlateAt(time);
            var plate = item.Plate!; var fairy = item.Fairy!;
            plate.gameObject.SetActive(elapsed < RhythmConfig.RemovedPlateTravelSeconds);
            RhythmVisualUi.Place(plate,FoodTexture(item.Food,false),(float)p.x,(float)p.y,RhythmUnityConfig.PlateSize,
                1-(float)Motion.Clamp(elapsed/RhythmConfig.RemovedPlateTravelSeconds));
            double retreat = Motion.Clamp(elapsed/RhythmUnityConfig.FairyRetreatSeconds);
            fairy.gameObject.SetActive(retreat < 1);
            double direction = t.FacesRight ? 1 : -1;
            double x = t.FairyAt(stop.StartTime).x-direction*RhythmUnityConfig.FairyRetreatDistance*retreat;
            RhythmVisualUi.Feet(fairy,art.FairyWalk1,(float)x,RhythmUnityConfig.FeetY,RhythmUnityConfig.FairyHeight,!t.FacesRight);
            fairy.rectTransform.localRotation = Quaternion.identity;
            RhythmVisualUi.Alpha(fairy,(float)(1-retreat));
        }
        private void PresentDish(Item item, double world, double beat, double elapsed, bool visible)
        {
            Trouble t = item.Trouble; var fairy = item.Fairy!; var plate = item.Plate!;
            fairy.gameObject.SetActive(visible); plate.gameObject.SetActive(visible); if (!visible) return;
            var pose = t.FairyAt(world);
            bool resolved = t.State == TroubleState.Resolved;
            bool walking = resolved || (pose.pose == "walk" && (t.State == TroubleState.Pending || t.State == TroubleState.Removed));
            Texture2D walk = Motion.WalkFrame(beat) == 0 ? art.FairyWalk1 : art.FairyWalk2;
            Texture2D texturePose = t.State == TroubleState.Failed ? art.FairyFall : walking ? walk : art.FairyStumble;
            float direction = t.FacesRight ? 1 : -1;
            float hop = walking && !resolved ? (float)Motion.Hop(beat)*RhythmUnityConfig.FairyHop : 0;
            if (t.State == TroubleState.Failed)
                hop = (float)Motion.Pulse(elapsed/RhythmUnityConfig.FairyFallSeconds)*RhythmUnityConfig.FairyFallHop;
            float angle = resolved ? 0 : direction*(walking ? (float)Motion.Sway(beat)*RhythmUnityConfig.FairySway :
                t.State == TroubleState.Failed ? RhythmUnityConfig.FairyFallAngle : RhythmUnityConfig.FairyStumbleAngle);
            double retreat = resolved ? Motion.Clamp(elapsed/RhythmUnityConfig.FairyRetreatSeconds) : 0;
            double fairyX = resolved ? item.EndFairyX-direction*RhythmUnityConfig.FairyRetreatDistance*retreat : pose.x;
            RhythmVisualUi.Feet(fairy,texturePose,(float)fairyX,RhythmUnityConfig.FeetY-hop,RhythmUnityConfig.FairyHeight,!t.FacesRight);
            RhythmVisualUi.Alpha(fairy,(float)(1-retreat));
            fairy.rectTransform.localRotation = Quaternion.Euler(0,0,-angle);
            var p = double.IsNaN(item.End) ? t.PlateAt(world) : item.EndPlate;
            if (walking && !resolved)
            {
                var hand = Motion.RotateOffset(direction*RhythmConfig.FairyHandForward,-RhythmConfig.FairyHandHeight,angle);
                p = (pose.x+hand.x,RhythmUnityConfig.FeetY-hop+hand.y);
            }
            float alpha = 1;
            bool spilled = false;
            if (resolved)
            {
                p = Motion.Arc(item.EndPlate,(item.Destination.x,item.Destination.y),
                    elapsed/RhythmUnityConfig.PlateDeliverySeconds,RhythmUnityConfig.PlateDeliveryArcHeight);
                double fadeStart = RhythmUnityConfig.PlateDeliverySeconds + t.BeatSeconds*RhythmUnityConfig.PlateStayBeats;
                alpha = (float)(1-Motion.Clamp((elapsed-fadeStart)/RhythmUnityConfig.PlateFadeSeconds));
            }
            else if (t.State == TroubleState.Failed)
            {
                double progress = Motion.Clamp(elapsed/RhythmUnityConfig.PlateFallSeconds);
                p = Motion.Arc(item.EndPlate,(item.EndPlate.x,RhythmUnityConfig.FeetY),progress*progress,0);
                spilled = progress >= 1;
                alpha = (float)(1-Motion.Clamp(elapsed/RhythmUnityConfig.TroubleTail));
            }
            RhythmVisualUi.Place(plate,FoodTexture(item.Food,spilled),(float)p.x,(float)p.y,RhythmUnityConfig.PlateSize,alpha);
            plate.rectTransform.localRotation = Quaternion.Euler(0,0,walking && !resolved ? -angle : 0);
        }
        private Texture2D FoodTexture(FoodKind kind, bool spilled) => kind switch
        {
            FoodKind.Soup => spilled ? art.SpillSoup : art.FoodSoup,
            FoodKind.Steak => spilled ? art.SpillSteak : art.FoodSteak,
            FoodKind.Pudding => spilled ? art.SpillPudding : art.FoodPudding,
            _ => spilled ? art.SpillSalad : art.FoodSalad
        };
        private void PresentCirno(Item item, double world, double elapsed, bool visible, bool removed)
        {
            Trouble t = item.Trouble; var window = RhythmUnityConfig.WindowGlass;
            item.Cirno!.gameObject.SetActive(visible); item.Daiyousei!.gameObject.SetActive(visible);
            var p = t.CirnoAt(world);
            float bob = (float)Motion.Float(world/t.BeatSeconds,RhythmUnityConfig.FloatBeats)*RhythmUnityConfig.FloatHeight;
            Texture2D cirnoPose = t.State == TroubleState.Resolved ? art.CirnoShiver : t.State == TroubleState.Failed ? art.CirnoProud : art.CirnoBlow;
            RhythmVisualUi.Place(item.Cirno,cirnoPose,(float)p.x-window.x,(float)p.y-window.y+bob,RhythmUnityConfig.CirnoHeight);
            RhythmVisualUi.Place(item.Daiyousei,t.State == TroubleState.Resolved ? art.DaiyouseiBow : art.DaiyouseiWorry,
                (float)p.x-window.x+RhythmUnityConfig.DaiyouseiOffsetX,(float)p.y-window.y+RhythmUnityConfig.DaiyouseiOffsetY-bob,RhythmUnityConfig.DaiyouseiHeight);
            float frost = t.State == TroubleState.Failed ? 1 : (float)t.FrostProgress(world);
            if (t.State == TroubleState.Failed)
                frost *= 1-Mathf.Clamp01((float)((elapsed/t.BeatSeconds-RhythmUnityConfig.FrostFailureWaitBeats)/RhythmUnityConfig.FrostFailureFadeBeats));
            if (t.State == TroubleState.Resolved) frost *= 1-Mathf.Clamp01((float)elapsed/RhythmUnityConfig.FrostFadeSeconds);
            if (removed && !visible) frost = 0;
            RhythmVisualUi.Alpha(item.Frost!,frost*RhythmUnityConfig.FrostAlpha);
            float curtain = (float)t.CurtainProgress(world);
            if (t.State == TroubleState.Resolved)
                curtain = 1-Mathf.Clamp01(((float)elapsed/(float)t.BeatSeconds-RhythmUnityConfig.CurtainWaitBeats)/RhythmUnityConfig.CurtainOpenBeats);
            if (removed && !visible) curtain = 0;
            item.CurtainMask!.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,window.height*curtain);
        }
    }
}
