#nullable enable
using System;
using NUnit.Framework;
using Sakuya.Game;
using Sakuya.Presentation;
namespace Sakuya.Tests
{
    public sealed class ActingTests
    {
        private static GameState Play() { var s=GameState.CreateState();s.Screen=Screen.Play;return s; }
        private static double[] Values(BoardMotion p) => new[]{p.X,p.Y,p.Angle,p.ScaleX,p.ScaleY,p.Alpha};
        [TestCase(0)] [TestCase(.69)] [TestCase(.7)] [TestCase(.85)] [TestCase(1.0)]
        public void RippleWaitsUntilBandStartsLeaving(double elapsed)
        { var s=Play();s.StopElapsed=elapsed;Assert.That(Acting.StopRippleProgress(s,.3),Is.EqualTo(Math.Max(0,Math.Min(1,(elapsed-.7)/.3))).Within(1e-9)); }
        [Test] public void BreathIsPeriodicAndWithinOnePointThreePercent()
        {
            var s=Play();s.Mood=60;
            for(int i=0;i<100;i++) { s.WorldTime=i*.1;Assert.That(Acting.Mistress(s).ScaleY,Is.InRange(.987,1.013)); }
            s.WorldTime=.25;double start=Acting.Mistress(s).ScaleY;s.WorldTime+=ActingSettings.BreathPeriod;Assert.That(Acting.Mistress(s).ScaleY,Is.EqualTo(start).Within(1e-9));
        }
        [TestCase(39)] [TestCase(40)] [TestCase(79)] [TestCase(80)]
        public void MoodBoundariesChoosePuffOrSway(double mood)
        {
            var s=Play();s.Mood=mood;s.WorldTime=1;
            var pose=Acting.Mistress(s);
            Assert.That(pose.ScaleX>1,Is.EqualTo(mood<40));
            if(mood>=80) Assert.That(pose.Angle,Is.EqualTo(ActingSettings.SwayDegrees*ActingSettings.Degrees*Math.Sin(2*Math.PI/ActingSettings.SwayPeriod)).Within(1e-9));
            else if(mood>=40) Assert.That(pose.Angle,Is.Zero);
        }
        [Test] public void OrdinaryActingStaysFrozenAndDoesNotMutateState()
        {
            var s=Play();s.WorldTime=2.13;s.Mood=25;s.Maids[0].Phase=MaidPhase.Carry;
            var mistress=Values(Acting.Mistress(s));var fairy=Values(Acting.Fairy(s,0));var stopped=s.Clone();stopped.Mode=TimeMode.Stopped;stopped.StopElapsed=10;
            Assert.That(Values(Acting.Mistress(stopped)),Is.EqualTo(mistress));Assert.That(Values(Acting.Fairy(stopped,0)),Is.EqualTo(fairy));Assert.That(s.WorldTime,Is.EqualTo(2.13));
        }
        [Test] public void ShockKeepsTwelvePixelJumpAndAddsSquashAtTakeoffAndLanding()
        {
            var s=Play();s.Mode=TimeMode.Stopped;s.ShockRemaining=Config.Remilia.ShockTime-ActingSettings.ShockAnticipation/2;
            var pose=Acting.Mistress(s);Assert.That(pose.ScaleX,Is.GreaterThan(1));Assert.That(pose.Y,Is.Zero);
            s.ShockRemaining=Config.Remilia.ShockTime-(Config.Remilia.JumpTime+ActingSettings.ShockAnticipation)/2;Assert.That(Acting.Mistress(s).Y,Is.EqualTo(-12).Within(1e-9));
            s.ShockRemaining=Config.Remilia.ShockTime-Config.Remilia.JumpTime-ActingSettings.SquashDuration/2;Assert.That(Acting.Mistress(s).ScaleX,Is.GreaterThan(1));Assert.That(Acting.Mistress(s).Y,Is.Zero);
        }
        [Test] public void HappyHopsTwiceUsingRealTimerAndYieldsToEatingAndShock()
        {
            var s=Play();s.Mode=TimeMode.Stopped;
            for(int i=0;i<2;i++) { s.HappyRemaining=Config.Remilia.HappyTime-(i+.5)*ActingSettings.HappyHopDuration;Assert.That(Acting.Mistress(s).Y,Is.EqualTo(-4).Within(1e-9)); }
            s.HappyRemaining=.1;Assert.That(Acting.Mistress(s).Y,Is.Zero);
            s.HappyRemaining=1;s.EatRemaining=Config.RemiliaEatTime-.1;Assert.That(Remilia.RemiliaExpression(s),Is.EqualTo("eat"));Assert.That(Acting.Mistress(s).Angle,Is.GreaterThan(0));Assert.That(Acting.Mistress(s).Y,Is.Zero);
            s.ShockRemaining=1;Assert.That(Remilia.RemiliaExpression(s),Is.EqualTo("shock"));Assert.That(Acting.Mistress(s).Angle,Is.Zero);
        }
        [Test] public void GoldSparklesFollowHappyTimerAndHideForHigherPriorityExpressions()
        {
            var s=Play();Assert.That(Acting.HappySparkle(s,0).Alpha,Is.Zero);
            s.HappyRemaining=1;var p=Acting.HappySparkle(s,0);Assert.That(p.Alpha,Is.GreaterThan(0));
            s.Mode=TimeMode.Stopped;s.StopElapsed=4;Assert.That(Values(Acting.HappySparkle(s,0)),Is.EqualTo(Values(p)));
            s.HappyRemaining=.9;Assert.That(Acting.HappySparkle(s,0).Alpha,Is.Not.EqualTo(p.Alpha));
            s.ShockRemaining=1;Assert.That(Acting.HappySparkle(s,0).Alpha,Is.Zero);
        }
        [Test] public void EveryEatFrameStartsANodAndIdleHalfDoesNot()
        {
            var s=Play();for(int i=0;i<4;i++)
            { s.EatRemaining=Config.RemiliaEatTime-i-.1;Assert.That(Acting.Mistress(s).Angle,Is.GreaterThan(0));s.EatRemaining-=Config.Remilia.EatInterval;Assert.That(Acting.Mistress(s).Angle,Is.Zero); }
        }
        [TestCase(MaidPhase.Carry,"fairy-carry")] [TestCase(MaidPhase.Serve,"fairy-carry")]
        [TestCase(MaidPhase.Leave,"fairy-walk")] [TestCase(MaidPhase.Spill,"fairy-spill")]
        public void FairyKeepsStateTableArtwork(MaidPhase phase,string frame)
        { var s=Play();s.Maids[0].Phase=phase;Assert.That(Acting.MaidFrame(s.Maids[0]),Is.EqualTo(frame)); }
        [Test] public void FairyLeansIntoTravelAndWarningOverridesLean()
        {
            var s=Dish.SpawnDish(Play(),2);var m=s.Maids[0];m.Phase=MaidPhase.Carry;m.Direction=1;s.WorldTime=.05;
            Assert.That(Acting.Fairy(s,0).Angle,Is.EqualTo(Math.Sin(.05*ActingSettings.WarningSpeed)*8*ActingSettings.Degrees).Within(1e-9));
            s.Troubles.Clear();double right=Acting.Fairy(s,0).Angle;m.Direction=-1;Assert.That(Acting.Fairy(s,0).Angle,Is.EqualTo(-right));
        }
        [Test] public void FallFreezesMidJumpThenSpillFlapsWithinTenPixels()
        {
            var s=Play();var m=s.Maids[0];m.Phase=MaidPhase.Spill;m.Direction=1;m.Remaining=Config.MaidSpillTime-ActingSettings.FallDuration/2;
            var pose=Acting.Fairy(s,0);Assert.That(pose.Y,Is.EqualTo(-6).Within(1e-9));Assert.That(pose.Angle,Is.GreaterThan(0));s.Mode=TimeMode.Stopped;s.StopElapsed=3;Assert.That(Values(Acting.Fairy(s,0)),Is.EqualTo(Values(pose)));
            m.Remaining=.1;for(int i=0;i<100;i++) { s.WorldTime=i*.01;pose=Acting.Fairy(s,0);Assert.That(Math.Abs(pose.X),Is.LessThanOrEqualTo(2));Assert.That(pose.Y,Is.Zero); }
        }
        [Test] public void PlateSpinUsesSpeedAndElapsedAndShadowFadesWithHeight()
        {
            var p=new Plate { Vx=20,Vy=100,Y=490 };double slow=Acting.PlateAngle(p,.2);p.Vx=200;Assert.That(Acting.PlateAngle(p,.2),Is.GreaterThan(slow));Assert.That(Acting.PlateAngle(p,0),Is.Zero);double angle=Acting.PlateAngle(p,.2);p.Vx=-p.Vx;Assert.That(Acting.PlateAngle(p,.2),Is.EqualTo(angle).Within(1e-9));
            var low=Acting.PlateShadow(p);p.Y=100;var high=Acting.PlateShadow(p);Assert.That(high.ScaleX,Is.LessThan(low.ScaleX));Assert.That(high.Alpha,Is.LessThan(low.Alpha));
        }
        [Test] public void SpillEmitsOnceAndAgesOnlyInWorldTime()
        {
            var before=Play();var after=before.Clone();after.Maids[0].Phase=MaidPhase.Spill;
            var particles=new AccidentParticles();particles.Observe(before,after);Assert.That(particles.Items.Count,Is.EqualTo(ActingSettings.SauceCount));
            var pose=Values(particles.Items[0].Pose(after.WorldTime));particles.Observe(after,after);Assert.That(particles.Items.Count,Is.EqualTo(ActingSettings.SauceCount));Assert.That(Values(particles.Items[0].Pose(after.WorldTime)),Is.EqualTo(pose));
            var end=after.Clone();end.WorldTime+=ActingSettings.ParticleLife;particles.Observe(after,end);Assert.That(particles.Items,Is.Empty);
        }
        [Test] public void BreakEmitsShardsOnceAndTheyBounceAboveFloor()
        {
            var before=Dish.SpawnDish(Play(),2);var after=before.Clone();((DishTrouble)after.Troubles[0]).Plates[0].Status=PlateStatus.Broken;
            var particles=new AccidentParticles();particles.Observe(before,after);Assert.That(particles.Items.Count,Is.EqualTo(ActingSettings.ShardCount));particles.Observe(after,after);Assert.That(particles.Items.Count,Is.EqualTo(ActingSettings.ShardCount));
            var shard=particles.Items[0];for(int i=0;i<130;i++) Assert.That(shard.Pose(i*.01).Y,Is.LessThanOrEqualTo(Config.Layout.FloorY));Assert.That(shard.Pose(.1).Y,Is.LessThan(Config.Layout.FloorY));
        }
        [Test] public void ParticlePoolIsCappedAndRestartClearsIt()
        {
            var before=Play();var after=before.Clone();after.Maids[0].Phase=MaidPhase.Spill;var particles=new AccidentParticles();
            for(int i=0;i<100;i++) particles.Observe(before,after);Assert.That(particles.Items.Count,Is.EqualTo(ActingSettings.WorldParticleLimit));
            var title=after.Clone();title.Screen=Screen.Title;particles.Observe(after,title);Assert.That(particles.Items,Is.Empty);
        }
    }
}
