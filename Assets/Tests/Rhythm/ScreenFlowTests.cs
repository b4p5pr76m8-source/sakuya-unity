#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public sealed class ScreenFlowTests
    {
        private static RhythmScreenFlow OpenStory(bool seen)
        {
            var flow = new RhythmScreenFlow(seen);
            flow.OpenEpisode();
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            return flow;
        }
        [TestCase(false)] [TestCase(true)]
        public void Tile_opens_story_immediately_and_start_only_shows_unread_help(bool seen)
        {
            var flow = OpenStory(seen);
            Assert.That(flow.SelectedNight!.Id,Is.EqualTo("ch1-n1"));
            Assert.That(flow.HowToOpen,Is.False);
            Assert.That(flow.StartSong(RhythmConfig.StoryInputDelaySeconds),Is.EqualTo(seen));
            Assert.That(flow.HowToOpen,Is.EqualTo(!seen));
            Assert.That(flow.HowToSeen,Is.EqualTo(seen));
            Assert.That(flow.Screen,Is.EqualTo(seen ? RhythmScreen.Song : RhythmScreen.Story));
            if (!seen) Assert.That(flow.HowToOrigin,Is.EqualTo(HowToOrigin.BeforeSong));
        }
        [TestCase(false,0)] [TestCase(false,1)] [TestCase(false,2)]
        [TestCase(true,0)] [TestCase(true,1)] [TestCase(true,2)]
        public void Manual_help_closes_to_story_and_marks_seen_on_every_page(bool seen,int page)
        {
            var flow = OpenStory(seen);
            flow.OpenHowTo(RhythmConfig.StoryInputDelaySeconds);
            Assert.That(flow.HowToOpen,Is.True);
            Assert.That(flow.HowToOrigin,Is.EqualTo(HowToOrigin.Story));
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.HowToSeen,Is.EqualTo(seen));
            CloseHelpOnPage(flow,page);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.HowToOpen,Is.False);
            Assert.That(flow.HowToSeen,Is.True);
            Assert.That(flow.StartSong(RhythmConfig.StoryInputDelaySeconds),Is.True);
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void Before_song_help_closes_to_song_on_every_page(int page)
        {
            var flow = OpenStory(false);
            flow.StartSong(RhythmConfig.StoryInputDelaySeconds);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.HowToOpen,Is.True);
            CloseHelpOnPage(flow,page);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
            Assert.That(flow.HowToSeen,Is.True);
            Assert.That(flow.HowToOpen,Is.False);
            flow.CloseHowTo();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
        }
        private static void CloseHelpOnPage(RhythmScreenFlow flow,int page)
        {
            var pager = new HowToPager();
            for (int i = 0; i < page; i++) pager.Next();
            Assert.That(pager.Page,Is.EqualTo(page));
            // × on every page and the last page's primary button call the same CloseHowTo.
            flow.CloseHowTo();
        }
        [TestCase(false)] [TestCase(true)]
        public void All_three_story_buttons_ignore_input_before_delay(bool seen)
        {
            var flow = OpenStory(seen);
            foreach (double elapsed in new[] { 0, RhythmConfig.StoryInputDelaySeconds-0.001 })
            {
                Assert.That(flow.StartSong(elapsed),Is.False);
                flow.OpenHowTo(elapsed);
                Assert.That(flow.BackToEpisode(elapsed),Is.False);
                Assert.That(flow.HowToOpen,Is.False);
                Assert.That(flow.HowToSeen,Is.EqualTo(seen));
                Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            }
            Assert.That(flow.BackToEpisode(RhythmConfig.StoryInputDelaySeconds),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.StartSong(0),Is.False);
            flow.OpenHowTo(0);
            Assert.That(flow.BackToEpisode(0),Is.False);
            Assert.That(flow.HowToOpen,Is.False);
        }
        [TestCase(false)] [TestCase(true)]
        public void Help_blocks_underlying_story_buttons_and_selection(bool beforeSong)
        {
            var flow = OpenStory(false);
            if (beforeSong) flow.StartSong(RhythmConfig.StoryInputDelaySeconds);
            else flow.OpenHowTo(RhythmConfig.StoryInputDelaySeconds);
            Assert.That(flow.StartSong(100),Is.False);
            Assert.That(flow.BackToEpisode(100),Is.False);
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.False);
            flow.OpenHowTo(100); // Cannot replace BeforeSong with a manual origin.
            flow.OpenEpisode(); flow.ShowTitle();
            Assert.That(flow.HowToOrigin,Is.EqualTo(beforeSong ? HowToOrigin.BeforeSong : HowToOrigin.Story));
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.HowToOpen,Is.True);
        }
        [Test] public void Back_returns_to_selection_and_each_tile_press_shows_story_again()
        {
            var flow = OpenStory(false);
            Assert.That(flow.BackToEpisode(RhythmConfig.StoryInputDelaySeconds),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.HowToSeen,Is.False);
            Assert.That(flow.SelectedNight!.Id,Is.EqualTo("ch1-n1"));
            Assert.That(flow.StartSong(100),Is.False);
            flow.OpenHowTo(100);
            Assert.That(flow.HowToOpen,Is.False);
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
        }
        [Test] public void Result_and_pause_retries_skip_story_and_help()
        {
            var flow = OpenStory(false);
            flow.StartSong(RhythmConfig.StoryInputDelaySeconds); flow.CloseHowTo();
            // Pause retry calls FinishSong then Retry; result retry starts at Result.
            for (int retry = 0; retry < 2; retry++)
            {
                flow.FinishSong();
                Assert.That(flow.StartSong(),Is.True);
                Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
                Assert.That(flow.HowToOpen,Is.False);
            }
            flow.FinishSong(); flow.OpenEpisode();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.StartSong(RhythmConfig.StoryInputDelaySeconds),Is.True);
        }
        [Test] public void Restored_seen_state_shows_story_but_skips_automatic_help()
        {
            var first = OpenStory(false);
            first.OpenHowTo(RhythmConfig.StoryInputDelaySeconds); first.CloseHowTo();
            var next = OpenStory(first.HowToSeen);
            Assert.That(next.StartSong(RhythmConfig.StoryInputDelaySeconds),Is.True);
            Assert.That(next.Screen,Is.EqualTo(RhythmScreen.Song));
            Assert.That(next.HowToOpen,Is.False);
        }
        [Test] public void Locked_nights_do_not_change_selection_or_screen()
        {
            var flow = new RhythmScreenFlow(false); flow.OpenEpisode();
            Assert.That(NightCatalog.All.Count,Is.EqualTo(5));
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var night in NightCatalog.All)
            {
                Assert.That(ids.Add(night.Id),Is.True);
                Assert.That(night.SynopsisKey.Length > 0,Is.EqualTo(night.Playable));
                if (night.Playable) continue;
                Assert.That(flow.SelectNight(night),Is.False);
                Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
                Assert.That(flow.SelectedNight!.Id,Is.EqualTo("ch1-n1"));
            }
        }
        [Test] public void Story_actions_cannot_be_used_from_title()
        {
            var flow = new RhythmScreenFlow(false); flow.OpenHowTo(100); flow.CloseHowTo();
            Assert.That(flow.StartSong(100),Is.False);
            Assert.That(flow.BackToEpisode(100),Is.False);
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.False);
            Assert.That(flow.HowToOpen,Is.False); Assert.That(flow.HowToSeen,Is.False);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Title));
        }
        [Test] public void Pager_has_three_pages_clamps_both_ends_and_resets_on_reopening()
        {
            var pager = new HowToPager();
            Assert.That(pager.PageCount,Is.EqualTo(3)); Assert.That(pager.IsFirst,Is.True);
            pager.Prev(); Assert.That(pager.Page,Is.EqualTo(0));
            Assert.That(pager.IsLast,Is.False);
            pager.Next(); Assert.That(pager.Page,Is.EqualTo(1)); Assert.That(pager.IsFirst,Is.False);
            pager.Next(); Assert.That(pager.IsLast,Is.True);
            pager.Next(); Assert.That(pager.Page,Is.EqualTo(2));
            pager.Prev(); Assert.That(pager.Page,Is.EqualTo(1)); Assert.That(pager.IsLast,Is.False);
            pager.Reset(); Assert.That(pager.IsFirst,Is.True); Assert.That(pager.Page,Is.EqualTo(0));
        }
    }
}
