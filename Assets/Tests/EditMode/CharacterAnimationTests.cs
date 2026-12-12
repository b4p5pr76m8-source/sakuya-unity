#nullable enable
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using Sakuya.Presentation;
namespace Sakuya.Tests
{
    public sealed class CharacterAnimationTests
    {
        private static GameState Play() { var s=GameState.CreateState();s.Screen=Screen.Play;return s; }
        private static CharacterFrames Frames(string name,int count=3) => new CharacterFrames(Enumerable.Range(1,count).Select(i=>name+"-"+i));
        [TestCase("fairy-walk")] [TestCase("fairy-carry")] [TestCase("fairy-spill")] [TestCase("meiling-carry")]
        [TestCase("remilia-idle")] [TestCase("remilia-grumpy")] [TestCase("remilia-happy")]
        public void LoopsAdvanceAndWrap(string name)
        {
            var f=Frames(name);Assert.That(CharacterFrames.Loops(name),Is.True);
            Assert.That(f.Select(name,0,true,.125),Is.EqualTo(name+"-1"));
            Assert.That(f.Select(name,.125,true,.125),Is.EqualTo(name+"-2"));
            Assert.That(f.Select(name,.375,true,.125),Is.EqualTo(name+"-1"));
        }
        [TestCase("fairy-stumble")] [TestCase("fairy-fall")] [TestCase("meiling-trip")] [TestCase("remilia-eat")]
        public void OneShotsHoldLastFrame(string name)
        { Assert.That(CharacterFrames.Loops(name),Is.False);Assert.That(Frames(name).Select(name,100,false,.1),Is.EqualTo(name+"-3")); }
        [Test] public void MissingSequenceAndGapsRetainSafeArtwork()
        {
            var frames=new CharacterFrames(new[]{"a-1","a-3","b-2"});
            Assert.That(frames.Select("a",1,true,.1),Is.EqualTo("a-1"));
            Assert.That(frames.Select("b",1,true,.1),Is.EqualTo("b"));
            Assert.That(frames.Select("a",-1,true,.1),Is.EqualTo("a-1"));
        }
        [Test] public void ClockUsesWorldTimeAndRestartsOnStateEntry()
        {
            var c=new CharacterClocks();Assert.That(c.Elapsed("maid","walk",10),Is.Zero);
            Assert.That(c.Elapsed("maid","walk",10.25),Is.EqualTo(.25));
            Assert.That(c.Elapsed("maid","walk",10.25),Is.EqualTo(.25));
            Assert.That(c.Elapsed("maid","fall",10.25),Is.Zero);
            Assert.That(c.Elapsed("other","fall",11),Is.Zero);
        }
        [Test] public void FairyWarningAndActiveUseSpecArt()
        {
            var s=Dish.SpawnDish(Play(),2);var d=(DishTrouble)s.Troubles[0];int index=d.MaidIndex!.Value;
            Assert.That(CharacterFrames.FairyArt(s,index),Is.EqualTo("fairy-stumble"));
            d.Status=TroubleStatus.Active;Assert.That(CharacterFrames.FairyArt(s,index),Is.EqualTo("fairy-fall"));
            d.Status=TroubleStatus.Resolved;s.Maids[index].Phase=MaidPhase.Leave;
            Assert.That(CharacterFrames.FairyArt(s,index),Is.EqualTo("fairy-walk"));
        }
        [Test] public void EatKeepsHalfSecondAlternationAndThreeFramesPerBite()
        {
            var s=Play();var f=Frames("remilia-eat");
            foreach(double elapsed in new[]{0,.18,.35,.49,.5,.75,1.0})
            {
                s.EatRemaining=Config.RemiliaEatTime-elapsed;string name="remilia-"+Remilia.RemiliaExpression(s);
                Assert.That(name,Is.EqualTo(elapsed>=.5 && elapsed<1?"remilia-idle":"remilia-eat"));
                if(name=="remilia-eat") Assert.That(f.Select(name,elapsed%Config.Remilia.EatInterval,false,Config.Remilia.EatInterval/3),
                    Is.EqualTo(name+"-"+((int)((elapsed%Config.Remilia.EatInterval)/(Config.Remilia.EatInterval/3))+1)));
            }
        }
        private static GameState AllCulprits()
        {
            var s=Dish.SpawnDish(Play(),2);s=Dish.SpawnMeiling(s);s=Sun.SpawnSun(s);s=Chandelier.SpawnChandelier(s);s=Marisa.SpawnMarisa(s);
            foreach(var t in s.Troubles) t.Status=TroubleStatus.Active;
            s.Mode=TimeMode.Stopped;return s;
        }
        [Test] public void AllResolvedCulpritsStartTogetherOnResumeAndSurviveRemoval()
        {
            var before=AllCulprits();var resolved=before.Clone();foreach(var t in resolved.Troubles) t.Status=TroubleStatus.Resolved;
            var p=new Punishments();p.Observe(before,resolved,1);
            Assert.That(p.Actors.Count,Is.EqualTo(5));Assert.That(p.Actors.All(a=>!a.Started),Is.True);
            p.Observe(resolved,resolved,1);Assert.That(p.Actors.Count,Is.EqualTo(5));
            var resumed=resolved.Clone();resumed.Mode=TimeMode.Normal;resumed.Troubles.Clear();p.Observe(resolved,resumed,1);
            Assert.That(p.Actors.All(a=>a.Started),Is.True);
            Assert.That(p.Actors.Count(a=>a.IsPunished(1)),Is.EqualTo(4));
            Assert.That(p.Actors.Select(a=>a.Art),Is.EquivalentTo(new[]{"fairy-punished","meiling-punished","aya-punished","flandre-punished","marisa-punished"}));
            Assert.That(before.Troubles.All(t=>t.Status==TroubleStatus.Active),Is.True);
        }
        [Test] public void NormalResolutionAndPreexistingResolutionDoNotPunish()
        {
            var before=AllCulprits();before.Mode=TimeMode.Normal;var after=before.Clone();foreach(var t in after.Troubles) t.Status=TroubleStatus.Resolved;
            var p=new Punishments();p.Observe(before,after,1);Assert.That(p.Actors,Is.Empty);
            before=after.Clone();before.Mode=TimeMode.Stopped;p.Observe(before,before,1);Assert.That(p.Actors,Is.Empty);
        }
        [Test] public void ResumeStepResolutionIsIncludedAndFailuresAreExcluded()
        {
            var before=AllCulprits();var after=before.Clone();after.Mode=TimeMode.Normal;
            after.Troubles[0].Status=TroubleStatus.Resolved;after.Troubles[1].Status=TroubleStatus.Failed;
            var p=new Punishments();p.Observe(before,after,1);Assert.That(p.Actors.Count,Is.EqualTo(1));Assert.That(p.Actors[0].IsPunished(1),Is.True);
        }
        [Test] public void WorldTimeFreezesPunishmentAndMarisaKeepsCaughtThenReturns()
        {
            var before=AllCulprits();var after=before.Clone();foreach(var t in after.Troubles) t.Status=TroubleStatus.Resolved;
            var p=new Punishments();p.Observe(before,after,1);var resumed=after.Clone();resumed.Mode=TimeMode.Normal;p.Observe(after,resumed,1);
            var marisa=p.Actors.Single(a=>a.Art=="marisa-punished");var start=marisa.Position(1);
            var later=resumed.Clone();later.WorldTime=.6;p.Observe(resumed,later,1);Assert.That(marisa.IsPunished(1),Is.True);
            var stopped=later.Clone();stopped.Mode=TimeMode.Stopped;p.Observe(later,stopped,1);p.Observe(stopped,stopped,1);
            Assert.That(marisa.Elapsed,Is.EqualTo(.6));Assert.That(marisa.Position(1).X,Is.EqualTo(start.X));
            var end=stopped.Clone();end.Mode=TimeMode.Normal;end.WorldTime=1.7;p.Observe(stopped,end,1);
            Assert.That(marisa.IsPunished(1),Is.False);Assert.That(marisa.Position(1).X,Is.GreaterThan(start.X));
            Assert.That(p.Actors.Any(a=>a.Art=="aya-punished"),Is.False);
        }
        [Test] public void RemovedResolvedTroubleUsesSessionAndCachedPosition()
        {
            var before=AllCulprits();before.StopSession=new StopSession();
            var p=new Punishments();p.Observe(before,before,1);
            var after=before.Clone();string id=after.Troubles[0].Id;
            after.Troubles.RemoveAt(0);after.StopSession!.Resolved.Add(new ResolvedTrouble { TroubleId=id });
            p.Observe(before,after,1);Assert.That(p.Actors.Single().Id,Is.EqualTo(id));
            var resumed=after.Clone();resumed.Mode=TimeMode.Normal;resumed.StopSession=null;
            p.Observe(after,resumed,1);Assert.That(p.Actors.Single().IsPunished(1),Is.True);
        }
        [Test] public void PunishmentFinishesWithExistingExitAndExpiresInWorldTime()
        {
            var before=AllCulprits();var after=before.Clone();foreach(var t in after.Troubles) t.Status=TroubleStatus.Resolved;
            var p=new Punishments();p.Observe(before,after,1);var resumed=after.Clone();resumed.Mode=TimeMode.Normal;p.Observe(after,resumed,1);
            var fairy=p.Actors.Single(a=>a.MaidIndex.HasValue);
            Assert.That(fairy.Position(1).X,Is.EqualTo(fairy.X));
            var walking=resumed.Clone();walking.WorldTime=1.1;p.Observe(resumed,walking,1);
            Assert.That(fairy.Position(1).X,Is.Not.EqualTo(fairy.X));
            var end=walking.Clone();end.WorldTime=100;p.Observe(walking,end,1);Assert.That(p.Actors,Is.Empty);
        }
        [Test] public void SnapshotRetainsFairyPositionDirectionAndClearsOnRestart()
        {
            var before=AllCulprits();before.Maids[0].X=123;before.Maids[0].Y=444;before.Maids[0].Direction=1;
            var after=before.Clone();after.Troubles[0].Status=TroubleStatus.Resolved;
            var p=new Punishments();p.Observe(before,after,1);var a=p.Actors.Single();
            after.Maids[0].X=999;Assert.That(a.X,Is.EqualTo(123));Assert.That(a.Y,Is.EqualTo(444));Assert.That(a.Flip,Is.True);
            var title=after.Clone();title.Screen=Screen.Title;p.Observe(after,title,1);Assert.That(p.Actors,Is.Empty);
        }
    }
}
