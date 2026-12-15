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

        [TestCase(false)] [TestCase(true)]
        public void First_night_bow_begins_at_beat_278_with_or_without_stops(bool play)
        {
            var chart = JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
                "Assets/Rhythm/Charts/sakuya-theme-game.json")),new JsonSerializerOptions { IncludeFields = true })!;
            var session = new RhythmSession(chart,42);
            foreach (var n in session.Notes)
            {
                if (play && n.Status == NoteStatus.Pending)
                    session.Step(n.CloseTime,new[] { new PointerEvent(n.Id,PointerPhase.Down,n.X,n.Y,n.CloseTime) });
                else if (!play) n.Status = NoteStatus.Hit; // isolate a clear without charging
            }
            double start = BeatMath.BeatToSeconds(chart,278);
            session.Step(start,System.Array.Empty<PointerEvent>());
            Assert.That(session.Failed,Is.False);
            Assert.That(session.BowStartTime,Is.EqualTo(start).Within(1e-8));
            Assert.That(session.IsBowing(start),Is.True);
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
        public void First_night_small_tidy_and_large_finale_share_the_real_song_timeline()
        {
            var chart = JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
                "Assets/Rhythm/Charts/sakuya-theme-game.json")),new JsonSerializerOptions { IncludeFields = true })!;
            var a = new RhythmSession(chart,42); var b = new RhythmSession(chart,42);
            var inputs = a.Notes.Select(n => new PointerEvent(n.Id,PointerPhase.Down,n.X,n.Y,n.CloseTime))
                .Concat(a.Notes.Where(n => n.Kind == NoteKind.Hold).Select(n =>
                    new PointerEvent(n.Id,PointerPhase.Up,n.X,n.Y,n.CloseTime+n.HoldSeconds))).OrderBy(e => e.Time).ToArray();
            double end = BeatMath.BeatToSeconds(chart,chart.lengthBeats);
            a.Step(end,inputs);
            foreach (var e in inputs) b.Step(e.Time,new[] { e });
            b.Step(end,System.Array.Empty<PointerEvent>());
            Assert.That(a.Failed,Is.False); Assert.That(a.Score,Is.EqualTo(b.Score));
            Assert.That(a.TimeStops.Select(x => x.Kind),Is.EqualTo(b.TimeStops.Select(x => x.Kind)));
            Assert.That(a.TimeStops.Any(x => x.Kind == TimeStopKind.Large),Is.True);
            foreach (var stop in a.TimeStops.Where(x => x.Tidy != null))
            {
                Assert.That(stop.EndTime,Is.EqualTo(BeatMath.BeatToSeconds(chart,stop.TargetBeat+4)));
                Assert.That(stop.Tidy!.CollectedCount,Is.EqualTo(4));
                Assert.That(a.Knives.Any(k => k.CreatedTime >= stop.StartTime && k.CreatedTime < stop.EndTime),Is.False);
                Assert.That(a.Notes.Any(n => n.Status != NoteStatus.Removed && n.CloseTime >= stop.StartTime &&
                    n.CloseTime <= stop.RemovalEndTime && n.Kind == NoteKind.Tap),Is.False);
                for (int i = 0; i < 4; i++) Assert.That(stop.Tidy.Position(i,stop.EndTime),Is.EqualTo(RhythmConfig.TidyTablePlaces[i]));
            }
        }

        [Test]
        public void Both_real_first_night_showcases_build_and_complete_twelve_plate_feasts()
        {
            var chart = JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
                "Assets/Rhythm/Charts/sakuya-theme-game.json")),new JsonSerializerOptions { IncludeFields = true })!;
            foreach (double showcase in new[] {80.0,256.0})
                foreach (double lead in new[] {9.0,5.0})
                {
                    var session = new RhythmSession(chart,42,1);
                    // Keep the real chart and tempos; isolate the two charge timing paths.
                    foreach (var n in session.Notes) n.Status = NoteStatus.Hit;
                    var charge = session.Notes.First(n => n.Kind == NoteKind.Tap);
                    charge.Status = NoteStatus.Pending;
                    charge.CloseTime = BeatMath.BeatToSeconds(chart,showcase-lead);
                    session.Step(charge.CloseTime,new[] {new PointerEvent(1,PointerPhase.Down,charge.X,charge.Y,charge.CloseTime)});
                    double start = BeatMath.BeatToSeconds(chart,showcase);
                    session.Step(start,new[] {new PointerEvent(1,PointerPhase.Down,0,0,start)});
                    var stop = session.TimeStops.Single(); var feast = stop.Feast!;
                    Assert.That(stop.TargetBeat,Is.EqualTo(showcase)); Assert.That(feast,Is.Not.Null);
                    session.Step(stop.EndTime,System.Array.Empty<PointerEvent>());
                    Assert.That(feast.HitCount,Is.EqualTo(12)); Assert.That(session.Knives.Count,Is.EqualTo(12));
                    Assert.That(session.Knives.All(k => k.Automatic && k.ImpactTime < stop.EndTime),Is.True);
                    Assert.That(session.Knives.Select(k => k.PlateIndex),Is.EqualTo(RhythmConfig.FeastAutoOrder));
                    for (int i = 0; i < 12; i++)
                    {
                        var p = feast.Position(i,stop.EndTime+0.3);
                        Assert.That(p.x,Is.EqualTo(RhythmConfig.FeastTablePlaces[i].x).Within(1e-7));
                        Assert.That(p.y,Is.EqualTo(RhythmConfig.FeastTablePlaces[i].y).Within(1e-7));
                    }
                }
        }

        [Test]
        public void Every_half_beat_charge_in_shipped_song_gets_a_stop_by_next_showcase_end()
        {
            var chart = JsonSerializer.Deserialize<ChartData>(File.ReadAllText(Path.Combine(Root(),
                "Assets/Rhythm/Charts/sakuya-theme-game.json")),new JsonSerializerOptions { IncludeFields = true })!;
            double lastNoteBeat = chart.events.Where(e => e.kind == "dish" || e.kind == "cirno").Max(e => e.beat);
            // Include the reported fractional-beat regression as well as the full half-beat sweep.
            var chargeBeats = Enumerable.Range(0,(int)(chart.lengthBeats * 2) + 1).Select(i => i * 0.5)
                .Concat(new[] {72.03});
            foreach (double beat in chargeBeats)
            {
                var session = new RhythmSession(chart,42,1);
                // Isolate a charge at any song time without altering the shipped chart's
                // tempos, showcases or last-note cutoff, or causing unrelated misses.
                foreach (var note in session.Notes) note.Status = NoteStatus.Hit;
                var chargeNote = session.Notes.First(n => n.Kind == NoteKind.Tap);
                chargeNote.Status = NoteStatus.Pending;
                chargeNote.CloseTime = BeatMath.BeatToSeconds(chart,beat);
                session.Step(chargeNote.CloseTime,new[] {new PointerEvent(chargeNote.Id,PointerPhase.Down,
                    chargeNote.X,chargeNote.Y,chargeNote.CloseTime)});
                Assert.That(session.ChargeEarnedCount,Is.EqualTo(1),$"Charge at beat {beat}");

                double nextShowcase = chart.fevers.Where(f => f.beat > beat).Select(f => f.beat)
                    .DefaultIfEmpty(double.PositiveInfinity).Min();
                double deadline = System.Math.Min(lastNoteBeat,nextShowcase + RhythmConfig.FeverSectionBeats);
                double earliestTarget = System.Math.Ceiling((beat + RhythmConfig.NowLeadBeats) /
                    RhythmConfig.BeatsPerBar) * RhythmConfig.BeatsPerBar;
                if (earliestTarget > lastNoteBeat && session.PendingTimeStop == null) continue;
                if (session.PendingTimeStop == null)
                {
                    session.Step(BeatMath.BeatToSeconds(chart,deadline),System.Array.Empty<PointerEvent>());
                    Assert.That(session.TimeStops,Is.Not.Empty,$"Unscheduled charge at beat {beat}");
                    Assert.That(session.TimeStops[0].TargetBeat,Is.LessThanOrEqualTo(deadline),$"Charge at beat {beat}");
                }
                else
                    Assert.That(session.PendingTimeStop.TargetBeat,Is.LessThanOrEqualTo(deadline),$"Charge at beat {beat}");
            }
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
