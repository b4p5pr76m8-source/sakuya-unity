#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MeilingFinaleTests
    {
        private static ChartData Chart(params TowerSection[] towers) => new ChartData {
            lengthBeats=284, offsetSeconds=0.119, tempos=new[] { new TempoPoint {bpm=143} },
            towers=towers, meilingFinale=new MeilingFinaleSection {beat=234} };
        private static double At(ChartData c,double beat) => BeatMath.BeatToSeconds(c,beat);
        private static RhythmSession Session(ChartData c) => new RhythmSession(c,42,NightCatalog.All[1]);
        private static readonly PointerEvent[] None=Array.Empty<PointerEvent>();
        // A finger that follows the ring, a fixed time behind it and lifted between techniques.
        private static PointerEvent[] Trace(ChartData c,double late=0,int skip=-1,int skipAlso=-1)
        {
            var f=Session(c).KungFu!; var result=new List<PointerEvent>();
            foreach(var t in f.Techniques)
            {
                if(t.Index==skip || t.Index==skipAlso) continue;
                int steps=200;
                for(int i=0;i<=steps;i++)
                {
                    double time=t.StartTime+(t.EndTime-t.StartTime)*i/steps;
                    var p=f.TargetAt(t.Index,time-late);
                    result.Add(new PointerEvent(1,i==0 ? PointerPhase.Down : PointerPhase.Move,p.x,p.y,time));
                }
                result.Add(new PointerEvent(1,PointerPhase.Up,0,0,t.EndTime+0.01));
            }
            return result.ToArray();
        }
        private static RhythmSession Play(ChartData c,PointerEvent[] inputs,double end=284)
        { var s=Session(c); s.Step(At(c,end),inputs); return s; }

        [Test]
        public void Untouched_finale_still_gathers_all_sixteen_before_the_pose()
        {
            var c=Chart(); var s=Play(c,None); var f=s.KungFu!;
            Assert.That(f.Foods.All(x=>x.CatchTime<=f.ClimaxTime && !x.Supported),Is.True);
            Assert.That(s.Score,Is.EqualTo(16*50+800));
            foreach(var x in f.Foods.Take(15))
                Assert.That(BeatMath.SecondsToBeat(c,x.CatchTime),Is.EqualTo(BeatMath.SecondsToBeat(c,x.PassTime)+0.5).Within(1e-6));
            Assert.That(Enumerable.Range(0,3).Select(i=>f.Foods.Count(x=>x.Stack==i)),Is.EqualTo(new[]{6,5,5}));
            Assert.That(f.PressTime,Is.EqualTo(At(c,236)));
            Assert.That(s.TakeFinaleEvents().Select(e=>e.Kind).Distinct(),
                Is.EqualTo(new[]{FinaleEventKind.Now,FinaleEventKind.SelfCaught,FinaleEventKind.Climax}));
            Assert.That(s.TakeFinaleEvents(),Is.Empty);
        }
        [TestCase(0.0)] [TestCase(0.1)]
        public void Following_exactly_or_a_tenth_second_behind_supports_everything(double late)
        {
            var c=Chart(); var s=Play(c,Trace(c,late)); var f=s.KungFu!;
            Assert.That(f.SupportedCount,Is.EqualTo(16)); Assert.That(s.Score,Is.EqualTo(16*200+800));
            Assert.That(f.Techniques.All(t=>t.AllCaughtTime==t.EndTime),Is.True);
            Assert.That(f.Techniques.Select(t=>t.Samples.Count),Is.EqualTo(new[]{24,24,24,32}));
            Assert.That(s.TakeFinaleEvents().Count(e=>e.Kind==FinaleEventKind.AllCaught),Is.EqualTo(4));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Missing_one_technique_only_costs_its_four_plates(int technique)
        {
            var c=Chart(); var s=Play(c,Trace(c,0,technique)); var f=s.KungFu!;
            Assert.That(f.Foods.Where(x=>!x.Supported).Select(x=>x.Technique),Is.EqualTo(Enumerable.Repeat(technique,4)));
            Assert.That(s.Score,Is.EqualTo(12*200+4*50+800));
            Assert.That(double.IsPositiveInfinity(f.Techniques[technique].AllCaughtTime),Is.True);
        }
        [TestCase(234.0)] [TestCase(235.9)] [TestCase(0.0)]
        public void Press_time_changes_only_the_cut_in(double beat)
        {
            var c=Chart(); var inputs=Trace(c).ToList();
            if(beat>0) inputs.Insert(0,new PointerEvent(7,PointerPhase.Down,900,500,At(c,beat)));
            var f=Play(c,inputs.ToArray()).KungFu!;
            double press=beat>0 ? At(c,beat) : At(c,236);
            Assert.That(f.PressTime,Is.EqualTo(press)); Assert.That(f.IsCutIn(press),Is.True);
            Assert.That(f.IsCutIn(At(c,238)-1e-6),Is.True); Assert.That(f.IsCutIn(At(c,238)),Is.False);
            Assert.That(f.Techniques[0].StartTime,Is.EqualTo(At(c,240))); Assert.That(f.SupportedCount,Is.EqualTo(16));
        }
        [Test]
        public void The_pressing_finger_can_stay_down_and_trace()
        {
            var c=Chart(); var inputs=Trace(c);
            inputs[0]=new PointerEvent(1,PointerPhase.Move,inputs[0].X,inputs[0].Y,inputs[0].Time);
            var s=Play(c,new[]{new PointerEvent(1,PointerPhase.Down,300,860,At(c,234.5))}.Concat(inputs).ToArray());
            Assert.That(s.KungFu!.SupportedCount,Is.EqualTo(16));
        }
        [Test]
        public void Bonus_counts_supported_towers_and_combo_accuracy_and_stops_stay_put()
        {
            var towers=new[]{40.0,108,160}.Select((b,i)=>new TowerSection{beat=b,plates=new[]{5,8,12}[i],fromLeft=i!=1}).ToArray();
            for(int supported=0;supported<=3;supported++)
            {
                var c=Chart(towers); var probe=Session(c);
                var inputs=probe.Towers.Take(supported).SelectMany(t=>Enumerable.Range(0,33).Select(i=>{
                    double time=At(c,t.Beat+2+i/8.0); var p=t.TargetAt(time);
                    return new PointerEvent(1,i==0 ? PointerPhase.Down : PointerPhase.Move,p.x,p.y,time); })).ToArray();
                var s=Session(c); s.Step(At(c,217.9),inputs);
                Assert.That(s.Failed,Is.False);
                var before=(s.Combo,s.MaxCombo,s.Accuracy,s.MissCount,s.TimeStopCount,s.PerfectCount); int mood=s.Mood,score=s.Score;
                s.Step(At(c,284),Trace(c));
                Assert.That((s.Combo,s.MaxCombo,s.Accuracy,s.MissCount,s.TimeStopCount,s.PerfectCount),Is.EqualTo(before));
                Assert.That(s.KungFu!.Bonus,Is.EqualTo(800*(1+supported)));
                Assert.That(s.Score,Is.EqualTo(score+3200+800*(1+supported)));
                Assert.That(s.Mood,Is.EqualTo(Math.Min(100,mood+30)));
                Assert.That(s.TimeStopCount,Is.EqualTo(supported)); Assert.That(s.Knives,Is.Empty);
            }
        }
        [Test]
        public void Failed_song_has_neither_finale_nor_bow()
        {
            var c=Chart(); c.events=Enumerable.Range(16,40).Select(i=>new ChartEvent{beat=i,kind="dish",x=400,y=300}).ToArray();
            var s=Play(c,None);
            Assert.That(s.Failed,Is.True); Assert.That(s.TakeFinaleEvents(),Is.Empty);
            Assert.That(double.IsPositiveInfinity(s.BowStartTime),Is.True); Assert.That(s.KungFu!.IsPressed,Is.False);
        }
        [TestCase(1)] [TestCase(7)] [TestCase(60)]
        public void Frame_division_does_not_change_the_result(int framesPerBeat)
        {
            var c=Chart(); var inputs=Trace(c,0.12,1); var whole=Play(c,inputs); var s=Session(c); int next=0;
            for(int i=1;i<=284*framesPerBeat;i++)
            {
                double time=At(c,i/(double)framesPerBeat); var batch=new List<PointerEvent>();
                while(next<inputs.Length && inputs[next].Time<=time) batch.Add(inputs[next++]);
                s.Step(time,batch);
            }
            Assert.That(s.Score,Is.EqualTo(whole.Score));
            Assert.That(s.KungFu!.Foods.Select(x=>(x.CatchTime,x.Supported,x.Order)),Is.EqualTo(whole.KungFu!.Foods.Select(x=>(x.CatchTime,x.Supported,x.Order))));
            Assert.That(s.KungFu.Techniques.SelectMany(t=>t.Samples),Is.EqualTo(whole.KungFu.Techniques.SelectMany(t=>t.Samples)));
        }
        [Test]
        public void Paths_run_at_constant_speed_through_the_given_shapes()
        {
            var f=Session(Chart()).KungFu!;
            var ends=new[]{((330.0,880.0),(560.0,290.0)),((1370.0,290.0),(1400.0,880.0)),((540.0,300.0),(240.0,740.0)),((960.0,930.0),(960.0,930.0))};
            foreach(var t in f.Techniques)
            {
                var p=t.PathPoints; var (a,b)=ends[t.Index];
                Assert.That(p[0].x,Is.EqualTo(a.Item1).Within(0.01)); Assert.That(p[0].y,Is.EqualTo(a.Item2).Within(0.01));
                Assert.That(p[192].x,Is.EqualTo(b.Item1).Within(0.01)); Assert.That(p[192].y,Is.EqualTo(b.Item2).Within(0.01));
                var steps=Enumerable.Range(0,192).Select(i=>Math.Sqrt(Math.Pow(p[i+1].x-p[i].x,2)+Math.Pow(p[i+1].y-p[i].y,2))).ToArray();
                // Corners shorten a chord, never lengthen it.
                Assert.That(steps.Max(),Is.LessThan(steps.OrderBy(x=>x).ElementAt(96)*1.01));
            }
            var circle=f.Techniques[3];
            Assert.That(circle.PointAt(0.25).x,Is.EqualTo(610).Within(3)); Assert.That(circle.PointAt(0.5).y,Is.EqualTo(270).Within(3));
        }
        [Test]
        public void Schedule_and_poses_follow_the_spec()
        {
            var c=Chart(); var s=Play(c,None); var f=s.KungFu!;
            Assert.That(f.PoseAt(At(c,217.9)),Is.EqualTo(FinalePose.Hidden)); Assert.That(f.PoseAt(At(c,218.1)),Is.EqualTo(FinalePose.Carry));
            Assert.That(f.X(At(c,226)),Is.EqualTo(560).Within(1e-6)); Assert.That(f.PoseAt(At(c,226.1)),Is.EqualTo(FinalePose.Trip));
            Assert.That(f.PoseAt(At(c,238.1)),Is.EqualTo(FinalePose.KungFu)); Assert.That(f.PoseAt(At(c,264.1)),Is.EqualTo(FinalePose.Empty));
            Assert.That(f.SakuyaServing(At(c,270)),Is.True); Assert.That(f.PoseAt(At(c,272.1)),Is.EqualTo(FinalePose.Hidden));
            Assert.That(s.BowStartTime,Is.EqualTo(At(c,272))); Assert.That(f.BowTime,Is.EqualTo(s.BowStartTime));
            Assert.That(f.WatchLevel(At(c,233.4)),Is.EqualTo(0.75)); Assert.That(f.WatchLevel(At(c,233.6)),Is.EqualTo(1));
            Assert.That(f.WatchLevel(At(c,236.1)),Is.Zero);
            Assert.That(f.Facing(At(c,243))==1 && Math.Abs(f.Facing(At(c,246))+1)<1e-9 && Math.Abs(f.Facing(At(c,249))-1)<1e-9,Is.True);
            Assert.That(f.PathAlpha(0,At(c,239)),Is.EqualTo(1)); Assert.That(f.PathAlpha(1,At(c,242.6)),Is.EqualTo(0.5));
            Assert.That(f.PathAlpha(1,At(c,244)),Is.EqualTo(1)); Assert.That(f.PathVisible(0,At(c,244)),Is.False);
            Assert.That(s.IsRecoverySmile(At(c,265)),Is.True); Assert.That(s.LastRecoveryAmount,Is.EqualTo(30));
        }
        [Test]
        public void Every_plate_moves_without_jumping_and_twelve_stay_on_the_table()
        {
            var c=Chart(); var f=Play(c,Trace(c,0,2)).KungFu!; const double step=0.002;
            for(int i=0;i<16;i++)
            {
                var old=f.FoodAt(i,f.EnterTime);
                for(double time=f.EnterTime+step;time<f.BowTime;time+=step)
                {
                    var now=f.FoodAt(i,time);
                    if(now.Place!=FinaleFoodPlace.Gone && old.Place!=FinaleFoodPlace.Gone)
                        Assert.That(Math.Sqrt(Math.Pow(now.X-old.X,2)+Math.Pow(now.Y-old.Y,2)),Is.LessThan(45),i+" at "+BeatMath.SecondsToBeat(c,time));
                    old=now;
                }
                if(f.Foods[i].Technique!=3) Assert.That(f.Foods[i].AirPlace.x<960,Is.EqualTo(f.Foods[i].Technique!=1));
            }
            var table=Enumerable.Range(0,16).Select(i=>f.FoodAt(i,At(c,283))).Where(x=>x.Place==FinaleFoodPlace.Table).ToArray();
            Assert.That(table.Select(x=>(x.X,x.Y)),Is.EquivalentTo(RhythmConfig.FeastTablePlaces));
        }
        [Test]
        public void First_night_and_charts_without_the_section_have_no_finale()
        {
            var c=Chart(); c.meilingFinale=null; Assert.That(Session(c).KungFu,Is.Null);
            c.meilingFinale=new MeilingFinaleSection(); Assert.That(Session(c).KungFu,Is.Null);
            Assert.That(Play(c,None).BowStartTime,Is.EqualTo(At(c,272)));
        }
    }
}
