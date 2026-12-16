#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MeilingTowerTests
    {
        internal static ChartData Chart(int plates=5,bool left=true) => new ChartData {
            lengthBeats=284, offsetSeconds=0.119, tempos=new[] { new TempoPoint {bpm=143} },
            towers=new[] {new TowerSection {beat=40,plates=plates,fromLeft=left}} };
        internal static double At(ChartData c,double beat) => BeatMath.BeatToSeconds(c,beat);
        internal static RhythmSession Session(ChartData c) => new RhythmSession(c,42,NightCatalog.All[1]);
        internal static PointerEvent Input(ChartData c,double beat,PointerPhase phase,double offset=0,int id=1)
        {
            var p=RhythmConfig.TowerPathPosition(c.towers![0].plates,Math.Max(0,Math.Min(4,beat-42)),c.towers[0].fromLeft);
            return new PointerEvent(id,phase,p.x,p.y+offset,At(c,beat));
        }
        internal static IEnumerable<PointerEvent> Trace(ChartData c,double offset=0,int missMask=0,bool half=false)
        {
            yield return Input(c,42,PointerPhase.Down,(missMask&1)!=0 ? 200 : 0);
            for(int i=1;i<=32;i++)
            {
                int section=i<=16 ? 1 : i<=24 ? 2 : 3;
                int start=section==1 ? 0 : section==2 ? 16 : 24;
                int count=section==1 ? 16 : 8;
                double drift=(missMask&(1<<section))!=0 || (half && i-start>count/2) ? 200 : offset;
                yield return Input(c,42+i/8.0,PointerPhase.Move,drift);
            }
        }
        [TestCase(5,true,0)] [TestCase(8,false,0)] [TestCase(12,true,0)]
        [TestCase(5,true,150)] [TestCase(8,false,150)] [TestCase(12,true,150)]
        public void Exact_or_150px_trace_is_four_perfects(int plates,bool left,double offset)
        {
            var c=Chart(plates,left); var s=Session(c); var t=s.Towers[0];
            s.Step(At(c,46),Trace(c,offset).ToArray());
            Assert.That(s.PerfectCount,Is.EqualTo(4)); Assert.That(s.Combo,Is.EqualTo(4));
            Assert.That(s.Score,Is.EqualTo(1200)); Assert.That(s.Accuracy,Is.EqualTo(1));
            Assert.That(s.WatchLevel,Is.EqualTo(1)); Assert.That(s.ChargeEarnedCount,Is.Zero);
            Assert.That(t.State,Is.EqualTo(MeilingTowerState.Supported)); Assert.That(t.Samples.Count,Is.EqualTo(32));
            Assert.That(t.Samples.All(p => p.tracked),Is.True);
            Assert.That(s.TakeEvents().Count,Is.EqualTo(4));
            Assert.That(t.PathDisappearTime,Is.EqualTo(At(c,46)+0.25));
            s.Step(t.FreezeTime,Array.Empty<PointerEvent>());
            Assert.That(s.WatchLevel,Is.Zero); Assert.That(s.TimeStopCount,Is.EqualTo(1));
            Assert.That(s.TimeStops.Single().Kind,Is.EqualTo(TimeStopKind.Tower));
            Assert.That(s.IsFrozen(t.FreezeTime),Is.True); Assert.That(s.IsNowWindow(t.FreezeTime),Is.False);
            Assert.That(s.IsCutIn(t.FreezeTime),Is.False); Assert.That(s.Knives,Is.Empty);
            s.Step(t.ResumeTime,Array.Empty<PointerEvent>());
            Assert.That(s.Score,Is.EqualTo(1200+plates*100)); Assert.That(s.Mood,Is.EqualTo(100));
            Assert.That(s.LastRecoveryAmount,Is.EqualTo(15)); Assert.That(s.MoodRecoveryCount,Is.EqualTo(1));
        }
        [TestCase(5,true)] [TestCase(8,false)] [TestCase(12,true)]
        public void Finger_following_a_tenth_second_behind_gets_four_perfects(int plates,bool left)
        {
            var c=Chart(plates,left); var s=Session(c); var t=s.Towers[0];
            // The starting press keeps normal tap timing; only spatial following lags.
            var inputs=Enumerable.Range(0,257).Select(i=> {
                double time=At(c,42+i/64.0);
                var p=t.TargetAt(time-0.1);
                return new PointerEvent(1,i==0 ? PointerPhase.Down : PointerPhase.Move,p.x,p.y,time);
            }).ToArray();
            s.Step(At(c,46),inputs);
            Assert.That(t.Notes.Select(n=>n.Result),Is.EqualTo(Enumerable.Repeat(Judgement.Perfect,4)));
            Assert.That(s.PerfectCount,Is.EqualTo(4));
        }
        [TestCase(5,4.0)] [TestCase(8,8.0/3)] [TestCase(12,2.0)]
        public void Shorter_trace_keeps_the_original_screen_path(int plates,double period)
        {
            var c=Chart(plates); var t=Session(c).Towers[0];
            Assert.That(RhythmConfig.TowerWave(plates).period,Is.EqualTo(period));
            double height=plates==5 ? 60 : plates==8 ? 90 : 110;
            double oldPeriod=period*1.5;
            for(int i=0;i<t.PathPoints.Count;i++)
            {
                double oldBeat=6.0*i/(t.PathPoints.Count-1);
                var p=t.PathPoints[i];
                Assert.That(p.x,Is.EqualTo(400+185*oldBeat).Within(1e-8));
                Assert.That(p.y,Is.EqualTo(330-height*Math.Sin(2*Math.PI*oldBeat/oldPeriod)).Within(1e-8));
                Assert.That(t.PathSampleIndex(i),Is.EqualTo(Math.Min(31,i*32/192)));
            }
        }
        [TestCase(true)] [TestCase(false)]
        public void Run_and_braking_are_continuous_monotone_and_stop_without_a_hop(bool left)
        {
            var c=Chart(5,left); var t=Session(c).Towers[0];
            double X(double beat) => left ? t.X(At(c,beat)) : 1920-t.X(At(c,beat));
            const double delta=0.00001;
            Assert.That(X(42),Is.EqualTo(400).Within(1e-8));
            Assert.That((X(46)-X(46-delta))/delta,Is.EqualTo(277.5).Within(0.01));
            Assert.That((X(46+delta)-X(46))/delta,Is.EqualTo(277.5).Within(0.01));
            double previous=1510, previousSpeed=277.5;
            for(int i=1;i<=200;i++)
            {
                double beat=46+i/100.0, x=X(beat), speed=(x-previous)*100;
                Assert.That(x,Is.InRange(previous,1600));
                Assert.That(speed,Is.LessThanOrEqualTo(previousSpeed+1e-8));
                Assert.That(t.Hop(At(c,beat)),Is.InRange(0.0,1.0));
                previous=x; previousSpeed=speed;
            }
            Assert.That((X(48)-X(48-delta))/delta,Is.EqualTo(0).Within(1e-8));
            Assert.That(X(48),Is.EqualTo(1600)); Assert.That(X(49),Is.EqualTo(1600));
            Assert.That(t.Hop(At(c,48)),Is.Zero); Assert.That(t.Hop(At(c,49)),Is.Zero);
        }
        [Test]
        public void Trace_timing_changes_preserve_all_later_presentation_times()
        {
            var c=Chart(); c.towers=new[] {
                new TowerSection {beat=40,plates=5,fromLeft=true},
                new TowerSection {beat=108,plates=8,fromLeft=false},
                new TowerSection {beat=160,plates=12,fromLeft=true} };
            var s=Session(c);
            foreach(var t in s.Towers)
            {
                Assert.That(t.Notes.Select(n=>BeatMath.SecondsToBeat(c,n.CloseTime)-t.Beat),
                    Is.EqualTo(new[] {2.0,4,5,6}).Within(1e-8));
                Assert.That(t.EnterTime,Is.EqualTo(At(c,t.Beat-4)));
                Assert.That(t.PathAppearTime,Is.EqualTo(At(c,t.Beat-2)));
                Assert.That(t.PathVisible(t.PathAppearTime-0.001),Is.False);
                Assert.That(t.PathVisible(t.PathAppearTime),Is.True);
                Assert.That(t.Notes[0].AppearTime,Is.EqualTo(t.PathAppearTime));
                Assert.That(t.Notes[0].CloseTime-t.PathAppearTime,Is.EqualTo(At(c,4)-At(c,0)).Within(1e-8));
                Assert.That(NoteVisualMath.Radius(t.Notes[0],t.PathAppearTime,72),Is.EqualTo(270));
                Assert.That(NoteVisualMath.Radius(t.Notes[0],At(c,t.Beat),72),Is.EqualTo(171).Within(1e-8));
                Assert.That(NoteVisualMath.Radius(t.Notes[0],t.Notes[0].CloseTime,72),Is.EqualTo(72));
                Assert.That(t.PathDisappearTime,Is.EqualTo(At(c,t.Beat+6)+0.25));
                Assert.That(t.FreezeTime,Is.EqualTo(At(c,t.Beat+8)));
                Assert.That(t.SakuyaAppearTime,Is.EqualTo(At(c,t.Beat+9)));
                Assert.That(t.TransferTime,Is.EqualTo(At(c,t.Beat+10)));
                Assert.That(t.ResumeTime,Is.EqualTo(At(c,t.Beat+12)));
                Assert.That(t.SakuyaDisappearTime,Is.EqualTo(At(c,t.Beat+14)));
                Assert.That(t.MeilingDisappearTime,Is.EqualTo(At(c,t.Beat+(t.Index==2 ? 24 : 16))));
            }
        }
        [TestCase(1,13,Judgement.Perfect)] [TestCase(1,12,Judgement.Good)]
        [TestCase(1,8,Judgement.Good)] [TestCase(1,7,Judgement.Miss)]
        [TestCase(2,7,Judgement.Perfect)] [TestCase(2,6,Judgement.Good)]
        [TestCase(2,4,Judgement.Good)] [TestCase(2,3,Judgement.Miss)]
        [TestCase(3,7,Judgement.Perfect)] [TestCase(3,6,Judgement.Good)]
        [TestCase(3,4,Judgement.Good)] [TestCase(3,3,Judgement.Miss)]
        public void Unequal_segments_count_their_own_samples(int index,int tracked,Judgement expected)
        {
            var c=Chart(); var s=Session(c); var t=s.Towers[0];
            int first=index==1 ? 1 : index==2 ? 17 : 25;
            int last=index==1 ? 16 : index==2 ? 24 : 32;
            var inputs=Trace(c).Select((e,i)=>i>=first+tracked && i<=last ?
                new PointerEvent(e.PointerId,e.Phase,e.X,e.Y+200,e.Time) : e).ToArray();
            s.Step(At(c,46),inputs);
            Assert.That(t.Notes[index].Result,Is.EqualTo(expected));
            Assert.That(t.Samples.Count,Is.EqualTo(32));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(4)] [TestCase(8)]
        public void At_most_one_miss_supports_and_preserves_charge(int mask)
        {
            var c=Chart(); var s=Session(c); var t=s.Towers[0]; s.Step(At(c,46),Trace(c,missMask:mask).ToArray());
            int misses=mask==0 ? 0 : 1;
            Assert.That(t.State,Is.EqualTo(MeilingTowerState.Supported)); Assert.That(s.MissCount,Is.EqualTo(misses));
            Assert.That(s.Mood,Is.EqualTo(100-misses*5)); Assert.That(s.WatchLevel,Is.EqualTo((4-misses)/4.0));
            Assert.That(s.PerfectCount,Is.EqualTo(4-misses));
        }
        [TestCase(3,1)] [TestCase(5,2)] [TestCase(9,3)] [TestCase(6,2)] [TestCase(10,3)] [TestCase(12,3)]
        public void Second_miss_collapses_at_exact_section_end_and_removes_remaining(int mask,int end)
        {
            var c=Chart(); var s=Session(c); var t=s.Towers[0]; s.Step(At(c,60),Trace(c,missMask:mask).ToArray());
            Assert.That(t.CollapseTime,Is.EqualTo(At(c,new[] {42.0,44,45,46}[end]))); Assert.That(t.Misses,Is.EqualTo(2));
            Assert.That(s.Mood,Is.EqualTo(85)); Assert.That(s.MissCount,Is.EqualTo(2));
            Assert.That(t.Notes.Skip(end+1).All(n => n.Status==NoteStatus.Removed && n.Result==null),Is.True);
            Assert.That(s.TimeStops,Is.Empty); Assert.That(s.WatchLevel,Is.Zero);
            Assert.That(s.LastWatchDrainTime,Is.EqualTo(t.CollapseTime)); Assert.That(t.PathVisible(t.CollapseTime),Is.False);
            Assert.That(t.PoseAt(t.CollapseTime),Is.EqualTo(MeilingPose.Crushed));
            Assert.That(t.PoseAt(t.RubbleDisappearTime),Is.EqualTo(MeilingPose.Hidden));
        }
        [Test]
        public void Offset_200_misses_while_half_tracked_is_good()
        {
            var c=Chart(); var a=Session(c); a.Step(At(c,44),Trace(c,200).Where(e=>e.Time<=At(c,44)).ToArray());
            Assert.That(a.Towers[0].Notes[1].Result,Is.EqualTo(Judgement.Miss));
            var b=Session(c); b.Step(At(c,46),Trace(c,half:true).ToArray());
            Assert.That(b.PerfectCount,Is.EqualTo(1)); Assert.That(b.GoodCount,Is.EqualTo(3));
            Assert.That(b.Score,Is.EqualTo(900)); Assert.That(b.Combo,Is.EqualTo(4));
            Assert.That(b.Accuracy,Is.EqualTo(0.7).Within(1e-8));
        }
        [Test]
        public void Untouched_collapses_on_second_note_without_waiting_for_miss_window()
        {
            var c=Chart(); var s=Session(c); var t=s.Towers[0]; s.Step(At(c,44),Array.Empty<PointerEvent>());
            Assert.That(t.CollapseTime,Is.EqualTo(At(c,44))); Assert.That(s.MissCount,Is.EqualTo(2));
            Assert.That(t.Notes.Skip(2).All(n=>n.Status==NoteStatus.Removed),Is.True);
        }
        [Test]
        public void Release_and_repress_with_any_finger_can_continue()
        {
            var c=Chart(); var s=Session(c);
            var inputs=Trace(c).Where(e=>e.Time<At(c,43) || e.Time>=At(c,43.25)).ToList();
            inputs.Add(Input(c,43,PointerPhase.Up)); inputs.Add(Input(c,43.2,PointerPhase.Down,id:2));
            inputs=inputs.Select(e=>e.Time>=At(c,43.25) ? new PointerEvent(2,e.Phase,e.X,e.Y,e.Time) : e).OrderBy(e=>e.Time).ToList();
            s.Step(At(c,46),inputs); Assert.That(s.PerfectCount,Is.EqualTo(4));
            Assert.That(s.Towers[0].Samples.Count(p=>!p.tracked),Is.EqualTo(2));
        }
        [Test]
        public void Early_empty_press_survives_start_miss_and_supports_from_the_path()
        {
            var c=Chart(); var s=Session(c); var inputs=Trace(c).Skip(1).ToList();
            inputs.Insert(0,Input(c,39,PointerPhase.Down)); s.Step(At(c,46),inputs);
            Assert.That(s.MissCount,Is.EqualTo(1)); Assert.That(s.PerfectCount,Is.EqualTo(3));
            Assert.That(s.Towers[0].State,Is.EqualTo(MeilingTowerState.Supported));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(4)] [TestCase(6)]
        public void Fine_and_coarse_steps_have_identical_history_results_and_tilt(int mask)
        {
            var c=Chart(12); var a=Session(c); var b=Session(c); var inputs=Trace(c,missMask:mask).ToArray();
            a.Step(At(c,60),inputs);
            int index=0;
            for(double beat=36;beat<=60;beat+=1.0/32)
            {
                double time=At(c,beat); var frame=new List<PointerEvent>();
                while(index<inputs.Length && inputs[index].Time<=time) frame.Add(inputs[index++]);
                b.Step(time,frame);
            }
            Assert.That(a.Score,Is.EqualTo(b.Score)); Assert.That(a.Mood,Is.EqualTo(b.Mood));
            Assert.That(a.Towers[0].Samples,Is.EqualTo(b.Towers[0].Samples));
            Assert.That(a.Notes.Select(n=>(n.Status,n.Result)),Is.EqualTo(b.Notes.Select(n=>(n.Status,n.Result))));
            Assert.That(a.TimeStopCount,Is.EqualTo(b.TimeStopCount));
            for(double beat=42;beat<46;beat+=0.1)
            {
                Assert.That(a.Towers[0].Tilt(At(c,beat)),Is.EqualTo(b.Towers[0].Tilt(At(c,beat))).Within(1e-8));
                Assert.That(a.Towers[0].IsTracking(At(c,beat)),Is.EqualTo(b.Towers[0].IsTracking(At(c,beat))));
            }
        }
        [Test]
        public void Equal_time_moves_keep_caller_order_across_batch_boundaries()
        {
            var c=Chart(); var a=Session(c); var b=Session(c);
            var inputs=Trace(c).SelectMany(e=>e.Phase==PointerPhase.Move ? new[] {e,
                new PointerEvent(e.PointerId,e.Phase,e.X,e.Y+200,e.Time)} : new[] {e}).ToArray();
            a.Step(At(c,46),inputs);
            foreach(var e in inputs) b.Step(e.Time,new[] {e});
            Assert.That(a.Towers[0].Samples,Is.EqualTo(b.Towers[0].Samples));
            Assert.That(a.PerfectCount,Is.EqualTo(4)); Assert.That(a.Score,Is.EqualTo(b.Score));
        }
        [Test]
        public void Frozen_press_is_remembered_for_a_later_tower_without_triggering_actions()
        {
            var c=Chart(); c.towers=new[] {new TowerSection {beat=8,plates=5,fromLeft=true},c.towers![0]};
            var s=Session(c); var first=s.Towers[0]; var second=s.Towers[1];
            var trace=Enumerable.Range(0,33).Select(i=> {
                double time=At(c,10+i/8.0); var p=first.TargetAt(time);
                return new PointerEvent(1,i==0 ? PointerPhase.Down : PointerPhase.Move,p.x,p.y,time);
            }).ToArray();
            s.Step(At(c,14),trace);
            var waiting=second.TargetAt(At(c,43));
            s.Step(At(c,17),new[] {new PointerEvent(99,PointerPhase.Down,waiting.x,waiting.y,At(c,17))});
            Assert.That(s.IsFrozen(At(c,17)),Is.True); Assert.That(s.Score,Is.EqualTo(1200));
            s.Step(At(c,46),Enumerable.Range(1,32).Select(i=> {
                double time=At(c,42+i/8.0); var p=second.TargetAt(time);
                return new PointerEvent(99,PointerPhase.Move,p.x,p.y,time);
            }).ToArray());
            Assert.That(second.State,Is.EqualTo(MeilingTowerState.Supported));
            Assert.That(second.Misses,Is.EqualTo(1)); Assert.That(second.Hits,Is.EqualTo(3));
        }
        [TestCase(5)] [TestCase(8)] [TestCase(12)]
        public void Right_path_mirrors_only_x_and_has_correct_wave(int plates)
        {
            var c=Chart(plates); var a=Session(c).Towers[0]; var b=Session(Chart(plates,false)).Towers[0];
            var wave=RhythmConfig.TowerWave(plates);
            for(int i=0;i<a.PathPoints.Count;i++)
            {
                Assert.That(a.PathPoints[i].x+b.PathPoints[i].x,Is.EqualTo(1920).Within(1e-8));
                Assert.That(a.PathPoints[i].y,Is.EqualTo(b.PathPoints[i].y));
            }
            Assert.That(a.TargetAt(At(c,42+wave.period/4)).y,Is.EqualTo(330-wave.height).Within(1e-8));
            Assert.That(a.Position(0),Is.EqualTo((400.0,330.0)));
            Assert.That(a.X(At(c,46)),Is.EqualTo(1510)); Assert.That(a.X(At(c,48)),Is.EqualTo(1600));
            Assert.That(a.Hop(At(c,42.25)),Is.EqualTo(1).Within(1e-8));
        }
        [TestCase(5)] [TestCase(8)] [TestCase(12)]
        public void Serving_places_are_unique_balanced_and_food_outlasts_sakuya(int plates)
        {
            var c=Chart(plates); var s=Session(c); var t=s.Towers[0]; s.Step(At(c,52),Trace(c).ToArray());
            var places=Enumerable.Range(0,plates).Select(t.TablePlace).ToArray();
            Assert.That(places.Distinct().Count(),Is.EqualTo(plates));
            Assert.That(Math.Abs(places.Count(p=>p.x<960)-places.Count(p=>p.x>960)),Is.LessThanOrEqualTo(1));
            Assert.That(Enumerable.Range(0,plates).Select(t.FoodKind),Is.EqualTo(Enumerable.Range(0,plates).Select(i=>i%4)));
            Assert.That(t.FoodVisible(At(c,55)),Is.True); Assert.That(t.SakuyaPoseAt(At(c,55)),Is.EqualTo(TowerSakuyaPose.Hidden));
            Assert.That(t.FoodVisible(t.FoodDisappearTime),Is.False);
        }
        [TestCase(13,Judgement.Perfect)] [TestCase(12,Judgement.Good)]
        [TestCase(8,Judgement.Good)] [TestCase(7,Judgement.Miss)]
        public void Segment_uses_the_exact_eighty_and_fifty_percent_thresholds(int tracked,Judgement expected)
        {
            var c=Chart(); var s=Session(c);
            var inputs=Trace(c).Where(e=>e.Time<=At(c,44)).Select((e,i)=>
                i>tracked ? new PointerEvent(e.PointerId,e.Phase,e.X,e.Y+200,e.Time) : e).ToArray();
            s.Step(At(c,44),inputs);
            Assert.That(s.Towers[0].Notes[1].Result,Is.EqualTo(expected));
        }
        [TestCase(170,Judgement.Perfect)] [TestCase(170.01,Judgement.Miss)]
        public void Tracking_radius_includes_its_boundary(double offset,Judgement expected)
        {
            var c=Chart(); var s=Session(c);
            s.Step(At(c,44),Trace(c,offset).Where(e=>e.Time<=At(c,44)).ToArray());
            Assert.That(s.Towers[0].Notes[1].Result,Is.EqualTo(expected));
        }
        [TestCase(17,true,15)] [TestCase(12,false,40)]
        public void Collapse_preserves_failure_and_pinch_penalties(int priorMisses,bool failed,int before)
        {
            var c=Chart(); c.events=Enumerable.Range(1,priorMisses).Select(i=>new ChartEvent {beat=i,kind="dish",x=400,y=400}).ToArray();
            var s=Session(c); s.Step(At(c,20),Array.Empty<PointerEvent>());
            Assert.That(s.Mood,Is.EqualTo(before)); s.Step(At(c,44),Array.Empty<PointerEvent>());
            Assert.That(s.Failed,Is.EqualTo(failed)); Assert.That(s.Mood,Is.EqualTo(Math.Max(0,before-15)));
            Assert.That(s.IsPinch,Is.True); Assert.That(s.PinchEntryCount,Is.EqualTo(1));
        }
        [Test]
        public void Quarter_charge_survives_one_miss_and_bursts_at_the_automatic_stop()
        {
            var c=Chart(); var s=Session(c); s.Step(At(c,46),Trace(c,missMask:2).ToArray());
            Assert.That(s.WatchLevel,Is.EqualTo(0.75));
            var watch=new PocketWatchPresentation(); watch.Sample(At(c,47),47,s); watch.Sample(At(c,47.9),47.9,s);
            s.Step(At(c,48),Array.Empty<PointerEvent>());
            var burst=watch.Sample(At(c,48),48,s);
            Assert.That(s.WatchLevel,Is.Zero); Assert.That(burst.Level,Is.EqualTo(1)); Assert.That(burst.Burst,Is.EqualTo(1));
            Assert.That(burst.ChargeFlash,Is.False); Assert.That(s.LastChargeTime,Is.EqualTo(double.NegativeInfinity));
        }
        [Test]
        public void Twelve_food_plates_stay_above_the_palm_and_inside_the_top_edge_even_bending()
        {
            double palmY=TowerPresentation.ImagePoint(960,TowerPresentation.CenterY(949,600,1024,960),600,1024,660,645,false).y;
            double gap=RhythmConfig.TowerGap(12);
            Assert.That(gap*11,Is.EqualTo(360).Within(1e-8));
            // Conservative full-canvas radius around the renderer's food anchor, at any angle.
            double extent=Math.Sqrt(599*599+775*775)*150/905;
            for(int i=0;i<12;i++)
            {
                var offset=TowerPresentation.PlateOffset(i,12,1,150,gap);
                Assert.That(palmY+offset.y-extent,Is.GreaterThan(0));
            }
            Assert.That(TowerPresentation.PlateOffset(0,12,1,150,gap),Is.EqualTo((0.0,0.0)));
        }
        [TestCase(5,true)] [TestCase(8,false)] [TestCase(12,true)]
        public void Tracked_tower_bends_to_forty_percent_in_both_directions(int plates,bool left)
        {
            var c=Chart(plates,left); var s=Session(c); var t=s.Towers[0];
            s.Step(At(c,46),Trace(c).ToArray());
            double period=RhythmConfig.TowerWave(plates).period;
            double facing=left ? 1 : -1;
            Assert.That(t.Tilt(At(c,42)),Is.EqualTo(facing*0.4).Within(1e-8));
            Assert.That(t.Tilt(At(c,42+period/2)),Is.EqualTo(-facing*0.4).Within(1e-8));
            Assert.That(t.Tilt(At(c,42+period)),Is.EqualTo(facing*0.4).Within(1e-8));
        }
        [Test]
        public void Tilt_takes_one_beat_to_lean_and_half_a_beat_to_recover_and_keeps_past_values()
        {
            var c=Chart(); var s=Session(c); var t=s.Towers[0];
            s.Step(At(c,43),Array.Empty<PointerEvent>());
            Assert.That(t.Tilt(At(c,43)),Is.EqualTo(1).Within(1e-8));
            double past=t.Tilt(At(c,42.5));
            s.Step(At(c,43.5),Trace(c).Where(e=>e.Time>=At(c,43) && e.Time<=At(c,43.5)).ToArray());
            Assert.That(t.Tilt(At(c,43.5)),Is.EqualTo(0.4*Math.Cos(2*Math.PI*1.5/4)).Within(1e-8));
            Assert.That(t.Tilt(At(c,42.5)),Is.EqualTo(past));
        }
    }
}

