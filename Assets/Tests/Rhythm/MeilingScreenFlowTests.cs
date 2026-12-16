#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MeilingScreenFlowTests
    {
        [TestCase(0,0)] [TestCase(0,1)] [TestCase(1,0)] [TestCase(1,1)]
        [TestCase(2,0)] [TestCase(2,1)] [TestCase(3,0)] [TestCase(3,1)]
        public void Automatic_help_selects_pages_from_each_nights_saved_state(int mask,int selected)
        {
            var seen=NightCatalog.All.Take(2).Where((n,i) => (mask & (1<<i))!=0).Select(n => n.Id);
            var flow=new RhythmScreenFlow(seen); flow.OpenEpisode();
            Assert.That(flow.SelectNight(NightCatalog.All[selected]),Is.True);
            bool read=(mask & (1<<selected))!=0;
            Assert.That(flow.StartSong(1),Is.EqualTo(read)); Assert.That(flow.HowToOpen,Is.EqualTo(!read));
            if(read) return;
            var expected=selected==1 && (mask & 1)!=0 ? new[]{HowToPage.Tower} :
                new[]{HowToPage.Dish,HowToPage.Cirno,selected==1 ? HowToPage.Tower : HowToPage.TimeStop};
            Assert.That(flow.HowToPages,Is.EqualTo(expected));
            flow.CloseHowTo(); Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
            Assert.That(flow.HasSeenHowTo(NightCatalog.All[selected].Id),Is.True);
            int other=1-selected;
            Assert.That(flow.HasSeenHowTo(NightCatalog.All[other].Id),Is.EqualTo((mask & (1<<other))!=0));
        }
        [TestCase(0)] [TestCase(1)]
        public void Manual_help_always_has_three_pages_and_marks_only_selected_night(int selected)
        {
            var flow=new RhythmScreenFlow(Array.Empty<string>()); flow.OpenEpisode(); flow.SelectNight(NightCatalog.All[selected]);
            flow.OpenHowTo(1);
            Assert.That(flow.HowToPages.Count,Is.EqualTo(3));
            Assert.That(flow.HowToPages[2],Is.EqualTo(selected==0 ? HowToPage.TimeStop : HowToPage.Tower));
            var pager=new HowToPager(flow.HowToPages.Count);
            pager.Next(); pager.Next(); Assert.That(pager.IsLast,Is.True);
            flow.CloseHowTo(); Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Story));
            Assert.That(flow.HasSeenHowTo(NightCatalog.All[1-selected].Id),Is.False);
            pager.SetPageCount(1); pager.Next(); pager.Prev();
            Assert.That(pager.Page,Is.Zero); Assert.That(pager.IsFirst && pager.IsLast,Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => pager.SetPageCount(0));
        }
        [TestCase(null,0)] [TestCase("ch1-n2",1)] [TestCase("ch1-n3",0)] [TestCase("unknown",0)]
        public void Last_played_night_selects_a_playable_tile_only(string? id,int expected)
        {
            var flow=new RhythmScreenFlow(Array.Empty<string>(),id);
            Assert.That(flow.SelectedNight,Is.SameAs(NightCatalog.All[expected]));
        }
        [Test]
        public void Second_night_retry_and_switching_back_preserve_first_night_rules()
        {
            var flow=new RhythmScreenFlow(Array.Empty<string>(),"ch1-n2"); flow.OpenEpisode(); flow.SelectNight(NightCatalog.All[1]);
            flow.StartSong(1); flow.CloseHowTo(); flow.FinishSong(); flow.StartSong();
            Assert.That(flow.SelectedNight,Is.SameAs(NightCatalog.All[1])); Assert.That(flow.Screen,Is.EqualTo(RhythmScreen.Song));
            flow.FinishSong(); flow.OpenEpisode(); flow.SelectNight(NightCatalog.All[0]); flow.StartSong(1);
            Assert.That(flow.HowToPages,Is.EqualTo(new[]{HowToPage.Dish,HowToPage.Cirno,HowToPage.TimeStop}));
            var first=NightCatalog.All[0]; var second=NightCatalog.All[1];
            Assert.That(first.UsesComboCharge,Is.True); Assert.That(second.UsesComboCharge,Is.False);
            Assert.That(first.ChargeCombo,Is.EqualTo(6)); Assert.That(second.Playable,Is.True);
            Assert.That(first.BowBeats,Is.EqualTo(6)); Assert.That(second.BowBeats,Is.EqualTo(12));
            Assert.That(first.StoryKey,Is.EqualTo("night1Synopsis")); Assert.That(first.StoryLastLineKey,Is.EqualTo("ch1-n1StoryLast"));
            Assert.That(second.StoryKey,Is.EqualTo("night2Synopsis")); Assert.That(second.StoryLastLineKey,Is.EqualTo("ch1-n2StoryLast"));
            Assert.That(FoodCourse.AtJudgementBeat(58,second),Is.EqualTo(FoodKind.Soup));
            Assert.That(FoodCourse.AtJudgementBeat(58,first),Is.EqualTo(FoodKind.Salad));
            Assert.That(FoodCourse.AtJudgementBeat(126,second),Is.EqualTo(FoodKind.Steak));
            Assert.That(FoodCourse.AtJudgementBeat(192,second),Is.EqualTo(FoodKind.Pudding));
            foreach(double beat in new[]{0.0,16,58,64,125,126,160,192,256,283})
                Assert.That(FoodCourse.AtJudgementBeat(beat),Is.EqualTo(FoodCourse.AtJudgementBeat(beat,first)));
        }
    }
}
