#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class MeilingChartValidationTests
    {
        private static ChartData Chart() => new ChartData {lengthBeats=284,tempos=new[]{new TempoPoint{bpm=143}},
            towers=new[]{new TowerSection{beat=40,plates=5,fromLeft=true}},meilingFinale=new MeilingFinaleSection{beat=234}};
        [TestCase(35.5,false)] [TestCase(36,true)] [TestCase(57.5,true)] [TestCase(58,false)]
        [TestCase(217.5,false)] [TestCase(218,true)] [TestCase(283,true)]
        public void Reserved_windows_are_half_open(double beat,bool forbidden)
        {
            var c=Chart(); c.events=new[]{new ChartEvent{beat=beat,kind="dish",x=400,y=300}};
            Assert.That(ChartValidator.Validate(c).Count>0,Is.EqualTo(forbidden));
        }
        [TestCase(0)] [TestCase(-1)] [TestCase(-100)]
        public void Missing_and_nonpositive_finale_are_equivalent(double beat)
        {
            var c=Chart(); c.towers=null; c.meilingFinale=null;
            c.events=new[]{new ChartEvent{beat=250,kind="dish",x=400,y=300}};
            Assert.That(ChartValidator.Validate(c),Is.Empty);
            c.meilingFinale=new MeilingFinaleSection{beat=beat}; Assert.That(ChartValidator.Validate(c),Is.Empty);
        }
        [TestCase(3,5)] [TestCase(270,5)] [TestCase(40.5,5)] [TestCase(40,0)] [TestCase(40,-1)]
        [TestCase(double.NaN,5)] [TestCase(double.PositiveInfinity,5)]
        public void Invalid_tower_range_grid_or_plate_count_is_rejected(double beat,int plates)
        {
            var c=Chart(); c.towers![0].beat=beat; c.towers[0].plates=plates;
            Assert.That(ChartValidator.Validate(c),Is.Not.Empty);
        }
        [TestCase(61,false)] [TestCase(62,true)] [TestCase(63,true)]
        public void Tower_reservations_cannot_overlap(double next,bool valid)
        {
            var c=Chart(); c.towers=new[]{c.towers![0],new TowerSection{beat=next,plates=8}};
            Assert.That(ChartValidator.Validate(c).Count==0,Is.EqualTo(valid));
        }
        [TestCase(28,false)] [TestCase(27,true)] [TestCase(57,false)] [TestCase(58,true)]
        public void Fever_interval_cannot_overlap_tower_reservation(double fever,bool valid)
        {
            var c=Chart(); c.fevers=new[]{new FeverSection{beat=fever}};
            Assert.That(ChartValidator.Validate(c).Count==0,Is.EqualTo(valid));
        }
        [TestCase(0)] [TestCase(1)]
        public void Holds_cannot_reach_into_tower_or_finale(int region)
        {
            var c=Chart(); c.events=new[]{new ChartEvent{beat=region==0 ? 35 : 217,kind="cirno"}};
            Assert.That(ChartValidator.Validate(c),Is.Not.Empty);
        }
        [TestCase(15)] [TestCase(236.5)] [TestCase(284)] [TestCase(double.NaN)]
        public void Finale_must_have_valid_integer_beat_and_range(double beat)
        {
            var c=Chart(); c.meilingFinale!.beat=beat;
            Assert.That(ChartValidator.Validate(c),Is.Not.Empty);
        }
        [Test]
        public void Draft_rejects_conflicting_towers_and_holds_and_preserves_optional_legacy_shape()
        {
            var plan=new ChartDraftPlan {Bpm=143,LengthBeats=100,
                Sections=new[]{new ChartDraftSection{StartBeat=16,EndBeat=80,Density=0.5,OnBeatOnly=true}},
                Towers=new[]{new TowerSection{beat=40,plates=5}},CirnoBeats=new[]{35.0}};
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(new double[400],plan));
            plan.CirnoBeats=Array.Empty<double>();
            var c=ChartDrafter.Draft(new double[400],plan);
            Assert.That(ChartValidator.Validate(c),Is.Empty);
            Assert.That(c.events.Any(e => e.beat>=36 && e.beat<58),Is.False);
            plan.Towers=new[]{new TowerSection{beat=40,plates=0}};
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(new double[400],plan));
        }

        [TestCase(5, true)] [TestCase(5, false)]
        [TestCase(8, true)] [TestCase(8, false)]
        [TestCase(12, true)] [TestCase(12, false)]
        public void Draft_connects_dishes_to_slide_endpoints(int plates, bool fromLeft)
        {
            var tower = new TowerSection { beat = 40, plates = plates, fromLeft = fromLeft };
            var plan = new ChartDraftPlan { Bpm = 143, LengthBeats = 100,
                Sections = new[] {
                    new ChartDraftSection { StartBeat = 34, EndBeat = 36, Density = 0.5, OnBeatOnly = true },
                    new ChartDraftSection { StartBeat = 58, EndBeat = 60, Density = 0.5, OnBeatOnly = true } },
                Towers = new[] { tower } };
            var chart = ChartDrafter.Draft(new double[400], plan);
            Assert.That(ChartValidator.Validate(chart), Is.Empty);
            Assert.That(chart.events.Length, Is.EqualTo(2));
            var session = new RhythmSession(chart, 42, NightCatalog.All[1]);
            var checkpoints = session.Notes.Where(n => n.Tower != null).ToArray();
            Assert.That(checkpoints.Length, Is.EqualTo(4));
            Assert.That(checkpoints.Select(n => n.CloseTime), Is.EqualTo(
                new[] {42.0, 44.0, 45.0, 46.0}.Select(b => BeatMath.BeatToSeconds(chart, b))));
            AssertTravel(chart.events[0].x, chart.events[0].y, checkpoints[0].X, checkpoints[0].Y);
            AssertTravel(checkpoints[3].X, checkpoints[3].Y, chart.events[1].x, chart.events[1].y);
        }

        [TestCase(true)] [TestCase(false)]
        public void Draft_rejects_unreachable_hold_at_slide_boundary(bool before)
        {
            double hold = before ? 34 : 58;
            var plan = new ChartDraftPlan { Bpm = 143, LengthBeats = 100,
                Sections = new[] { new ChartDraftSection { StartBeat = hold, EndBeat = hold + 2,
                    Density = 0.5, OnBeatOnly = true } },
                CirnoBeats = new[] { hold },
                Towers = new[] { new TowerSection { beat = 40, plates = 5, fromLeft = !before } } };
            Assert.Throws<InvalidOperationException>(() => ChartDrafter.Draft(new double[400], plan));
        }

        [Test]
        public void Draft_does_not_exempt_travel_between_separate_towers()
        {
            var plan = new ChartDraftPlan { Bpm = 143, LengthBeats = 100,
                Towers = new[] {
                    new TowerSection { beat = 40, plates = 5, fromLeft = true },
                    new TowerSection { beat = 62, plates = 8, fromLeft = true } } };
            Assert.Throws<InvalidOperationException>(() => ChartDrafter.Draft(new double[400], plan));
        }

        private static void AssertTravel(double ax, double ay, double bx, double by)
        {
            double distance = Math.Sqrt(Math.Pow(ax - bx, 2) + Math.Pow(ay - by, 2));
            Assert.That(distance, Is.InRange(RhythmConfig.DraftMinTravel, RhythmConfig.DraftMaxTravel));
        }
    }
}
