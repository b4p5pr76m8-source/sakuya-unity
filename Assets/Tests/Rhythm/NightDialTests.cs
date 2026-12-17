#nullable enable
using System;
using NUnit.Framework;
using Sakuya.Rhythm;
namespace Sakuya.Tests.Rhythm
{
    public sealed class NightDialTests
    {
        private static NightDial Dial() => new NightDial(new[]{true,true,false,false,false});
        private static void Run(NightDial dial,double seconds) { for(double t=0;t<seconds;t+=1.0/60) dial.Advance(1.0/60); }
        [Test]
        public void StartsOnTheChosenNightWithoutAClick()
        {
            var d=Dial(); d.Reset(1);
            Assert.That(d.Pointed,Is.EqualTo(1)); Assert.That(d.Position,Is.EqualTo(1)); Assert.That(d.NeedleY,Is.EqualTo(d.Rows[1].Center).Within(1e-9));
            Assert.That(d.TakeChanged(),Is.False); Assert.That(d.IsMoving,Is.False);
            d.Reset(4); Assert.That(d.Pointed,Is.EqualTo(1));
        }
        [Test]
        public void NeedleFollowsTheFingerAndClicksOncePerNight()
        {
            var d=Dial(); double y=(NightSelectionLayout.NeedleY(d.Rows,0)+d.Rows[1].Center)/2; int clicks=0;
            d.DragTo(y); Run(d,0.5);
            Assert.That(d.NeedleY,Is.EqualTo(y).Within(1));
            d.DragTo(425); for(int i=0;i<60;i++) { d.Advance(1.0/60); if(d.TakeChanged()) clicks++; }
            Assert.That(clicks,Is.EqualTo(1)); Assert.That(d.Pointed,Is.EqualTo(1));
            Assert.That(d.NeedleY,Is.EqualTo(425).Within(1));
            d.Release(); Run(d,1); Assert.That(d.Position,Is.EqualTo(1)); Assert.That(d.TakeChanged(),Is.False);
            Assert.That(d.GhostFarY,Is.EqualTo(d.NeedleY).Within(0.1));
        }
        [TestCase(330,0)] [TestCase(390,1)] [TestCase(-500,0)] [TestCase(5000,1)]
        public void ReleaseSnapsToTheNearestPlayableNight(double y,int night)
        {
            var d=Dial(); d.DragTo(y); d.Release(); Run(d,1);
            Assert.That(d.Position,Is.EqualTo(night)); Assert.That(d.Pointed,Is.EqualTo(night));
        }
        [Test]
        public void LockedNightsHoldTheNeedleBackAndShakeOnce()
        {
            var d=Dial(); d.Reset(1); d.DragTo(640); Run(d,0.2);
            Assert.That(d.RefusedNight,Is.EqualTo(2)); double since=d.SinceRefused; d.DragTo(641); Assert.That(d.SinceRefused,Is.EqualTo(since));
            d.DragTo(2000); Run(d,1);
            Assert.That(d.Position,Is.GreaterThan(1.1)); Assert.That(d.Position,Is.LessThan(1+RhythmConfig.DialLockedReach)); Assert.That(d.Pointed,Is.EqualTo(1));
            d.DragTo(2000); Assert.That(d.ShakeX(4),Is.Zero);
            d.Release(); Run(d,1); Assert.That(d.Position,Is.EqualTo(1)); Assert.That(d.TakeChanged(),Is.False);
        }
        [Test]
        public void ShakeIsBoundedAndEnds()
        {
            var d=Dial(); d.Reset(1); d.DragTo(640); double most=0;
            for(int i=0;i<30;i++) { d.Advance(1.0/60); most=Math.Max(most,Math.Abs(d.ShakeX(2))); Assert.That(d.ShakeX(1),Is.Zero); }
            Assert.That(most,Is.InRange(1,RhythmConfig.DialShakePixels)); Assert.That(d.ShakeX(2),Is.Zero);
        }
        [Test]
        public void EveryFingerHeightMapsToOnePosition()
        {
            for(int bits=1;bits<32;bits++)
            {
                var nights=new bool[5]; for(int i=0;i<5;i++) nights[i]=(bits&(1<<i))!=0;
                double previous=double.NegativeInfinity;
                for(int i=0;i<=400;i++)
                {
                    double p=i/100.0, y=NightSelectionLayout.NeedleY(NightSelectionLayout.Rows(nights,p),p);
                    Assert.That(y,Is.GreaterThan(previous)); previous=y;
                }
                var d=new NightDial(nights); d.DragTo(1000); d.Release(); Run(d,2);
                Assert.That(nights[d.Pointed],Is.True); Assert.That(d.Position,Is.EqualTo(d.Pointed));
            }
        }
        [Test]
        public void PetalsStayNearTheWordsAndAreRepeatable()
        {
            for(int i=0;i<RhythmConfig.LoadingPetalCount;i++) for(double t=0;t<=1.5;t+=0.1)
            {
                var p=LoadingPetals.At(i,t); var q=LoadingPetals.At(i,t);
                Assert.That(p.X,Is.EqualTo(q.X)); Assert.That(p.X,Is.InRange(1340,2250)); Assert.That(p.Y,Is.InRange(650,950));
                Assert.That(p.Opacity,Is.InRange(0,1)); Assert.That(p.ColorIndex,Is.InRange(0,2));
            }
        }
    }
}
