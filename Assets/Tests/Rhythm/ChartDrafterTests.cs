#nullable enable
using System;
using System.Linq;
using NUnit.Framework;

namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class ChartDrafterTests
    {
        private static ChartDraftSection Section(double start, double end, double density, int maxHalfBeatRun = int.MaxValue) =>
            new ChartDraftSection { StartBeat = start, EndBeat = end, Density = density, MaxHalfBeatRun = maxHalfBeatRun };
        private static ChartDraftPlan Plan(params ChartDraftSection[] sections) => new ChartDraftPlan {
            Bpm = 146, OffsetSeconds = 0.403, LengthBeats = 64, Sections = sections };
        private static double[] Accents(int length = 64) => Enumerable.Range(0, length * 4).Select(i => (i % 11) / 10.0).ToArray();
        private static string[] Snapshot(ChartData chart) => chart.events.Select(e =>
            FormattableString.Invariant($"{e.beat}:{e.kind}:{e.x}:{e.y}")).ToArray();

        [TestCase(true)]
        [TestCase(false)]
        public void Draft_on_beat_only_filters_offbeats_even_when_they_are_stronger(bool onBeatOnly)
        {
            var strength = Enumerable.Range(0, 64 * 4).Select(i => i % 4 == 2 ? 1.0 : 0.0).ToArray();
            var section = Section(0.5, 16, 0.5, 0);
            section.OnBeatOnly = onBeatOnly;
            var chart = ChartDrafter.Draft(strength, Plan(section));
            Assert.That(chart.events.Length, Is.EqualTo(8));
            Assert.That(chart.events.All(e => e.beat % 1 == (onBeatOnly ? 0 : 0.5)), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        public void One_beat_limit_counts_notes_and_crosses_section_boundaries(int limit)
        {
            var a=Section(0,8,1); var b=Section(8,16,1);
            a.OnBeatOnly=b.OnBeatOnly=true;
            a.MaxOneBeatRun=b.MaxOneBeatRun=limit;
            var plan=Plan(a,b); plan.CirnoBeats=new[] {8.0};
            var chart=ChartDrafter.Draft(Accents(),plan);
            int run=1, longest=1;
            for(int i=1;i<chart.events.Length;i++)
            {
                run=chart.events[i].beat-chart.events[i-1].beat==1 ? run+1 : 1;
                longest=Math.Max(longest,run);
            }
            if (limit==0) Assert.That(longest,Is.GreaterThan(4));
            else Assert.That(longest,Is.LessThanOrEqualTo(limit));
            Assert.That(chart.events.Count(e => e.kind=="cirno"),Is.EqualTo(1));
        }
        [Test]
        public void Negative_one_beat_limit_is_rejected()
        {
            var s=Section(0,8,1); s.MaxOneBeatRun=-1;
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(Accents(),Plan(s)));
        }

        [Test]
        public void Draft_on_beat_only_rejects_a_planned_offbeat_hold()
        {
            var section = Section(0, 64, 0.5); section.OnBeatOnly = true;
            var plan = Plan(section); plan.CirnoBeats = new[] { 20.5 };
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(Accents(), plan));
            section.OnBeatOnly = false;
            Assert.DoesNotThrow(() => ChartDrafter.Draft(Accents(), plan));
        }

        [Test]
        public void Draft_on_beat_bonus_outweighs_a_slightly_stronger_offbeat()
        {
            var strength = new double[64 * 4];
            strength[4] = 0.5; strength[2] = 0.55;
            var chart = ChartDrafter.Draft(strength, Plan(Section(0, 2, 0.5, 1)));
            Assert.That(chart.events.Select(e => e.beat), Is.EqualTo(new[] { 1.0 }));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void Draft_limits_half_beat_runs_including_holds(int limit)
        {
            var plan = Plan(Section(0, 64, 2, limit));
            plan.CirnoBeats = new[] { 20.0, 40.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(chart.events.Count(e => e.kind == "cirno"), Is.EqualTo(2));
            int run = 1;
            for (int i = 1; i < chart.events.Length; i++)
            {
                double gap = chart.events[i].beat - chart.events[i - 1].beat;
                run = gap == 0.5 ? run + 1 : 1;
                Assert.That(run, Is.LessThanOrEqualTo(Math.Max(1, limit)));
                if (limit <= 1) Assert.That(gap, Is.GreaterThanOrEqualTo(1));
            }
            Assert.That(Snapshot(chart), Is.EqualTo(Snapshot(ChartDrafter.Draft(Accents(), plan))));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Draft_checks_later_section_limit_even_when_inserting_before_a_hold(bool reverseSections)
        {
            var sections = new[] { Section(0, 2, 2, 2), Section(2, 6, 0.25, 1) };
            var plan = Plan(reverseSections ? sections.Reverse().ToArray() : sections);
            plan.CirnoBeats = new[] { 2.0 };
            var strength = new double[64 * 4];
            strength[6] = 1; // Would precede the already planned hold by half a beat.
            var chart = ChartDrafter.Draft(strength, plan);
            Assert.That(chart.events.Any(e => e.beat == 1.5), Is.False);
            Assert.That(chart.events.Where(e => e.beat < 2).Count(), Is.LessThan(4));
            Assert.That(chart.events.Count(e => e.beat >= 2), Is.EqualTo(1));
        }

        [Test]
        public void Draft_uses_later_section_limit_for_a_run_crossing_the_boundary()
        {
            var plan = Plan(Section(0, 1, 1, 1), Section(1, 3, 2, 2));
            var strength = new double[64 * 4];
            strength[2] = 1; strength[4] = 0.8; strength[6] = 0.7;
            var chart = ChartDrafter.Draft(strength, plan);
            Assert.That(chart.events.Any(e => e.beat == 0.5), Is.True);
            Assert.That(chart.events.Any(e => e.beat == 1), Is.True);
            Assert.That(chart.events.Any(e => e.beat == 1.5), Is.False);
        }

        [Test]
        public void Draft_rejects_a_candidate_that_joins_two_selected_notes_into_a_triple()
        {
            var strength = new double[64 * 4];
            strength[0] = 1; strength[4] = 0.9; strength[2] = 0.85;
            var chart = ChartDrafter.Draft(strength, Plan(Section(0, 1.5, 2, 2)));
            Assert.That(chart.events.Select(e => e.beat), Is.EqualTo(new[] { 0.0, 1.0 }));
        }

        [Test]
        public void Draft_is_deterministic()
        {
            var plan = Plan(Section(0, 64, 1));
            plan.CirnoBeats = new[] { 20.0 };
            plan.FeverBeats = new[] { 40.0 };
            var strength = Accents();
            var before = strength.ToArray();
            var a = ChartDrafter.Draft(strength, plan);
            var b = ChartDrafter.Draft(strength, plan);
            Assert.That(Snapshot(a), Is.EqualTo(Snapshot(b)));
            Assert.That(strength, Is.EqualTo(before));
            Assert.That(a.tempos[0].bpm, Is.EqualTo(plan.Bpm));
            Assert.That(a.offsetSeconds, Is.EqualTo(plan.OffsetSeconds));
            Assert.That(a.lengthBeats, Is.EqualTo(plan.LengthBeats));
            Assert.That(a.fevers.Select(f => f.beat), Is.EqualTo(plan.FeverBeats));
        }

        [Test]
        public void Draft_places_notes_only_on_half_beats_with_strong_accents_first()
        {
            var strength = new double[64 * 4];
            strength[1] = 1; // Quarter-beat accent must not be shifted to a half beat.
            strength[2] = 0.8; strength[4] = 0.8; strength[8] = 0.9; strength[10] = 0.7;
            var chart = ChartDrafter.Draft(strength, Plan(Section(0, 4, 0.5)));
            Assert.That(chart.events.Select(e => e.beat), Is.EqualTo(new[] { 1.0, 2.0 }));
            Assert.That(chart.events.All(e => e.beat % 0.5 == 0), Is.True);
        }

        [Test]
        public void Draft_respects_density_per_section()
        {
            var plan = Plan(Section(0, 16, 0.5), Section(16, 32, 0.75), Section(32, 48, 1), Section(48, 64, 1.25));
            plan.CirnoBeats = new[] { 20.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(plan.Sections.Select(s => chart.events.Count(e => e.beat >= s.StartBeat && e.beat < s.EndBeat)),
                Is.EqualTo(new[] { 8, 12, 16, 20 }));
        }

        [Test]
        public void Draft_leaves_rest_ranges_empty()
        {
            var plan = Plan(Section(0, 64, 1));
            plan.RestRanges = new[] { new ChartDraftRange { StartBeat = 8, EndBeat = 16 },
                new ChartDraftRange { StartBeat = 40, EndBeat = 44 } };
            plan.FeverBeats = new[] { 32.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(chart.events.Any(e => plan.RestRanges.Any(r => e.beat >= r.StartBeat && e.beat < r.EndBeat)), Is.False);
        }

        [Test]
        public void Draft_result_passes_validator()
        {
            var plan = Plan(Section(0, 64, 1.25));
            plan.FeverBeats = new[] { 32.0 };
            plan.CirnoBeats = new[] { 20.0, 60.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(ChartValidator.Validate(chart), Is.Empty);
            Assert.That(chart.events.Where(e => e.kind == "bonus").Count(), Is.InRange(8, 12));
            Assert.That(chart.events.Where(e => e.kind == "bonus").All(e => e.beat >= 34 && e.beat < 41), Is.True);
            Assert.That(chart.events.Where(e => e.kind != "bonus").Any(e => e.beat == 32 || (e.beat >= 41 && e.beat < 47)), Is.False);
            AssertGeometry(chart);
        }

        [Test]
        public void Draft_keeps_hold_window_clear()
        {
            var plan = Plan(Section(0, 64, 2));
            plan.CirnoBeats = new[] { 20.0, 40.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(chart.events.Where(e => e.kind == "cirno").Select(e => e.beat), Is.EqualTo(plan.CirnoBeats));
            foreach (double h in plan.CirnoBeats)
            {
                Assert.That(chart.events.Any(e => e.kind == "dish" && e.beat >= h && e.beat < h + 2), Is.False);
                Assert.That(chart.events.Any(e => e.kind == "dish" && e.beat == h + 2), Is.True);
            }
            AssertGeometry(chart);
        }

        [Test]
        public void Draft_caps_density_when_fever_restrictions_leave_too_few_slots()
        {
            var plan = Plan(Section(0, 16, 1.25));
            plan.FeverBeats = new[] { 0.0 };
            var chart = ChartDrafter.Draft(Accents(), plan);
            Assert.That(chart.events.Count(e => e.kind == "dish"), Is.EqualTo(19));
        }

        [Test]
        public void Draft_strong_runs_follow_a_circle()
        {
            var plan = Plan(Section(0, 16, 2));
            var chart = ChartDrafter.Draft(Enumerable.Repeat(1.0, 64 * 4).ToArray(), plan);
            var notes = chart.events;
            double cx = notes[0].x < 960 ? 550 : 1370;
            foreach (var e in notes)
                Assert.That(Math.Pow(e.x - cx, 2) + Math.Pow(e.y - 500, 2), Is.EqualTo(250 * 250).Within(0.001));
            for (int i = 4; i < notes.Length; i++)
            {
                Assert.That(notes[i].x, Is.EqualTo(notes[i - 4].x));
                Assert.That(notes[i].y, Is.EqualTo(notes[i - 4].y));
            }
            AssertGeometry(chart);
        }

        [Test]
        public void Draft_rejects_conflicting_holds_and_invalid_input()
        {
            var plan = Plan(Section(0, 64, 1));
            plan.RestRanges = new[] { new ChartDraftRange { StartBeat = 20, EndBeat = 24 } };
            plan.CirnoBeats = new[] { 19.0 };
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(Accents(), plan));
            plan.CirnoBeats = Array.Empty<double>();
            plan.Sections = new[] { Section(0, 20, 1), Section(10, 64, 1) };
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(Accents(), plan));
            plan.Sections = new[] { Section(0, 64, 1) };
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(new double[4], plan));
            var strength = Accents(); strength[0] = double.NaN;
            Assert.Throws<ArgumentException>(() => ChartDrafter.Draft(strength, plan));
        }

        internal static void AssertGeometry(ChartData chart)
        {
            var normals = chart.events.Where(e => e.kind != "bonus").ToArray();
            for (int i = 1; i < normals.Length; i++)
            {
                Assert.That(normals[i].beat - normals[i - 1].beat, Is.GreaterThanOrEqualTo(0.5));
                double distance = Math.Sqrt(Math.Pow(normals[i].x - normals[i - 1].x, 2) + Math.Pow(normals[i].y - normals[i - 1].y, 2));
                Assert.That(distance, Is.InRange(300.0, 700.0));
            }
            foreach (var e in normals.Where(e => e.kind == "dish"))
            {
                Assert.That(e.x, Is.InRange(300.0, 1620.0));
                Assert.That(e.y, Is.InRange(250.0, 800.0));
                Assert.That(Math.Abs(e.x - 960) <= 210 && Math.Abs(e.y - 640) <= 130, Is.False);
            }
        }
    }
}
