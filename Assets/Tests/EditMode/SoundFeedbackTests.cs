#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using Sakuya.Presentation;
namespace Sakuya.Tests
{
    public sealed class SoundFeedbackTests
    {
        private static GameState Play(TimeMode mode=TimeMode.Stopped) { var s=GameState.CreateState(1);s.Screen=Screen.Play;s.Mode=mode;return s; }
        private static SoundKind[] Kinds(SoundFeedback sound,GameState a,GameState b,double dt=0) => sound.Observe(a,b,dt).Select(c=>c.Kind).ToArray();
        private static GameState Save(GameState s,int index) { var next=s.Clone();((DishTrouble)next.Troubles[0]).Plates[index].Status=PlateStatus.Saved;return next; }
        // sound.test.ts: 波形・WebAudio のテストを除き、状態変化による通知を移植（21ケース）。
        [Test] public void PlatePitchIncreasesAndResetsAfterResume()
        {
            var sound=new SoundFeedback();var before=Dish.SpawnDish(Play(),3);var first=Save(before,0);var second=Save(first,1);
            Assert.That(sound.Observe(before,first,0).Single().PitchStep,Is.Zero);
            Assert.That(sound.Observe(first,second,0).Single().PitchStep,Is.EqualTo(1));
            var normal=second.Clone();normal.Mode=TimeMode.Normal;sound.Observe(second,normal,0);sound.Observe(normal,second,0);
            Assert.That(sound.Observe(second,Save(second,2),0).Single().PitchStep,Is.Zero);
            Assert.That(sound.Observe(first,first,0),Is.Empty);
        }
        [Test] public void CurtainOnlyOnActiveToResolved()
        {
            var before=Sun.SpawnSun(Play());before.Troubles[0].Status=TroubleStatus.Active;var after=before.Clone();after.Troubles[0].Status=TroubleStatus.Resolved;
            var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Curtain,SoundKind.Resolved}));Assert.That(sound.Observe(after,after,0),Is.Empty);
        }
        [Test] public void FanfareOnlyWhenResumeHasResolvedAndGain()
        {
            var before=Session(1);var after=Resume(before);var sound=new SoundFeedback();
            Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Fanfare,SoundKind.Resume}));Assert.That(sound.Observe(after,after,0),Is.Empty);
            before.StopSession=null;Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Resume}));
        }
        [Test] public void WarningOnlyOnEnteringWarning()
        { var before=Play(TimeMode.Normal);var after=Sun.SpawnSun(before);var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Warning}));Assert.That(sound.Observe(after,after,0),Is.Empty); }
        [Test] public void PerfectStopAddsAccentOnlyOnce()
        {
            var before=Sun.SpawnSun(Play(TimeMode.Normal));var sun=(SunTrouble)before.Troubles[0];sun.Status=TroubleStatus.Active;sun.Progress=.95;
            var after=before.Clone();after.Mode=TimeMode.Stopped;var sound=new SoundFeedback();
            Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Cutin,SoundKind.Perfect,SoundKind.Stop}));Assert.That(sound.Observe(after,after,0),Is.Empty);
            before.Troubles.Clear();after.Troubles.Clear();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Cutin,SoundKind.Stop}));
        }
        [Test] public void CutinOnlyAtStopStart()
        { var before=Play(TimeMode.Normal);var after=before.Clone();after.Mode=TimeMode.Stopped;var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Cutin,SoundKind.Stop}));Assert.That(sound.Observe(after,after,Config.Sound.CutinTime),Is.Empty); }
        [Test] public void WindClicksAtEachAngleBoundary()
        { var before=Play(TimeMode.Normal);before.WindDegrees=Config.WindClickDegrees-1;before.Gauge=0;var after=before.Clone();after.WindDegrees=Config.WindClickDegrees*3;var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(Enumerable.Repeat(SoundKind.WindClick,3)));Assert.That(sound.Observe(after,after,1),Is.Empty); }
        [Test] public void FullChimeSuppressesClicksAtAndAfterFull()
        {
            var before=Play(TimeMode.Normal);before.Gauge=Config.GaugeMax-Config.WindClickDegrees/Config.DegreesPerTurn*Config.WindPerTurn;
            var after=before.Clone();after.Gauge=Config.GaugeMax;after.WindDegrees=Config.WindClickDegrees;var sound=new SoundFeedback();
            Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.WindFull}));var later=after.Clone();later.WindDegrees*=2;Assert.That(sound.Observe(after,later,0),Is.Empty);Assert.That(sound.Observe(after,after,1),Is.Empty);
        }
        [Test] public void FullInOneStepStillClicksBeforeFullBoundary()
        { var before=Play(TimeMode.Normal);before.Gauge=Config.GaugeMax-1;var after=before.Clone();after.Gauge=Config.GaugeMax;after.WindDegrees=Config.WindClickDegrees*3;Assert.That(Kinds(new SoundFeedback(),before,after),Is.EqualTo(new[]{SoundKind.WindClick,SoundKind.WindFull})); }
        [Test] public void SunFailureOnlyOnce()
        { var before=Sun.SpawnSun(Play(TimeMode.Normal));var after=Sun.UpdateSuns(before,4);var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.SunFailed}));Assert.That(sound.Observe(after,after,0),Is.Empty); }
        [TestCase("start")] [TestCase("retry")] [TestCase("title")]
        public void ButtonTransitionOnlyOnce(string button)
        {
            var before=GameState.CreateState(1);if(button!="start") {before.Screen=Screen.Result;before.Result=GameResult.Success;before.ResultShownAt=10;}
            var point=button=="start"?new Point(Config.ScreenButtons.Start.X,Config.ScreenButtons.Start.Y):button=="retry"?new Point(Config.ScreenButtons.Retry.X,Config.ScreenButtons.Retry.Y):new Point(Config.ScreenButtons.Title.X,Config.ScreenButtons.Title.Y);
            var input=new GestureFrame { Taps=new[]{point} };
            var after=Screens.UpdateScreens(before,input,Config.FixedStep,10+Config.ResultInputDelay);var sound=new SoundFeedback();
            Assert.That(after.Screen,Is.Not.EqualTo(before.Screen));Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Button}));Assert.That(sound.Observe(after,after,0),Is.Empty);
        }
        [Test] public void OutsideButtonAndInputDelayAreSilent()
        {
            var title=GameState.CreateState(1);var input=new GestureFrame {Taps=new[]{new Point(0,0)}};var sound=new SoundFeedback();Assert.That(sound.Observe(title,Screens.UpdateScreens(title,input,Config.FixedStep,10),0),Is.Empty);
            var result=title.Clone();result.Screen=Screen.Result;result.Result=GameResult.Success;result.ResultShownAt=10;input.Taps=new[]{new Point(Config.ScreenButtons.Retry.X,Config.ScreenButtons.Retry.Y)};Assert.That(sound.Observe(result,Screens.UpdateScreens(result,input,Config.FixedStep,10),0),Is.Empty);
        }
        private static GameState Session(int count)
        { var s=Play();s.StopSession=new StopSession {Points=100};for(int i=0;i<count;i++) s.StopSession.Resolved.Add(new ResolvedTrouble {TroubleId="sun-"+i,Judge=Judge.Normal});return s; }
        private static GameState Resume(GameState s) { var next=s.Clone();next.Mode=TimeMode.Normal;next.StopSession=null;next.Score+=100;return next; }
        [TestCase(1,SoundKind.Fanfare)] [TestCase(2,SoundKind.BundleTwo)] [TestCase(3,SoundKind.BundleMany)] [TestCase(4,SoundKind.BundleMany)]
        public void SettlementSelectsDedicatedSound(int count,SoundKind kind)
        { var before=Session(count);var after=Resume(before);var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{kind,SoundKind.Resume}));Assert.That(sound.Observe(after,after,0),Is.Empty); }
        [Test] public void SettlementIncludesSameStepResolutionWithoutDuplicateIds()
        {
            var before=Dish.SpawnDish(Sun.SpawnSun(Play()),3);foreach(var t in before.Troubles) t.Status=TroubleStatus.Active;
            before.StopSession=new StopSession {Points=100};before.StopSession.Resolved.Add(new ResolvedTrouble {TroubleId=before.Troubles[0].Id});
            var after=Resume(before);foreach(var t in after.Troubles) t.Status=TroubleStatus.Resolved;
            Assert.That(Kinds(new SoundFeedback(),before,after).Count(k=>k==SoundKind.BundleTwo),Is.EqualTo(1));
        }
        [TestCase(GameResult.Success,SoundKind.ResultSuccess)] [TestCase(GameResult.Failure,SoundKind.ResultFailure)]
        public void ResultJingleOnlyOnScreenTransition(GameResult result,SoundKind kind)
        { var before=Play(TimeMode.Normal);var after=before.Clone();after.Screen=Screen.Result;after.Result=result;var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{kind}));Assert.That(sound.Observe(after,after,0),Is.Empty); }
        // 追加の Unity 移植回帰テスト。
        [Test] public void BrokenPlatesEmitOncePerTroubleAndNeverRepeat()
        { var before=Dish.SpawnDish(Play(),3);var after=before.Clone();foreach(var p in ((DishTrouble)after.Troubles[0]).Plates) p.Status=PlateStatus.Broken;var sound=new SoundFeedback();Assert.That(Kinds(sound,before,after),Is.EqualTo(new[]{SoundKind.Broken}));Assert.That(sound.Observe(after,after,0),Is.Empty); }
        [Test] public void PenRequiresGaugeConsumptionAndResetsAfterRelease()
        { var a=Play();a.StrokePressId=1;var b=a.Clone();b.Gauge-=1;var sound=new SoundFeedback();Assert.That(sound.Observe(a,b,Config.StrokeSound.Interval/2),Is.Empty);Assert.That(Kinds(sound,a,b,Config.StrokeSound.Interval/2),Is.EqualTo(new[]{SoundKind.Pen}));b.StrokePressId=null;sound.Observe(a,b,0);b.StrokePressId=1;Assert.That(sound.Observe(a,b,Config.StrokeSound.Interval/2),Is.Empty); }
        [Test] public void DashAndBarrierEmitAtAppearance()
        { var a=Play();var b=a.Clone();b.Dash=new Dash();b.BarrierHit=new Point(100,200);var sound=new SoundFeedback();Assert.That(Kinds(sound,a,b),Is.EqualTo(new[]{SoundKind.Dash,SoundKind.Barrier}));Assert.That(sound.Observe(b,b,0),Is.Empty); }
    }
}
