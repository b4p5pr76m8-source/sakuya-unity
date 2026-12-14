#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public sealed class AchievementTests
    {
        private static ChartEvent Dish(double beat) => new ChartEvent { beat = beat, kind = "dish", x = 700, y = 420 };
        private static ChartData Chart(bool failure = false) => new ChartData
        {
            tempos = new[] { new TempoPoint { beat = 0, bpm = 120 } }, lengthBeats = 110,
            fevers = new[] { new FeverSection { beat = 24 }, new FeverSection { beat = 64 } },
            events = Enumerable.Range(1,16).Select(i => Dish(i))
                .Concat(Enumerable.Range(40,16).Select(i => Dish(i)))
                .Concat(new[] { new ChartEvent { beat = 26, kind = "bonus", x = 900, y = 420 } })
                .Concat(failure ? Enumerable.Range(80,20).Select(i => Dish(i)) : Array.Empty<ChartEvent>()).ToArray()
        };
        private static void Hit(RhythmSession session, Note note, double delta = 0)
        {
            double time = note.CloseTime+delta;
            session.Step(time,new[] { new PointerEvent(note.Id,PointerPhase.Down,note.X,note.Y,time) });
        }
        private static RhythmSession Play(ChartData chart, int stops = 0, double delta = 0, bool missFirst = false)
        {
            var session = new RhythmSession(chart,42);
            int watchIndex = 0;
            foreach (var note in session.Notes.OrderBy(n => n.CloseTime))
            {
                if (note.Kind == NoteKind.Bonus || (missFirst && note.Id == 0)) continue;
                if (note.Kind == NoteKind.Watch)
                { if (watchIndex++ < stops) Hit(session,note); }
                else if (note.CloseTime < BeatMath.BeatToSeconds(chart,80)) Hit(session,note,delta);
            }
            // Failure is checked before the track's end, as in the runtime bootstrap.
            double endBeat = chart.events.Any(e => e.beat >= 80) ? 100 : chart.lengthBeats;
            session.Step(BeatMath.BeatToSeconds(chart,endBeat),Array.Empty<PointerEvent>());
            return session;
        }
        [Test] public void Clear_requires_finishing_without_failure()
        {
            Assert.That(RhythmAchievements.Evaluate(Play(Chart())) & NightAchievement.Clear,Is.EqualTo(NightAchievement.Clear));
            Assert.That(RhythmAchievements.Evaluate(Play(Chart(true))) & NightAchievement.Clear,Is.EqualTo(NightAchievement.None));
            Assert.That(RhythmAchievements.Evaluate(new RhythmSession(Chart(),42)),Is.EqualTo(NightAchievement.None));
        }
        [Test] public void Full_combo_requires_clear_and_zero_normal_misses()
        {
            var full = Play(Chart()); var missed = Play(Chart(),missFirst:true);
            Assert.That(full.MissCount,Is.EqualTo(0)); Assert.That(missed.MissCount,Is.EqualTo(1));
            Assert.That(RhythmAchievements.Evaluate(full) & NightAchievement.FullCombo,Is.EqualTo(NightAchievement.FullCombo));
            Assert.That(RhythmAchievements.Evaluate(missed) & NightAchievement.FullCombo,Is.EqualTo(NightAchievement.None));
        }
        [Test] public void Rank_S_requires_clear_and_S_accuracy()
        {
            var perfect = Play(Chart()); var good = Play(Chart(),delta:0.1);
            Assert.That(perfect.FinalRank,Is.EqualTo(Rank.S)); Assert.That(good.FinalRank,Is.EqualTo(Rank.C));
            Assert.That(RhythmAchievements.Evaluate(perfect) & NightAchievement.RankS,Is.EqualTo(NightAchievement.RankS));
            Assert.That(RhythmAchievements.Evaluate(good) & NightAchievement.RankS,Is.EqualTo(NightAchievement.None));
        }
        [TestCase(0,false)] [TestCase(1,false)] [TestCase(2,true)]
        public void Time_stop_achievement_counts_activations_not_available_watches(int stops, bool earned)
        {
            var session = Play(Chart(),stops);
            Assert.That(session.TimeStopCount,Is.EqualTo(stops));
            Assert.That((RhythmAchievements.Evaluate(session) & NightAchievement.TwoTimeStops) != 0,Is.EqualTo(earned));
            session.Step(1000,Array.Empty<PointerEvent>());
            Assert.That(session.TimeStopCount,Is.EqualTo(stops));
        }
        [Test] public void Failed_song_can_only_earn_two_time_stops()
        {
            var session = Play(Chart(true),2);
            Assert.That(session.Failed,Is.True); Assert.That(session.Finished,Is.False);
            Assert.That(session.TimeStopCount,Is.EqualTo(2));
            Assert.That(RhythmAchievements.Evaluate(session),Is.EqualTo(NightAchievement.TwoTimeStops));
        }
        [Test] public void Missed_bonus_and_watch_do_not_break_full_combo_or_S()
        {
            var session = Play(Chart(),1);
            Assert.That(session.Notes.Any(n => n.Kind == NoteKind.Bonus && n.Status == NoteStatus.Missed),Is.True);
            Assert.That(session.Notes.Any(n => n.Kind == NoteKind.Watch && n.Status == NoteStatus.Missed),Is.True);
            Assert.That(session.MissCount,Is.EqualTo(0));
            Assert.That(RhythmAchievements.Evaluate(session),Is.EqualTo(NightAchievement.Clear | NightAchievement.FullCombo | NightAchievement.RankS));
        }
        [Test] public void Merge_never_loses_previous_flags_and_only_reports_first_acquisitions()
        {
            for (int previous = 0; previous < 16; previous++)
            for (int earned = 0; earned < 16; earned++)
            {
                var merge = RhythmAchievements.Merge((NightAchievement)previous,(NightAchievement)earned);
                Assert.That((int)merge.Combined,Is.EqualTo(previous | earned));
                Assert.That((int)merge.NewlyEarned,Is.EqualTo(earned & ~previous));
                var repeat = RhythmAchievements.Merge(merge.Combined,(NightAchievement)earned);
                Assert.That(repeat.NewlyEarned,Is.EqualTo(NightAchievement.None));
                Assert.That(repeat.Combined,Is.EqualTo(merge.Combined));
            }
        }
    }
}
