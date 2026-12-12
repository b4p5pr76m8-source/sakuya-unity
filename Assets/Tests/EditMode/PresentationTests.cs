#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using Sakuya.Presentation;
namespace Sakuya.Tests
{
    public sealed class PresentationTests
    {
        private static readonly GestureFrame Idle=new GestureFrame();
        private static GameState Play() { var s=GameState.CreateState();s.Screen=Screen.Play;return s; }
        private static GameState SunAt(double impact)
        { var s=Sun.SpawnSun(Play());var t=(SunTrouble)s.Troubles[0];t.Status=TroubleStatus.Active;t.Progress=1-impact/Config.SunOpenTime;return s; }
        private static (GameState before,GameState after) Repairs()
        {
            var before=Sun.SpawnSun(Dish.SpawnDish(Play(),2));before.Mode=TimeMode.Stopped;foreach(var t in before.Troubles) t.Status=TroubleStatus.Active;
            var after=before.Clone();foreach(var t in after.Troubles) { t.Status=TroubleStatus.Resolved;if(t is DishTrouble d) for(int i=0;i<d.Plates.Count;i++) { var p=d.Plates[i];p.Status=PlateStatus.Saved;p.Slot=i;p.X=Config.Layout.Slots[i].X;p.Y=Config.Layout.Slots[i].Y; } }
            return (before,after);
        }
        [Test] public void BrinkThresholdsAndEightHzBlinkAreIndependentOfScoring()
        {
            Assert.That(Feedback.ImpactStage(double.PositiveInfinity),Is.EqualTo(Judge.Normal));Assert.That(Feedback.ImpactStage(Config.ShoshaThreshold+.001),Is.EqualTo(Judge.Normal));
            Assert.That(Feedback.ImpactStage(Config.ShoshaThreshold),Is.EqualTo(Judge.Shosha));Assert.That(Feedback.ImpactStage(Config.PerfectThreshold+.001),Is.EqualTo(Judge.Shosha));Assert.That(Feedback.ImpactStage(Config.PerfectThreshold),Is.EqualTo(Judge.Perfect));
            var black=Feedback.ShadowStyle(2,0);Assert.That(black.Color,Is.EqualTo(Config.Fx.Brink.ShadowBlack));Assert.That(black.Alpha,Is.EqualTo(1));Assert.That(black.Radius,Is.EqualTo(16));
            var red=Feedback.ShadowStyle(Config.ShoshaThreshold,0);Assert.That(red.Color,Is.EqualTo(Config.Fx.Brink.ShadowRed));Assert.That(red.Radius,Is.EqualTo(16));
            var perfect=Feedback.ShadowStyle(Config.PerfectThreshold,0);Assert.That(perfect.Color,Is.EqualTo(Config.Fx.Brink.Red));Assert.That(perfect.Alpha,Is.EqualTo(.9));Assert.That(perfect.Radius,Is.EqualTo(22));
            Assert.That(Feedback.BlinkAlpha(1/Config.Fx.Brink.BlinkHz/2),Is.EqualTo(.4));Assert.That(Feedback.BlinkAlpha(1/Config.Fx.Brink.BlinkHz),Is.EqualTo(.9));Assert.That(Scoring.JudgeImpact(Config.PerfectThreshold),Is.EqualTo(Judge.Shosha));
        }
        [Test] public void PerfectStopUsesActiveShortestImpactWithoutMutatingState()
        {
            var s=Dish.SpawnDish(SunAt(1),2);var d=s.Troubles.OfType<DishTrouble>().Single();d.Status=TroubleStatus.Active;
            d.Plates[0].Y=499;d.Plates[0].Vy=0;d.Plates[1].Y=100;d.Plates[1].Vy=0;var snapshot=s.Clone();
            Assert.That(Feedback.PerfectTiming(s),Is.True);var stop=s.Clone();stop.Mode=TimeMode.Stopped;stop=Scoring.BeginStop(stop);
            Assert.That(Feedback.Events(s,stop).PerfectStop,Is.True);Assert.That(Feedback.Events(stop,stop).PerfectStop,Is.False);
            var result=stop.Clone();result.Screen=Screen.Result;Assert.That(Feedback.Events(s,result).PerfectStop,Is.False);
            result=stop.Clone();result.Mode=TimeMode.Normal;Assert.That(Feedback.Events(s,result).PerfectStop,Is.False);
            var warnings=s.Clone();foreach(var t in warnings.Troubles) t.Status=TroubleStatus.Warning;Assert.That(Feedback.PerfectTiming(warnings),Is.False);
            Assert.That(Feedback.PerfectTiming(SunAt(.2)),Is.True);Assert.That(Feedback.PerfectTiming(SunAt(.5)),Is.False);Assert.That(Feedback.PerfectTiming(Play()),Is.False);
            Assert.That(d.Plates[0].Y,Is.EqualTo(snapshot.Troubles.OfType<DishTrouble>().Single().Plates[0].Y));Assert.That(s.RngSeed,Is.EqualTo(snapshot.RngSeed));
        }
        [Test] public void WarningsOnlyOnNewWarningDuringPlay()
        {
            var before=Play();var after=Dish.SpawnDish(Sun.SpawnSun(before),2);Assert.That(Feedback.Events(before,after).Warnings.Count,Is.EqualTo(2));Assert.That(Feedback.Events(after,after).Warnings,Is.Empty);
            var active=after.Clone();foreach(var t in active.Troubles) t.Status=TroubleStatus.Active;Assert.That(Feedback.Events(after,active).Warnings,Is.Empty);Assert.That(Feedback.Events(before,active).Warnings,Is.Empty);
            var title=before.Clone();title.Screen=Screen.Title;Assert.That(Feedback.Events(title,after).Warnings,Is.Empty);var result=after.Clone();result.Screen=Screen.Result;Assert.That(Feedback.Events(before,result).Warnings,Is.Empty);
        }
        [Test] public void PerfectRingFlashMessageRibbonExpireAndRestartResets()
        {
            var before=SunAt(.2);var stopped=before.Clone();stopped.Mode=TimeMode.Stopped;stopped=Scoring.BeginStop(stopped);var fx=new Effects();fx.Observe(before,stopped,Idle,0);
            Assert.That(fx.PerfectRing,Is.True);Assert.That(fx.Flash,Is.Zero);Assert.That(fx.PerfectMessage,Is.Zero);
            var ready=stopped.Clone();ready.StopElapsed=Config.CutinTime;fx.Observe(stopped,ready,Idle,Config.CutinTime);Assert.That(fx.Flash,Is.EqualTo(Config.Fx.Brink.FlashTime));Assert.That(fx.PerfectMessage,Is.EqualTo(Config.Fx.Brink.MessageTime));
            var done=ready.Clone();done.Troubles[0].Status=TroubleStatus.Resolved;done=Scoring.ScoreResolved(ready,done);fx.Observe(ready,done,Idle,Config.Fx.Brink.FlashTime);Assert.That(fx.Flash,Is.Zero);Assert.That(fx.Ribbons[0].Judge,Is.EqualTo(Judge.Perfect));Assert.That(fx.Ribbons[0].Remaining,Is.EqualTo(Config.Fx.Brink.RibbonTime));
            fx.Observe(done,done,Idle,Config.Fx.Brink.MessageTime);Assert.That(fx.PerfectMessage,Is.Zero);Assert.That(fx.Ribbons.Count,Is.EqualTo(1));fx.Observe(done,done,Idle,Config.Fx.Brink.RibbonTime);Assert.That(fx.Ribbons,Is.Empty);
            var result=done.Clone();result.Screen=Screen.Result;fx.Observe(result,Play(),Idle,0);Assert.That(fx.PerfectRing,Is.False);var plain=Play();plain.Mode=TimeMode.Stopped;fx.Observe(Play(),plain,Idle,0);Assert.That(fx.Flash,Is.Zero);Assert.That(fx.PerfectMessage,Is.Zero);
        }
        [Test] public void SavesAndCurtainEmitOnceAndParticlesExpireWithoutMutation()
        {
            var (before,after)=Repairs();var e=Feedback.Events(before,after);Assert.That(e.Plates,Is.EqualTo(Config.Layout.Slots.Take(2).Select(p=>new Point(p.X,p.Y))));Assert.That(e.Curtains.Count,Is.EqualTo(1));Assert.That(Feedback.Events(after,after).Plates,Is.Empty);Assert.That(Feedback.Events(after,after).Curtains,Is.Empty);
            var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.Particles.Count,Is.EqualTo(3));fx.Observe(after,after,Idle,Config.Fx.ParticleTime);Assert.That(fx.Particles,Is.Empty);Assert.That(before.Troubles[0].Status,Is.EqualTo(TroubleStatus.Active));
        }
        [Test] public void BrokenInitialAndScreenChangesDoNotEmitSaveEvents()
        {
            var (before,after)=Repairs();Assert.That(Feedback.Events(Play(),after).Plates,Is.Empty);Assert.That(Feedback.Events(Play(),after).Curtains,Is.Empty);Assert.That(Feedback.Events(before,before).Plates,Is.Empty);
            var result=after.Clone();result.Screen=Screen.Result;Assert.That(Feedback.Events(before,result).Plates,Is.Empty);
            var broken=before.Clone();foreach(var t in broken.Troubles) { t.Status=TroubleStatus.Failed;if(t is DishTrouble d) foreach(var p in d.Plates) p.Status=PlateStatus.Broken; }
            Assert.That(Feedback.Events(before,broken).Plates,Is.Empty);Assert.That(Feedback.Events(before,broken).Curtains,Is.Empty);
        }
        [Test] public void ResumeGainOnlyUsesActualSettlementAndExpires()
        {
            var s=Play();s.Mode=TimeMode.Stopped;s.Score=200;var before=Scoring.BeginStop(s);before.StopSession!.Points=400;before.StopSession.Resolved.Add(new ResolvedTrouble { TroubleId="a",Judge=Judge.Perfect });before.StopSession.Resolved.Add(new ResolvedTrouble { TroubleId="b",Judge=Judge.Normal });
            var after=Scoring.SettleStop(before);after.Mode=TimeMode.Normal;Assert.That(Feedback.Events(before,after).Gain,Is.EqualTo(600));Assert.That(Feedback.Events(after,after).Gain,Is.Zero);
            var noSession=before.Clone();noSession.StopSession=null;Assert.That(Feedback.Events(noSession,after).Gain,Is.Zero);var result=after.Clone();result.Screen=Screen.Result;Assert.That(Feedback.Events(before,result).Gain,Is.Zero);
            var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.Gain,Is.EqualTo(600));fx.Observe(after,after,Idle,Config.Fx.GainTime);Assert.That(fx.GainRemaining,Is.Zero);
        }
        [Test] public void MonochromeFadesContinuouslyOnPartialResume()
        {
            var before=Play();var stopped=before.Clone();stopped.Mode=TimeMode.Stopped;stopped.StopElapsed=Config.Cutin.ExitTime+Config.Fx.StopFadeTime/2;var fx=new Effects();fx.Observe(before,stopped,Idle,Config.Fx.StopFadeTime/2);Assert.That(fx.Monochrome,Is.EqualTo(.5).Within(1e-9));Assert.That(fx.Ring,Is.EqualTo(Config.Fx.RingTime));
            fx.Observe(stopped,before,Idle,Config.Fx.ResumeFadeTime/4);Assert.That(fx.Monochrome,Is.EqualTo(.25).Within(1e-9));fx.Observe(before,before,Idle,Config.Fx.RingTime);Assert.That(fx.Monochrome,Is.Zero);Assert.That(fx.Ring,Is.Zero);
            stopped.StopElapsed=Config.Cutin.ExitTime+Config.Fx.StopFadeTime;fx.Observe(before,stopped,Idle,Config.Fx.StopFadeTime);Assert.That(fx.Monochrome,Is.EqualTo(1).Within(1e-9));fx.Observe(stopped,before,Idle,Config.Fx.ResumeFadeTime);Assert.That(fx.Monochrome,Is.Zero);
        }
        [Test] public void ScoreCountsFromCurrentDisplayedValueAndResetsOnNewPlay()
        {
            var before=Play();var after=before.Clone();after.Score=100;var fx=new Effects();fx.Observe(before,after,Idle,.2);Assert.That(fx.DisplayedScore,Is.EqualTo(50));var more=after.Clone();more.Score=250;fx.Observe(after,more,Idle,.2);Assert.That(fx.DisplayedScore,Is.EqualTo(150));fx.Observe(more,more,Idle,.2);Assert.That(fx.DisplayedScore,Is.EqualTo(250));fx.Observe(more,Play(),Idle,0);Assert.That(fx.DisplayedScore,Is.EqualTo(250));var result=more.Clone();result.Screen=Screen.Result;fx.Observe(result,Play(),Idle,0);Assert.That(fx.DisplayedScore,Is.Zero);Assert.That(fx.Particles,Is.Empty);Assert.That(fx.GainRemaining,Is.Zero);
        }
        [Test] public void PitchIncreasesBySemitoneAndCapsAtTwelve()
        { Assert.That(Feedback.PlatePitch(0),Is.EqualTo(1));Assert.That(Feedback.PlatePitch(1),Is.EqualTo(Math.Pow(2,1/Config.Sound.Semitones)));Assert.That(Feedback.PlatePitch(12),Is.EqualTo(2));Assert.That(Feedback.PlatePitch(13),Is.EqualTo(2)); }
        [Test] public void FadeStartsAtCutinExitAndCompletesDuringDash()
        {
            var before=Play();var stop=before.Clone();stop.Mode=TimeMode.Stopped;stop.StopElapsed=Config.Cutin.ExitTime;var fx=new Effects();fx.Observe(before,stop,Idle,Config.Cutin.ExitTime);Assert.That(fx.Monochrome,Is.Zero);
            var ready=stop.Clone();ready.StopElapsed=Config.CutinTime;fx.Observe(stop,ready,Idle,Config.CutinTime-Config.Cutin.ExitTime);Assert.That(fx.Monochrome,Is.EqualTo((Config.CutinTime-Config.Cutin.ExitTime)/Config.Fx.StopFadeTime).Within(1e-9));var dash=ready.Clone();dash.Dash=new Dash {Elapsed=.1,Duration=.2};fx.Observe(ready,dash,Idle,.1);Assert.That(fx.Monochrome,Is.EqualTo(1).Within(1e-9));
        }
        [Test] public void DashSparksSampleEveryPointAndSurviveLineRemoval()
        {
            var before=DashState(.2);before.Stroke=new List<Point>{new Point(100,200),new Point(300,200)};var after=before.Clone();after.Dash!.Elapsed=Config.StrokeDraw.SparkInterval*2;var fx=new Effects();fx.Observe(before,after,Idle,after.Dash.Elapsed);Assert.That(fx.DashSparks.Count,Is.EqualTo(Config.StrokeDraw.SparkCount*2));Assert.That(fx.DashSparks[0].X,Is.EqualTo(130).Within(1e-9));Assert.That(fx.DashSparks[2].X,Is.EqualTo(160).Within(1e-9));Assert.That(fx.DashSparks.All(p=>p.Y==200),Is.True);
            var done=Play();fx.Observe(after,done,Idle,.2-after.Dash.Elapsed);Assert.That(fx.DashSparks.Count,Is.GreaterThan(0));fx.Observe(done,done,Idle,Config.StrokeDraw.SparkTime);Assert.That(fx.DashSparks,Is.Empty);
        }
        [Test] public void WindParticlesEmitPerClickOnClockRimAndExpire()
        {
            var before=Play();var after=before.Clone();after.WindDegrees=Config.WindClickDegrees*3;var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.WindParticles.Count,Is.EqualTo(3*Config.WindDraw.ParticleCount));foreach(var p in fx.WindParticles) Assert.That(ViewMath.Distance(p.Position,new Point(Config.Layout.Clock.X,Config.Layout.Clock.Y)),Is.EqualTo(Config.Layout.Clock.Radius).Within(1e-9));fx.Observe(after,after,Idle,0);Assert.That(fx.WindParticles.Count,Is.EqualTo(3*Config.WindDraw.ParticleCount));fx.Observe(after,after,Idle,Config.WindDraw.ParticleTime);Assert.That(fx.WindParticles,Is.Empty);before.Screen=Screen.Title;fx.Observe(before,after,Idle,0);Assert.That(fx.WindParticles,Is.Empty);
        }
        [Test] public void RingFlashAndMessageReturnNumericGeometry()
        {
            var e=new Effects { Ring=Config.Fx.RingTime,PerfectRing=true,Flash=Config.Fx.Brink.FlashTime,PerfectMessage=Config.Fx.Brink.MessageTime,GainRemaining=Config.Fx.GainTime };
            var ring=Visuals.StopRing(e);Assert.That(ring.Position.X,Is.EqualTo(302).Within(1e-9));Assert.That(ring.Position.Y,Is.EqualTo(574).Within(1e-9));Assert.That(ring.Radius,Is.Zero);Assert.That(ring.Width,Is.EqualTo(12));Assert.That(ring.Color.A,Is.EqualTo(.8));Assert.That(Visuals.FlashAlpha(e),Is.EqualTo(.5));Assert.That(Visuals.MessageScale(e),Is.EqualTo(1.3));Assert.That(Visuals.GainPosition(e).X,Is.EqualTo(292).Within(1e-9));Assert.That(Visuals.GainPosition(e).Y,Is.EqualTo(58).Within(1e-9));
            e.Ring=0;e.PerfectMessage=Config.Fx.Brink.MessageTime-Config.Fx.Brink.ShrinkTime;e.GainRemaining=0;ring=Visuals.StopRing(e);Assert.That(ring.Radius,Is.EqualTo(420));Assert.That(ring.Width,Is.EqualTo(2));Assert.That(ring.Color.A,Is.Zero);Assert.That(Visuals.MessageScale(e),Is.EqualTo(1).Within(1e-9));Assert.That(Visuals.GainPosition(e).Y,Is.EqualTo(42));
        }
        [Test] public void ShadowRgbaPreservesBlackRedAndBlinkOpacity()
        {
            var black=Feedback.ShadowStyle(2,0).Tint;Assert.That(new[]{black.R,black.G,black.B,black.A},Is.EqualTo(new[]{0d,0d,0d,.35}));
            var red=Feedback.ShadowStyle(Config.ShoshaThreshold,0).Tint;Assert.That(red.R,Is.EqualTo(226d/255));Assert.That(red.A,Is.EqualTo(.6));Assert.That(Feedback.ShadowStyle(0,0).Tint.A,Is.EqualTo(.9));
        }
        [Test] public void HighlightedPathUsesDistanceAndPlanTimerWaitsForCutin()
        {
            var s=DashState(1);s.Stroke=new List<Point>{new Point(0,0),new Point(30,0),new Point(30,90)};s.Dash!.Elapsed=.5;
            Assert.That(Poses.Visited(s),Is.EqualTo(new[]{new Point(0,0),new Point(30,0),new Point(30,30)}));
            s.StopElapsed=Config.CutinTime/2;Assert.That(Poses.PlanRemaining(s),Is.EqualTo(3));s.StopElapsed=Config.CutinTime+2;Assert.That(Poses.PlanRemaining(s),Is.EqualTo(1));
        }
        [Test] public void GlidesAndBrokenShakeUseRealTimeWithoutRestarting()
        {
            var before=Dish.SpawnDish(Play(),2);before.Troubles[0].Status=TroubleStatus.Active;var after=before.Clone();var plates=((DishTrouble)after.Troubles[0]).Plates;
            plates[0].CaptureFrom=new Point(100,200);plates[0].X=200;plates[0].Y=100;plates[0].Status=PlateStatus.Saved;plates[1].Status=PlateStatus.Broken;
            var e=new Effects();e.Observe(before,after,Idle,0);Assert.That(e.GlidePosition(plates[0].Id),Is.EqualTo(new Point(100,200)));Assert.That(e.Broken.Count,Is.EqualTo(1));Assert.That(e.Shake,Is.EqualTo(Config.Fx.ShakeTime));
            e.Observe(after,after,Idle,Config.FlickGlideTime/2);Assert.That(e.GlidePosition(plates[0].Id),Is.EqualTo(new Point(150,150)));Assert.That(e.Broken.Count,Is.EqualTo(1));e.Observe(after,after,Idle,Config.Fx.BrokenTime);Assert.That(e.Glides,Is.Empty);Assert.That(e.Broken,Is.Empty);Assert.That(e.Offset(1),Is.Zero);
        }
        private static readonly List<Point> Path=new List<Point>{new Point(100,200),new Point(200,200),new Point(100,200)};
        private static GameState DashState(double duration=.6) { var s=Play();s.Mode=TimeMode.Stopped;s.Stroke=new List<Point>(Path);s.Dash=new Dash {Elapsed=0,Duration=duration};return s; }
        [Test] public void DashCyclesFourFramesEveryPointZeroSevenSeconds()
        { for(int i=0;i<9;i++) Assert.That(Poses.DashPose(Path,i*Config.SakuyaDraw.FrameTime,1).Frame,Is.EqualTo("sakuya-dash-"+(i%4+1)));Assert.That(Poses.DashPose(Path,Config.SakuyaDraw.FrameTime-.0001,1).Frame,Is.EqualTo("sakuya-dash-1")); }
        [Test] public void DashTurnsAtExactCornerAndKeepsLastDirectionAtEnd()
        { Assert.That(Poses.DashPose(Path,0,1).Flipped,Is.False);Assert.That(Poses.DashPose(Path,.4999,1).Flipped,Is.False);Assert.That(Poses.DashPose(Path,.5,1).Flipped,Is.True);Assert.That(Poses.DashPose(Path,1,1).Flipped,Is.True); }
        [TestCase(20)] [TestCase(-20)] public void VerticalSegmentKeepsPreviousDirection(double y)
        { foreach(double x in new[]{-10d,10d}) { var points=new[]{new Point(0,0),new Point(x,0),new Point(x,0),new Point(x,y)};Assert.That(Poses.DashPose(points,.5,1).Flipped,Is.EqualTo(x<0)); } }
        [Test] public void EmptySingleDuplicateAndInitialVerticalAreRightFacing()
        { foreach(var points in new[]{Array.Empty<Point>(),new[]{new Point(0,0)},new[]{new Point(0,0),new Point(0,0)},new[]{new Point(0,0),new Point(0,20)},new[]{new Point(0,0),new Point(0,-20)}}) Assert.That(Poses.DashPose(points,0,1).Flipped,Is.False); }
        [Test] public void TrailsKeepEmissionPoseAndExpireAfterQuarterSecond()
        {
            var before=DashState();var after=before.Clone();after.Dash!.Elapsed=.4;var fx=new Effects();fx.Observe(before,after,Idle,.4);Assert.That(fx.DashTrails.Count,Is.EqualTo(5));
            for(int i=0;i<fx.DashTrails.Count;i++) { double time=(i+4)*Config.SakuyaDraw.TrailInterval;var t=fx.DashTrails[i];Assert.That(t.Position,Is.EqualTo(Stroke.StrokePosition(Path,time/.6)));Assert.That(t.Pose.Frame,Is.EqualTo(Poses.DashPose(Path,time,.6).Frame));Assert.That(t.Pose.Flipped,Is.EqualTo(Poses.DashPose(Path,time,.6).Flipped));Assert.That(t.Remaining,Is.EqualTo(Config.SakuyaDraw.TrailTime-(.4-time)).Within(1e-9)); }
            Assert.That(fx.DashTrails.Any(t=>t.Pose.Flipped),Is.True);var done=Play();fx.Observe(after,done,Idle,.2);Assert.That(fx.DashTrails.Count,Is.GreaterThan(0));fx.Observe(done,done,Idle,Config.SakuyaDraw.TrailTime);Assert.That(fx.DashTrails,Is.Empty);
        }
        [Test] public void DashDrawingUsesCenteredNinetySixByOneThirtyTwoAndFlip()
        { var visual=new DashVisual(Path[0],new DashPose("sakuya-dash-3",true),1);var r=visual.Rect;Assert.That(new[]{r.X,r.Y,r.Width,r.Height},Is.EqualTo(new[]{52d,134d,96d,132d}));Assert.That(visual.Pose.Frame,Is.EqualTo("sakuya-dash-3"));Assert.That(visual.Pose.Flipped,Is.True);Assert.That(visual.Alpha,Is.EqualTo(1));Assert.That(visual.FallbackRadius,Is.EqualTo(7)); }
        [Test] public void TrailAlphaStartsAtPointFourFiveAndHalves()
        { Assert.That(Poses.TrailAlpha(Config.SakuyaDraw.TrailTime),Is.EqualTo(.45));Assert.That(Poses.TrailAlpha(Config.SakuyaDraw.TrailTime*.5),Is.EqualTo(.225)); }
        [Test] public void CandelabraRectsKeepFeetAndImageAspect()
        { var expected=new[]{new[]{128d,378d,46d},new[]{232d,378d,46d},new[]{104d,452d,62d},new[]{256d,452d,62d}};var rects=CandelabraPose.Rects();for(int i=0;i<rects.Count;i++) {var r=rects[i];Assert.That(new[]{r.X+r.Width/2,r.Y+r.Height,r.Height},Is.EqualTo(expected[i]));Assert.That(r.Width/r.Height,Is.EqualTo(99d/160).Within(1e-9));} }
        [Test] public void CandelabraLightsUseThreeFlameAnchorsPerImage()
        { var lights=CandelabraPose.Lights(0,false,0);Assert.That(lights.Count,Is.EqualTo(12));var rects=CandelabraPose.Rects();for(int i=0;i<4;i++) for(int j=0;j<3;j++) {var r=rects[i];var f=Config.Candelabra.Flames[j];Assert.That(lights[i*3+j].position,Is.EqualTo(new Point(r.X+r.Width*f.X,r.Y+r.Height*f.Y)));} }
        [Test] public void CandelabraRadiiStayWithinTwelvePercentAndPeriodsAreDeterministic()
        { var initial=CandelabraPose.Lights(0,false,0);for(int step=0;step<=660;step++) {var lights=CandelabraPose.Lights(step/100d,false,0);for(int i=0;i<12;i++) {double b=(i<6?46:62)*.22;Assert.That(lights[i].radius,Is.InRange(b*.88,b*1.12));}}for(int i=0;i<12;i++) {double period=2.1+1.2*i/11;Assert.That(CandelabraPose.Lights(period,false,0)[i].radius,Is.EqualTo(initial[i].radius).Within(1e-9));Assert.That(Math.Abs(CandelabraPose.Lights(period/4,false,0)[i].radius-initial[i].radius),Is.GreaterThan(1e-4));}Assert.That(CandelabraPose.Lights(0,false,0),Is.EqualTo(initial)); }
        [Test] public void CandelabraGlowIsHiddenWhileStoppedOrFading()
        { Assert.That(CandelabraPose.Lights(1,true,0),Is.Empty);Assert.That(CandelabraPose.Lights(1,true,1),Is.Empty);Assert.That(CandelabraPose.Lights(1,false,.5),Is.Empty);Assert.That(CandelabraPose.Lights(1,false,0).Count,Is.EqualTo(12)); }
        [Test] public void ChandelierReturnExpiresInPointFourRealSeconds()
        { var before=Chandelier.UpdateChandelier(Chandelier.SpawnChandelier(Play()),Config.FlanWarning);var after=before.Clone();after.Troubles[0].Status=TroubleStatus.Resolved;var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.ChandelierReturns.Count,Is.EqualTo(1));fx.Observe(after,after,Idle,.2);Assert.That(fx.ChandelierReturns[0].Remaining,Is.EqualTo(.2).Within(1e-9));fx.Observe(after,after,Idle,.2);Assert.That(fx.ChandelierReturns,Is.Empty); }
        [Test] public void BarrierHitEmitsOnceAndCopiesFadeForHalfSecond()
        { var before=Play();before.Mode=TimeMode.Stopped;before.ReimuRemaining=Config.ReimuTime;before.Barriers.Add(new Barrier(new Point(140,90),new Point(140,330)));var after=before.Clone();after.BarrierHit=new Point(140,200);var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.BarrierSparks.Count,Is.EqualTo(1));fx.Observe(after,after,Idle,0);Assert.That(fx.BarrierSparks.Count,Is.EqualTo(1));var expired=after.Clone();expired.ReimuRemaining=0;expired.Barriers.Clear();fx.Observe(after,expired,Idle,0);Assert.That(fx.ReimuFade!.Barriers,Is.EqualTo(before.Barriers));fx.Observe(expired,expired,Idle,.5);Assert.That(fx.ReimuFade,Is.Null);Assert.That(fx.BarrierSparks,Is.Empty); }
        [Test] public void CaughtMarisaAndTwoGlidesEmitOnceAndExpireInRealTime()
        { var before=Marisa.UpdateMarisa(Marisa.SpawnMarisa(Play()),Config.MarisaWarning);var after=before.Clone();after.Troubles[0].Status=TroubleStatus.Resolved;var fx=new Effects();fx.Observe(before,after,Idle,0);Assert.That(fx.CaughtMarisas.Count,Is.EqualTo(1));Assert.That(fx.Glides.Count,Is.EqualTo(2));Assert.That(fx.Glides.Select(g=>g.End),Is.EqualTo(Config.Layout.Slots.Take(2).Select(p=>new Point(p.X,p.Y))));fx.Observe(after,after,Idle,Config.Marisa.CaughtTime);Assert.That(fx.CaughtMarisas[0].Elapsed,Is.EqualTo(Config.Marisa.CaughtTime));Assert.That(fx.Glides,Is.Empty);fx.Observe(after,after,Idle,(Config.Marisa.EndX-((MarisaTrouble)before.Troubles[0]).X)/Config.MarisaSpeed);Assert.That(fx.CaughtMarisas,Is.Empty); }
    }
}
