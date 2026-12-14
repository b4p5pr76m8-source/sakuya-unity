#nullable enable
#if !UNITY_5_3_OR_NEWER
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    // JsonUtility is used by the Editor menu. .NET checks the same field-based data offline.
    [TestFixture]
    public class ShippedChartTests
    {
        private static string Root()
        {
            var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName,"Assets/Rhythm/Charts/sakuya-theme-game.json"))) root = root.Parent;
            Assert.That(root, Is.Not.Null);
            return root!.FullName;
        }

        [Test]
        public void Short_chart_meets_beginner_plan_and_repeated_stops_keep_chart_times()
        {
            var chart = JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
                "Assets/Rhythm/Charts/sakuya-theme-game.json")),new JsonSerializerOptions { IncludeFields = true })!;
            Assert.That(ChartValidator.Validate(chart), Is.Empty);
            Assert.That(chart.lengthBeats, Is.EqualTo(284));
            Assert.That(chart.offsetSeconds, Is.EqualTo(0.403));
            Assert.That(chart.tempos.Single().bpm, Is.EqualTo(146));
            var normals = chart.events.Where(e => e.kind != "bonus").ToArray();
            Assert.That(normals.Length, Is.EqualTo(96));
            Assert.That(normals.Length, Is.InRange(90,110));
            Assert.That(normals.All(e => e.beat % 1 == 0), Is.True);
            Assert.That(normals.Where(e => e.kind == "cirno").Select(e => e.beat), Is.EqualTo(new[] {60.0,140.0}));
            Assert.That(chart.fevers.Select(f => f.beat), Is.EqualTo(new[] {80.0,256.0}));
            Assert.That(chart.events.Any(e => e.beat < 16 || (e.beat >= 144 && e.beat < 160) || e.beat >= 272), Is.False);
            foreach (var fever in chart.fevers)
                Assert.That(chart.events.Count(e => e.kind == "bonus" && e.beat >= fever.beat && e.beat < fever.beat+9), Is.EqualTo(10));
            ChartDrafterTests.AssertGeometry(chart);
            double gaugeBeat = chart.fevers[0].beat - RhythmConfig.AnticipationBeats;
            Assert.That(normals.Count(e => e.beat < gaugeBeat), Is.GreaterThanOrEqualTo(RhythmConfig.DefaultChargeCombo));
            var session = new RhythmSession(chart,42);
            int pointer = 0;
            foreach (var note in normals.Where(e => e.beat < gaugeBeat))
            {
                double time = BeatMath.BeatToSeconds(chart,note.beat);
                session.Step(time,new[] { new PointerEvent(pointer++,PointerPhase.Down,note.x,note.y,time) });
            }
            session.Step(BeatMath.BeatToSeconds(chart,gaugeBeat),System.Array.Empty<PointerEvent>());
            Assert.That(session.TimeStopCount,Is.GreaterThanOrEqualTo(1));
            Assert.That(session.TimeStops.Any(f => f.Kind == TimeStopKind.Small),Is.True);
            Assert.That(session.Notes.Any(n => n.Kind == NoteKind.Watch),Is.False);
            Assert.That(session.Notes.Select(n => n.CloseTime),Is.EqualTo(normals.Select(n => BeatMath.BeatToSeconds(chart,n.beat))));
        }

        [Test]
        public void Short_accent_map_is_the_exact_requested_splice()
        {
            var original = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(),"docs/charts/sakuya-theme-accents.json"))).RootElement;
            var shortened = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root(),"docs/charts/sakuya-theme-game-accents.json"))).RootElement;
            foreach (string key in new[] {"bpm","offset","grid"})
                Assert.That(shortened.GetProperty(key).GetRawText(), Is.EqualTo(original.GetProperty(key).GetRawText()));
            var source = original.GetProperty("strength").EnumerateArray().Select(e => e.GetDouble()).ToArray();
            var expected = source.Take(256).Concat(source.Skip(512).Take(320)).Concat(source.Skip(1088).Take(558));
            Assert.That(shortened.GetProperty("strength").EnumerateArray().Select(e => e.GetDouble()), Is.EqualTo(expected));
        }

        [Test]
        public void Sakuya_theme_chart_has_no_validation_errors()
        {
            var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName,"Assets/Rhythm/Charts/sakuya-theme.json"))) root = root.Parent;
            Assert.That(root, Is.Not.Null);
            string json = File.ReadAllText(Path.Combine(root!.FullName,"Assets/Rhythm/Charts/sakuya-theme.json"));
            var chart = JsonSerializer.Deserialize<ChartData>(json,new JsonSerializerOptions { IncludeFields = true });
            Assert.That(ChartValidator.Validate(chart!), Is.Empty);
            var normals = chart!.events.Where(e => e.kind != "bonus").ToArray();
            Assert.That(normals.Length, Is.InRange(200, 220));
            Assert.That(normals.Count(e => e.beat <= 140), Is.GreaterThanOrEqualTo(30));
            Assert.That(normals.Where(e => e.kind == "cirno").Select(e => e.beat),
                Is.EqualTo(new[] { 60.0, 124.0, 204.0, 268.0 }));
            Assert.That(chart.fevers.Select(f => f.beat), Is.EqualTo(new[] { 144.0, 384.0 }));
            foreach (var fever in chart.fevers)
                Assert.That(chart.events.Count(e => e.kind == "bonus" && e.beat >= fever.beat && e.beat < fever.beat + 9), Is.EqualTo(10));
            int run = 1;
            for (int i = 1; i < normals.Length; i++)
            {
                double gap = normals[i].beat - normals[i - 1].beat;
                run = gap == 0.5 ? run + 1 : 1;
                Assert.That(run, Is.LessThanOrEqualTo(normals[i].beat < 288 ? 1 : 2));
            }
        }
    }
}
#endif
