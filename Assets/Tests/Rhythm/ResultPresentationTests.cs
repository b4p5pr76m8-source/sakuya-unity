#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class ResultPresentationTests
    {
        [TestCase(Rank.S,ResultExpression.Happy)]
        [TestCase(Rank.A,ResultExpression.Happy)]
        [TestCase(Rank.B,ResultExpression.Normal)]
        [TestCase(Rank.C,ResultExpression.Normal)]
        public void Completed_rank_selects_portrait(Rank rank,ResultExpression expected) =>
            Assert.That(RhythmResultPresentation.Expression(rank,false),Is.EqualTo(expected));
        [TestCase(Rank.S)] [TestCase(Rank.A)] [TestCase(Rank.B)] [TestCase(Rank.C)] [TestCase(null)]
        public void Failure_takes_priority_over_rank(Rank? rank) =>
            Assert.That(RhythmResultPresentation.Expression(rank,true),Is.EqualTo(ResultExpression.Pout));
        [TestCase(-1,false)] [TestCase(0,false)] [TestCase(0.499999,false)]
        [TestCase(0.5,true)] [TestCase(0.500001,true)] [TestCase(10,true)]
        public void All_result_buttons_share_half_second_guard(double elapsed,bool expected) =>
            Assert.That(RhythmResultPresentation.CanUseButtons(elapsed),Is.EqualTo(expected));
        [Test] public void Pause_retry_still_starts_immediately_while_result_buttons_are_guarded()
        {
            var flow = new RhythmScreenFlow(true); flow.OpenEpisode(); flow.SelectNight(NightCatalog.All[0]);
            flow.StartSong(RhythmConfig.StoryInputDelaySeconds); flow.FinishSong();
            Assert.That(RhythmResultPresentation.CanUseButtons(0),Is.False);
            Assert.That(flow.StartSong(),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
            Assert.That(flow.HowToOpen,Is.False);
        }
    }
}
