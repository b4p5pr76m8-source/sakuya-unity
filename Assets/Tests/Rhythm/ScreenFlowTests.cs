#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public sealed class ScreenFlowTests
    {
        [Test] public void Title_opens_episode_before_song_and_first_visit_requires_closing_help()
        {
            var flow = new RhythmScreenFlow(false);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Title));
            Assert.That(flow.StartSong(),Is.False);
            flow.OpenEpisode();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.HowToOpen,Is.True);
            Assert.That(flow.HowToSeen,Is.False);
            Assert.That(flow.StartSong(),Is.False);
            flow.ShowTitle(); Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            flow.CloseHowTo();
            Assert.That(flow.HowToSeen,Is.True);
            Assert.That(flow.StartSong(),Is.False);
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.StartSong(),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
        }
        [Test] public void Closing_help_marks_seen_for_later_visits_and_new_sessions()
        {
            var flow = new RhythmScreenFlow(false); flow.OpenEpisode(); flow.CloseHowTo();
            flow.ShowTitle(); flow.OpenEpisode(); Assert.That(flow.HowToOpen,Is.False);
            var nextLaunch = new RhythmScreenFlow(flow.HowToSeen); nextLaunch.OpenEpisode();
            Assert.That(nextLaunch.HowToOpen,Is.False);
            nextLaunch.OpenHowTo(); Assert.That(nextLaunch.HowToOpen,Is.True);
            nextLaunch.CloseHowTo(); Assert.That(nextLaunch.HowToOpen,Is.False);
        }
        [Test] public void Result_retry_starts_song_directly_and_title_returns_to_episode()
        {
            var flow = new RhythmScreenFlow(true); flow.OpenEpisode(); flow.SelectNight(NightCatalog.All[0]); flow.StartSong(); flow.FinishSong();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Result));
            Assert.That(flow.StartSong(),Is.True);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
            Assert.That(flow.HowToOpen,Is.False);
            flow.FinishSong(); flow.OpenEpisode();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
        }
        [Test] public void Help_cannot_open_outside_episode_or_change_seen_without_opening()
        {
            var flow = new RhythmScreenFlow(false); flow.OpenHowTo(); flow.CloseHowTo(); flow.FinishSong();
            Assert.That(flow.HowToOpen,Is.False); Assert.That(flow.HowToSeen,Is.False);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Title));
        }
        [Test] public void Locked_nights_and_help_block_selection_and_details_controls()
        {
            var flow = new RhythmScreenFlow(false); flow.OpenEpisode();
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.False);
            flow.CloseHowTo();
            foreach (var night in NightCatalog.All)
                if (!night.Playable) Assert.That(flow.SelectNight(night),Is.False);
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.StartSong(),Is.False);
            Assert.That(flow.SelectNight(NightCatalog.All[0]),Is.True);
            Assert.That(flow.SelectedNight!.Id,Is.EqualTo("ch1-n1"));
            flow.OpenHowTo(); Assert.That(flow.HowToOpen,Is.True);
            Assert.That(flow.StartSong(),Is.False);
            flow.OpenEpisode(); Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.NightDetails));
            flow.CloseHowTo(); flow.OpenEpisode();
            Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Episode));
            Assert.That(flow.HowToOpen,Is.False);
        }
        [Test] public void Catalog_has_five_distinct_ids_and_only_first_night_is_playable()
        {
            Assert.That(NightCatalog.All.Count,Is.EqualTo(5));
            var ids = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < NightCatalog.All.Count; i++)
            {
                var night = NightCatalog.All[i];
                Assert.That(night.Number,Is.EqualTo(i+1)); Assert.That(ids.Add(night.Id),Is.True);
                Assert.That(night.Playable,Is.EqualTo(i == 0));
                Assert.That(night.SynopsisKey.Length > 0,Is.EqualTo(night.Playable));
            }
        }
        [TestCase(false,true)] [TestCase(true,false)]
        public void Auto_open_policy(bool seen, bool expected) =>
            Assert.That(HowToPolicy.ShouldAutoOpen(seen),Is.EqualTo(expected));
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