namespace Sakuya.Rhythm.Tests
{
    public sealed class MoveIsolationTests
    {
        private static ChartData Chart() => new ChartData { lengthBeats=100, tempos=new[] {new TempoPoint {bpm=120}},
            events=new[] {new ChartEvent {beat=2,kind="dish",x=500,y=400}, new ChartEvent {beat=90,kind="dish",x=1400,y=400}} };
        private static double At(ChartData c,double b) => BeatMath.BeatToSeconds(c,b);
        private static void Input(RhythmSession s,double time,PointerPhase phase,double x=0,double y=0) =>
            s.Step(time,new[] {new PointerEvent(1,phase,x,y,time)});
        private static RhythmSession Charged(ChartData c)
        { var s=new RhythmSession(c,42,1); Input(s,s.Notes[0].CloseTime,PointerPhase.Down,500,400); return s; }
        [Test]
        public void Move_does_not_hit_any_pending_dish_or_start_cirno()
        {
            var c=Chart(); c.events=new[] {new ChartEvent {beat=2,kind="dish",x=500,y=400},new ChartEvent {beat=4,kind="cirno"}};
            var s=new RhythmSession(c,42);
            foreach(var n in s.Notes)
            {
                Input(s,n.CloseTime,PointerPhase.Move,n.X,n.Y);
                Assert.That(n.Status,Is.EqualTo(NoteStatus.Pending));
            }
            Assert.That(s.Score,Is.Zero); Assert.That(s.TakeEvents().All(e=>e.Result==Judgement.Miss && e.Kind==JudgeEventKind.Completed),Is.True);
        }
        [Test]
        public void Move_during_cirno_hold_changes_neither_completion_nor_score()
        {
            var c=Chart(); c.events=new[] {new ChartEvent {beat=2,kind="cirno"}};
            var a=new RhythmSession(c,42); var b=new RhythmSession(c,42); var n=a.Notes[0];
            foreach(var s in new[] {a,b}) Input(s,n.CloseTime,PointerPhase.Down,n.X,n.Y);
            Input(a,n.CloseTime+n.HoldSeconds/2,PointerPhase.Move,0,0);
            foreach(var s in new[] {a,b}) s.Step(n.CloseTime+n.HoldSeconds,Array.Empty<PointerEvent>());
            Assert.That(a.Notes[0].Status,Is.EqualTo(NoteStatus.Hit)); Assert.That(a.Score,Is.EqualTo(b.Score));
            Assert.That(a.TakeEvents().Select(e=>(e.Result,e.Kind)),Is.EqualTo(b.TakeEvents().Select(e=>(e.Result,e.Kind))));
        }
        [TestCase(false)] [TestCase(true)]
        public void Move_does_not_trigger_now_or_collect_tidy(bool large)
        {
            var c=Chart(); if(large) { c.fevers=new[] {new FeverSection {beat=24}}; c.events[0].beat=16; }
            var s=Charged(c); double target=large ? 24 : 4;
            Input(s,At(c,target),PointerPhase.Move);
            Assert.That(s.TimeStops,Is.Empty); Assert.That(s.PendingTimeStop,Is.Not.Null);
            Input(s,At(c,target+0.1),PointerPhase.Down);
            var stop=s.TimeStops.Single(); int score=s.Score;
            if(large)
            {
                double time=stop.CutInEndTime+0.1; var pos=stop.Feast!.AirPosition(0,time);
                Input(s,time,PointerPhase.Move,pos.x,pos.y);
                Assert.That(s.Knives,Is.Empty);
            }
            else
            {
                double time=At(c,target+0.5); var pos=stop.Tidy!.AirPosition(0,time);
                Input(s,time,PointerPhase.Move,pos.x,pos.y);
                Assert.That(stop.Tidy.CollectedCount,Is.Zero);
            }
            Assert.That(s.Score,Is.EqualTo(score));
        }
        [Test]
        public void Segment_end_taps_cannot_replace_a_trace()
        {
            var c=MeilingTowerTests.Chart(); var s=MeilingTowerTests.Session(c); var t=s.Towers[0];
            s.Step(MeilingTowerTests.At(c,46),t.Notes.SelectMany(n=>new[] {
                new PointerEvent(1,PointerPhase.Down,n.X,n.Y,n.CloseTime),
                new PointerEvent(1,PointerPhase.Up,n.X,n.Y,n.CloseTime+0.001) }).ToArray());
            Assert.That(t.State,Is.EqualTo(MeilingTowerState.Collapsed));
            Assert.That(s.PerfectCount,Is.EqualTo(1)); Assert.That(s.MissCount,Is.EqualTo(2));
        }
    }
}
