#nullable enable
using System;
using NUnit.Framework;
using Sakuya.Rhythm;
namespace Sakuya.Tests.Rhythm
{
    public sealed class HudPresentationTests
    {
        [TestCase(100,true,RemiliaSeatPose.Happy,RemiliaHudFace.Pout)]
        [TestCase(100,false,RemiliaSeatPose.Pout,RemiliaHudFace.Pout)]
        [TestCase(20,false,RemiliaSeatPose.Eating,RemiliaHudFace.Happy)]
        [TestCase(20,false,RemiliaSeatPose.Happy,RemiliaHudFace.Happy)]
        [TestCase(80,false,RemiliaSeatPose.Normal,RemiliaHudFace.Happy)]
        [TestCase(79,false,RemiliaSeatPose.Normal,RemiliaHudFace.Normal)]
        public void FaceUsesSpecificationPriority(int mood,bool pinch,RemiliaSeatPose seat,RemiliaHudFace expected) =>
            Assert.That(RemiliaHudPresentation.Face(mood,pinch,seat),Is.EqualTo(expected));
        [TestCase(RemiliaSeatPose.Normal,RemiliaSeatPose.Pout)]
        [TestCase(RemiliaSeatPose.Pout,RemiliaSeatPose.Pout)]
        [TestCase(RemiliaSeatPose.Eating,RemiliaSeatPose.Eating)]
        [TestCase(RemiliaSeatPose.Happy,RemiliaSeatPose.Happy)]
        public void PinchSeatKeepsEatingAndHappy(RemiliaSeatPose pose,RemiliaSeatPose expected)
        {
            Assert.That(RemiliaHudPresentation.Seat(true,pose),Is.EqualTo(expected));
            Assert.That(RemiliaHudPresentation.Seat(false,pose),Is.EqualTo(pose));
        }
        private static PocketWatchFrame Sample(PocketWatchPresentation watch,double time,bool full = false,int streak = 3,double stop = double.NegativeInfinity) =>
            watch.Sample(time,time,full,streak,6,stop,double.NegativeInfinity,0);
        [Test]
        public void ChargeRightOverridesStreakAndTargetIsBounded()
        {
            Assert.That(PocketWatchPresentation.Target(true,0,6),Is.EqualTo(1));
            Assert.That(PocketWatchPresentation.Target(false,2,6),Is.EqualTo(1.0/3));
            Assert.That(PocketWatchPresentation.Target(false,7,6),Is.EqualTo(1));
            Assert.That(PocketWatchPresentation.Target(false,-1,6),Is.EqualTo(0));
            Assert.That(PocketWatchPresentation.Target(false,1,0),Is.EqualTo(0));
        }
        [Test]
        public void RiseRetargetAndMissDrainAreContinuousAndTimed()
        {
            var watch = new PocketWatchPresentation();
            Assert.That(Sample(watch,1).Level,Is.EqualTo(0));
            Assert.That(Sample(watch,1.1).Level,Is.EqualTo(0.25).Within(1e-9));
            Assert.That(Sample(watch,1.1,streak: 4).Level,Is.EqualTo(0.25).Within(1e-9));
            Assert.That(Sample(watch,1.3,streak: 4).Level,Is.EqualTo(2.0/3).Within(1e-9));
            Assert.That(Sample(watch,2,streak: 0).Level,Is.EqualTo(2.0/3).Within(1e-9));
            Assert.That(Sample(watch,2.15,streak: 0).Level,Is.EqualTo(1.0/3).Within(1e-9));
            Assert.That(Sample(watch,2.3,streak: 0).Level,Is.EqualTo(0).Within(1e-9));
        }
        [Test]
        public void StopBurstsOnceAndEmptiesInPointThreeSeconds()
        {
            var watch = new PocketWatchPresentation(); Sample(watch,0,true); Sample(watch,1,true);
            var start = Sample(watch,2,streak: 0,stop: 2);
            Assert.That(start.Level,Is.EqualTo(1)); Assert.That(start.Burst,Is.EqualTo(1));
            var half = Sample(watch,2.15,streak: 0,stop: 2);
            Assert.That(half.BurstScale,Is.GreaterThan(start.BurstScale));
            Assert.That(half.Level,Is.EqualTo(0.5).Within(1e-9)); Assert.That(half.BurstProgress,Is.EqualTo(0.5).Within(1e-9));
            var end = Sample(watch,2.3,streak: 0,stop: 2);
            Assert.That(end.Level,Is.EqualTo(0).Within(1e-9)); Assert.That(end.Burst,Is.EqualTo(0).Within(1e-9));
            Assert.That(Sample(watch,3,streak: 0,stop: 2).Burst,Is.EqualTo(0));
        }
        [Test]
        public void PauseSamplingIsStableAndRetryStartsEmpty()
        {
            var watch = new PocketWatchPresentation(); Sample(watch,1);
            var a = Sample(watch,1.1); var b = Sample(watch,1.1);
            Assert.That(b.Level,Is.EqualTo(a.Level)); Assert.That(b.Sway,Is.EqualTo(a.Sway));
            Assert.That(b.Glow,Is.EqualTo(a.Glow)); Assert.That(b.Burst,Is.EqualTo(a.Burst));
            watch.Reset(); var empty = Sample(watch,0,streak: 0);
            Assert.That(empty.Level,Is.EqualTo(0)); Assert.That(empty.Burst,Is.EqualTo(0));
        }
        [Test]
        public void SurfaceSettlesAndFullFaceHasNoWave()
        {
            var watch = new PocketWatchPresentation(); Sample(watch,1);
            var risen = Sample(watch,1.2); var settled = Sample(watch,1.6);
            Assert.That(Math.Abs(risen.Sway),Is.GreaterThan(Math.Abs(settled.Sway)));
            Sample(watch,2,true); var full = Sample(watch,2.2,true);
            Assert.That(PocketWatchPresentation.Surface(20,2.2,full),Is.EqualTo(RhythmConfig.WatchLiquidRadius).Within(1e-9));

        }
        [Test]
        public void ParticleMotionIsBoundedAndRepeatsOnSongClock()
        {
            double period = RhythmConfig.WatchParticleTravel/RhythmConfig.WatchParticleSpeed;
            for (int i = 0; i < 6; i++)
            {
                double y = PocketWatchPresentation.ParticleY(i,2);
                Assert.That(y,Is.GreaterThanOrEqualTo(-RhythmConfig.WatchParticleTravel/2));
                Assert.That(y,Is.LessThan(RhythmConfig.WatchParticleTravel/2));
                Assert.That(PocketWatchPresentation.ParticleY(i,2+period),Is.EqualTo(y).Within(1e-9));
            }
        }
        [Test]
        public void ChargeFlashAndAnticipationUseSongTimeAndBeat()
        {
            var watch = new PocketWatchPresentation();
            Assert.That(watch.Sample(1,0,true,0,6,double.NegativeInfinity,1,0).Glow,Is.EqualTo(1));
            var dim = watch.Sample(2,1.5,true,0,6,double.NegativeInfinity,1,0);
            var bright = watch.Sample(2,1.5,true,0,6,double.NegativeInfinity,1,1);
            Assert.That(bright.Glow,Is.GreaterThan(dim.Glow));
        }
    }
}
