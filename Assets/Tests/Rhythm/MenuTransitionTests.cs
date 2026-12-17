#nullable enable
using System;
using NUnit.Framework;
using Sakuya.Rhythm;
namespace Sakuya.Tests.Rhythm
{
    public sealed class MenuTransitionTests
    {
        [TestCase(MenuTransitionKind.ClockSweep,1.5,0.2)]
        [TestCase(MenuTransitionKind.KnifeCut,0.5,0.15)]
        [TestCase(MenuTransitionKind.Curtain,0.8,0.42)]
        [TestCase(MenuTransitionKind.Fade,0.25,0.125)]
        public void SwapAndFinishHaveSpecifiedTimes(MenuTransitionKind kind,double duration,double swap)
        {
            var t=new MenuTransition(); Assert.That(t.Begin(kind),Is.True);
            Assert.That(t.Duration,Is.EqualTo(duration)); Assert.That(t.SwapAt,Is.EqualTo(swap));
            int swaps=0;
            while(t.Elapsed<swap-0.001) { t.Advance(Math.Min(0.01,swap-0.001-t.Elapsed)); Assert.That(t.TakeSwap(),Is.False); }
            t.Advance(0.002); if(t.TakeSwap()) swaps++;
            Assert.That(t.Elapsed,Is.EqualTo(swap));
            if(kind==MenuTransitionKind.Fade) Assert.That(MenuTransition.FadeOpacity(t.Elapsed),Is.EqualTo(1));
            if(kind==MenuTransitionKind.Curtain) Assert.That(MenuTransition.CurtainClosure(t.Elapsed),Is.EqualTo(1));
            Assert.That(swaps,Is.EqualTo(1)); Assert.That(t.TakeSwap(),Is.False);
            while(t.IsRunning) { t.Advance(0.01); if(t.TakeSwap()) swaps++; }
            Assert.That(swaps,Is.EqualTo(1)); Assert.That(t.Elapsed,Is.EqualTo(duration));
            Assert.That(t.Finished,Is.True); Assert.That(t.BlocksInput,Is.False);
            t.Advance(1); Assert.That(t.TakeSwap(),Is.False);
        }
        [Test]
        public void RunningTransitionRejectsBeginAndClampsStalledFrames()
        {
            var t=new MenuTransition(); t.Begin(MenuTransitionKind.Curtain); t.Advance(100);
            Assert.That(t.Elapsed,Is.EqualTo(1.0/30));
            Assert.That(t.Begin(MenuTransitionKind.Fade),Is.False); Assert.That(t.Kind,Is.EqualTo(MenuTransitionKind.Curtain));
            Assert.That(t.BlocksInput,Is.True); Assert.That(t.TakeSwap(),Is.False);
            t.Advance(-1); t.Advance(double.NaN); Assert.That(t.Elapsed,Is.EqualTo(1.0/30));
            while(t.IsRunning) t.Advance(1);
            Assert.That(t.TakeSwap(),Is.True); Assert.That(t.Begin(MenuTransitionKind.Fade),Is.True); Assert.That(t.TakeSwap(),Is.False);
        }
        [Test]
        public void ClockEdgesStartWhenTheSweepBegins()
        {
            Assert.That(MenuTransition.ClockEdgesVisible(0),Is.False);
            Assert.That(MenuTransition.ClockEdgesVisible(0.949999),Is.False);
            Assert.That(MenuTransition.ClockEdgesVisible(0.95),Is.True);
            Assert.That(MenuTransition.ClockEdgesVisible(1.4),Is.True);
        }
        [Test]
        public void LoadingIsBlackBeforeTheSwapAndItsWatchTurnsOnceBeforeOpening()
        {
            Assert.That(MenuTransition.LoadingOpacity(0),Is.Zero); Assert.That(MenuTransition.LoadingOpacity(0.2),Is.EqualTo(1)); Assert.That(MenuTransition.LoadingOpacity(0.95),Is.EqualTo(1));
            Assert.That(MenuTransition.WatchAngle(0.2),Is.Zero); Assert.That(MenuTransition.WatchAngle(0.95),Is.EqualTo(360)); Assert.That(MenuTransition.WatchAngle(1.4),Is.EqualTo(720));
            Assert.That(MenuTransition.ClockAngle(0.95),Is.Zero); Assert.That(MenuTransition.ClockEdgeOpacity(1.4),Is.EqualTo(1)); Assert.That(MenuTransition.ClockEdgeOpacity(1.5),Is.Zero);
        }
        [Test]
        public void ClockMakesExactlyOneClockwiseTurnWithoutWrapping()
        {
            double previous=0;
            for(int i=0;i<=1500;i++)
            {
                double angle=MenuTransition.ClockAngle(i/1000.0);
                Assert.That(angle,Is.GreaterThanOrEqualTo(previous)); Assert.That(angle,Is.LessThanOrEqualTo(360)); previous=angle;
            }
            Assert.That(MenuTransition.ClockAngle(0.95),Is.Zero);
            Assert.That(MenuTransition.ClockAngle(1.4),Is.EqualTo(360)); Assert.That(MenuTransition.ClockAngle(1.5),Is.EqualTo(360));
        }
        [Test]
        public void SwapIsFullyOccludedForCurtainAndFade()
        {
            Assert.That(MenuTransition.CurtainClosure(0),Is.Zero);
            Assert.That(MenuTransition.CurtainClosure(0.4),Is.EqualTo(1));
            Assert.That(MenuTransition.CurtainClosure(MenuTransition.SwapTime(MenuTransitionKind.Curtain)),Is.EqualTo(1));
            Assert.That(MenuTransition.CurtainClosure(0.45),Is.EqualTo(1)); Assert.That(MenuTransition.CurtainClosure(0.8),Is.Zero);
            Assert.That(MenuTransition.FadeOpacity(0),Is.Zero);
            Assert.That(MenuTransition.FadeOpacity(MenuTransition.SwapTime(MenuTransitionKind.Fade)),Is.EqualTo(1));
            Assert.That(MenuTransition.FadeOpacity(0.25),Is.Zero);
        }
        [TestCase(MenuTransitionKind.ClockSweep)]
        [TestCase(MenuTransitionKind.KnifeCut)]
        [TestCase(MenuTransitionKind.Curtain)]
        [TestCase(MenuTransitionKind.Fade)]
        public void StalledFramesStillPresentExactSwapPose(MenuTransitionKind kind)
        {
            var t=new MenuTransition(); t.Begin(kind);
            while (!t.TakeSwap()) t.Advance(10);
            Assert.That(t.Elapsed,Is.EqualTo(t.SwapAt));
            if (kind==MenuTransitionKind.Fade) Assert.That(MenuTransition.FadeOpacity(t.Elapsed),Is.EqualTo(1));
            if (kind==MenuTransitionKind.Curtain) Assert.That(MenuTransition.CurtainClosure(t.Elapsed),Is.EqualTo(1));
        }
        [Test]
        public void CutAndStorySamplesKeepTheirSequence()
        {
            Assert.That(MenuTransition.KnifeX(0.02),Is.EqualTo(RhythmConfig.MenuKnifeFromX));
            Assert.That(MenuTransition.KnifeX(0.15),Is.EqualTo(RhythmConfig.MenuKnifeToX));
            Assert.That(MenuTransition.CutOpacity(0.15),Is.EqualTo(1)); Assert.That(MenuTransition.CutOpacity(0.32),Is.Zero);
            Assert.That(MenuTransition.CutX(0.32,true),Is.EqualTo(RhythmConfig.MenuCutUpperX));
            Assert.That(MenuTransition.CutOffsetY(0.32,false),Is.EqualTo(RhythmConfig.MenuCutLowerY));
            Assert.That(MenuTransition.RowProgress(0.28,0),Is.Zero);
            Assert.That(MenuTransition.RowProgress(0.4,0),Is.EqualTo(1).Within(1e-10));
            Assert.That(MenuTransition.RowProgress(0.35,0),Is.GreaterThan(MenuTransition.RowProgress(0.35,1)));
            Assert.That(MenuTransition.StoryButtons(0.6),Is.EqualTo(1));
            Assert.That(MenuTransition.ClockEntrance(1.1),Is.Zero); Assert.That(MenuTransition.ClockEntrance(1.5),Is.EqualTo(1));
        }
    }
}
