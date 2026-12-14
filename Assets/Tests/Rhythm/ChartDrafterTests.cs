#nullable enable
using System;
using System.Linq;
using NUnit.Framework;

namespace Sakuya.Rhythm.Tests
{
    [TestFixture]
    public class ChartDrafterTests
    {
        private static ChartDraftSection Section(double start, double end, double density) =>
            new ChartDraftSection { StartBeat = start, EndBeat = end, Density = density };
        private static ChartDraftPlan Plan(params ChartDraftSection[] sections) => new ChartDraftPlan {
            Bpm = 146, OffsetSeconds = 0.403, LengthBeats = 64, Sections = sections };
        private static double[] Accents(int length = 64) => Enumerable.Range(0, length * 4).Select(i => (i % 11) / 10.0).ToArray();
        private static string[] Snapshot(ChartData chart) => chart.events.Select(e =>
            FormattableString.Invariant($"{e.beat}:{e.kind}:{e.x}:{e.y}")).ToArray();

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
