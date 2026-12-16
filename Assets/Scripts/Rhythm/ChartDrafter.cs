#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuya.Rhythm
{
    /// <summary>Ranges are half-open: StartBeat is included, EndBeat is excluded.</summary>
    public class ChartDraftRange
    {
        public double StartBeat;
        public double EndBeat;
    }

    public sealed class ChartDraftSection : ChartDraftRange
    {
        // Normal notes per beat, including planned holds. Restrictions take priority.
        public double Density;
        // Maximum number of notes in a half-beat run; 0 and 1 both forbid pairs.
        public int MaxHalfBeatRun;
        // Zero keeps existing charts unrestricted. Counts notes, not gaps.
        public int MaxOneBeatRun;
        public bool OnBeatOnly;
    }

    public sealed class ChartDraftPlan
    {
        public TowerSection[] Towers = Array.Empty<TowerSection>();
        public MeilingFinaleSection? MeilingFinale;
        public double Bpm;
        public double OffsetSeconds;
        public int LengthBeats;
        public ChartDraftSection[] Sections = Array.Empty<ChartDraftSection>();
        public ChartDraftRange[] RestRanges = Array.Empty<ChartDraftRange>();
        public double[] FeverBeats = Array.Empty<double>();
        // Holds are explicit: conflicting plans are rejected rather than silently moved.
        public double[] CirnoBeats = Array.Empty<double>();
    }

    public static class ChartDrafter
    {
        private static bool Finite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);
        private static bool OnGrid(double beat) => Finite(beat) &&
            Math.Abs(beat / RhythmConfig.HalfBeat - Math.Round(beat / RhythmConfig.HalfBeat)) < RhythmConfig.BeatTolerance;
        private static bool Contains(ChartDraftRange range, double beat) => beat >= range.StartBeat && beat < range.EndBeat;
        private static bool Rest(ChartDraftPlan plan, double beat) => plan.RestRanges.Any(r => Contains(r, beat));
        private static bool ForbiddenNormal(ChartDraftPlan plan, double beat) => Rest(plan, beat) ||
            plan.Towers.Any(t => beat >= t.beat-RhythmConfig.TowerLeadBeats && beat < t.beat+RhythmConfig.TowerReservedEndBeats) ||
            (plan.MeilingFinale != null && plan.MeilingFinale.beat > 0 && beat >= plan.MeilingFinale.beat-RhythmConfig.MeilingFinaleLeadBeats) || plan.FeverBeats.Any(s =>
            Math.Abs(beat - s) < RhythmConfig.BeatTolerance ||
            (beat >= s + RhythmConfig.FeverSectionBeats && beat < s + RhythmConfig.FeverSectionBeats + RhythmConfig.FeverRecoveryBeats));

        /// <summary>Selects accents without quantizing quarter-beat samples. Returns a validated chart or rejects an invalid plan.</summary>
        public static ChartData Draft(double[] strength, ChartDraftPlan plan)
        {
            CheckPlan(strength, plan);
            var chart = new ChartData {
                tempos = new[] { new TempoPoint { bpm = plan.Bpm } }, offsetSeconds = plan.OffsetSeconds,
                lengthBeats = plan.LengthBeats, towers = plan.Towers, meilingFinale = plan.MeilingFinale,
                fevers = plan.FeverBeats.OrderBy(b => b).Select(b => new FeverSection { beat = b }).ToArray()
            };
            var normals = plan.CirnoBeats.Select(b => new ChartEvent {
                beat = b, kind = "cirno", x = RhythmConfig.TasselX, y = RhythmConfig.TasselY
            }).ToList();
            if (!RunsAllowed(normals.Select(e => e.beat), plan))
                throw new ArgumentException("Planned holds exceed the half-beat run limit.", nameof(plan));
            foreach (var section in plan.Sections.OrderBy(s => s.StartBeat))
            {
                int target = (int)Math.Round((section.EndBeat - section.StartBeat) * section.Density, MidpointRounding.AwayFromZero);
                int holds = normals.Count(e => e.kind == "cirno" && Contains(section, e.beat));
                var candidates = HalfBeats(section.StartBeat, section.EndBeat).Where(b =>
                    (!section.OnBeatOnly || b % 1 == 0) &&
                    !ForbiddenNormal(plan, b) && !plan.CirnoBeats.Any(h => b >= h && b < h + RhythmConfig.HoldBeats));
                int remaining = Math.Max(0, target - holds);
                foreach (double beat in Ranked(candidates, strength))
                {
                    if (remaining == 0) break;
                    if (!RunsAllowed(normals.Select(e => e.beat).Append(beat), plan)) continue;
                    normals.Add(new ChartEvent { beat = beat, kind = "dish" });
                    remaining--;
                }
            }
            normals = normals.OrderBy(e => e.beat).ToList();
            // Fixed tower notes constrain the dish immediately before/after each tower.
            var fixedNotes = new List<ChartEvent>();
            var towerPaths = new Dictionary<ChartEvent, ChartEvent[]>();
            foreach (var tower in plan.Towers)
            {
                var path = new ChartEvent[RhythmConfig.TowerNoteCount];
                for (int i=0;i<RhythmConfig.TowerNoteCount;i++)
                {
                    var p = RhythmConfig.TowerPathPosition(tower.plates,RhythmConfig.TowerNoteBeats[i]-RhythmConfig.TowerTraceStartBeat,true);
                    path[i] = new ChartEvent { beat = tower.beat+RhythmConfig.TowerNoteBeats[i], kind = "tower",
                        x = tower.fromLeft ? p.x : RhythmConfig.ScreenWidth-p.x, y = p.y };
                }
                fixedNotes.AddRange(path);
                towerPaths.Add(path[0], path);
            }
            var placement = normals.Concat(fixedNotes).OrderBy(e => e.beat).ToList();
            PlaceDishes(placement, strength, towerPaths);
            var events = new List<ChartEvent>(normals);
            foreach (double s in plan.FeverBeats)
            {
                var beats = Ranked(HalfBeats(s + RhythmConfig.BonusLeadBeats, s + RhythmConfig.FeverSectionBeats)
                    .Where(b => !Rest(plan, b)), strength).Take(RhythmConfig.DraftBonusCount).OrderBy(b => b).ToArray();
                if (beats.Length < RhythmConfig.DraftBonusMinCount)
                    throw new ArgumentException("Fever has too few non-rest half beats for bonuses.", nameof(plan));
                for (int i = 0; i < beats.Length; i++)
                {
                    double angle = i * 2 * Math.PI / beats.Length;
                    events.Add(new ChartEvent { beat = beats[i], kind = "bonus",
                        x = RhythmConfig.WatchX + RhythmConfig.DraftBonusRadius * Math.Cos(angle),
                        y = RhythmConfig.WatchY + RhythmConfig.DraftBonusRadius * Math.Sin(angle) });
                }
            }
            chart.events = events.OrderBy(e => e.beat).ThenBy(e => e.kind, StringComparer.Ordinal).ToArray();
            var errors = ChartValidator.Validate(chart);
            if (errors.Count != 0) throw new ArgumentException(string.Join("\n", errors), nameof(plan));
            return chart;
        }

        private static IEnumerable<double> HalfBeats(double start, double end)
        {
            for (double b = start; b < end; b += RhythmConfig.HalfBeat) yield return b;
        }

        private static IEnumerable<double> Ranked(IEnumerable<double> beats, double[] strength) => beats
            .OrderByDescending(b => Accent(strength, b) + (b % 1 == 0 ? RhythmConfig.DraftOnBeatBonus : 0))
            .ThenBy(b => b % 1 != 0).ThenBy(b => b);

        // Check every run endpoint: inserting an earlier candidate can also extend a
        // run into a later section or an already planned hold.
        private static bool RunsAllowed(IEnumerable<double> beats, ChartDraftPlan plan)
        {
            double? previous = null;
            int run = 1, oneBeatRun = 1;
            foreach (double beat in beats.OrderBy(b => b))
            {
                run = previous.HasValue && Math.Abs(beat - previous.Value - RhythmConfig.HalfBeat) < RhythmConfig.BeatTolerance
                    ? run + 1 : 1;
                oneBeatRun = previous.HasValue && Math.Abs(beat - previous.Value - 1) < RhythmConfig.BeatTolerance
                    ? oneBeatRun + 1 : 1;
                var section = plan.Sections.First(s => Contains(s, beat));
                if (section.MaxOneBeatRun > 0 && oneBeatRun > section.MaxOneBeatRun) return false;
                if (run > Math.Max(1, section.MaxHalfBeatRun)) return false;
                previous = beat;
            }
            return true;
        }
        private static double Accent(double[] strength, double beat)
        {
            int index = (int)Math.Round(beat * RhythmConfig.DraftSamplesPerBeat);
            if (index >= strength.Length) throw new ArgumentException("Missing accent sample at beat " + beat, nameof(strength));
            return strength[index];
        }

        private static void CheckPlan(double[] strength, ChartDraftPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (strength == null) throw new ArgumentNullException(nameof(strength));
            if (!Finite(plan.Bpm) || plan.Bpm <= 0 || !Finite(plan.OffsetSeconds) || plan.LengthBeats <= 0 ||
                plan.LengthBeats > int.MaxValue / RhythmConfig.DraftSamplesPerBeat ||
                strength.Any(s => !Finite(s) || s < 0 || s > 1))
                throw new ArgumentException("Invalid tempo, length, or quarter-beat strengths.");
            if (plan.Sections == null || plan.RestRanges == null || plan.FeverBeats == null || plan.CirnoBeats == null || plan.Towers == null)
                throw new ArgumentException("Plan arrays must not be null.", nameof(plan));
            foreach (var r in plan.Sections.Cast<ChartDraftRange>().Concat(plan.RestRanges))
                if (r == null || !OnGrid(r.StartBeat) || !OnGrid(r.EndBeat) || r.StartBeat < 0 || r.EndBeat > plan.LengthBeats || r.StartBeat >= r.EndBeat)
                    throw new ArgumentException("Invalid half-open range.", nameof(plan));
            var sections = plan.Sections.OrderBy(s => s.StartBeat).ToArray();
            for (int i = 0; i < sections.Length; i++)
                if (!Finite(sections[i].Density) || sections[i].Density < 0 || sections[i].Density > 1 / RhythmConfig.HalfBeat || sections[i].MaxHalfBeatRun < 0 || sections[i].MaxOneBeatRun < 0 ||
                    (i > 0 && sections[i - 1].EndBeat > sections[i].StartBeat))
                    throw new ArgumentException("Invalid density or overlapping sections.", nameof(plan));
            // Validate fever windows before indexing their samples.
            var skeleton = new ChartData { lengthBeats = plan.LengthBeats, offsetSeconds = plan.OffsetSeconds,
                tempos = new[] { new TempoPoint { bpm = plan.Bpm } }, towers = plan.Towers, meilingFinale = plan.MeilingFinale,
                fevers = plan.FeverBeats.Select(b => new FeverSection { beat = b }).ToArray() };
            if (ChartValidator.Validate(skeleton).Count != 0) throw new ArgumentException("Invalid fever windows.", nameof(plan));
            var holds = plan.CirnoBeats.OrderBy(b => b).ToArray();
            for (int i = 0; i < holds.Length; i++)
            {
                double h = holds[i];
                if (!OnGrid(h) || h < 0 || h + RhythmConfig.HoldBeats > plan.LengthBeats ||
                    !sections.Any(s => s.Density > 0 && Contains(s, h)) ||
                    sections.Any(s => s.OnBeatOnly && Contains(s, h) && h % 1 != 0) ||
                    (i > 0 && h - holds[i - 1] < RhythmConfig.HoldBeats) ||
                    HalfBeats(h, h + RhythmConfig.HoldBeats).Any(b => ForbiddenNormal(plan, b)))
                    throw new ArgumentException("Hold conflicts with a rest, fever restriction, or another hold.", nameof(plan));
            }
        }

        private sealed class Placement
        {
            public int Start;
            public readonly List<ChartEvent[]> Options = new List<ChartEvent[]>();
            public bool[] CanFinish = Array.Empty<bool>();
        }

        // Safe positions spread isolated notes across quadrants. Strong runs traverse a
        // circle. Backward reachability ensures that every choice can still reach a hold.
        private static void PlaceDishes(List<ChartEvent> notes, double[] strength,
            IReadOnlyDictionary<ChartEvent, ChartEvent[]> towerPaths)
        {
            var points = new List<ChartEvent>();
            foreach (double x in new[] { RhythmConfig.DishMinX, RhythmConfig.DraftLeftCircleX,
                RhythmConfig.DraftLeftCircleX + RhythmConfig.DraftFlowRadius,
                RhythmConfig.DraftRightCircleX - RhythmConfig.DraftFlowRadius, RhythmConfig.DraftRightCircleX, RhythmConfig.DishMaxX })
                foreach (double y in new[] { RhythmConfig.DishMinY, RhythmConfig.DraftCircleY, RhythmConfig.DraftCircleY + RhythmConfig.DraftFlowRadius })
                    if (Safe(x, y)) points.Add(new ChartEvent { x = x, y = y });
            var groups = new List<Placement>();
            for (int i = 0; i < notes.Count; i++)
            {
                var group = new Placement { Start = i };
                groups.Add(group);
                // A tower is one continuous slide. Only its entry and exit connect
                // to other placements; its internal checkpoints need no travel check.
                if (towerPaths.TryGetValue(notes[i], out var towerPath))
                {
                    group.Options.Add(towerPath);
                    i += towerPath.Length - 1;
                    continue;
                }
                if (notes[i].kind != "dish") { group.Options.Add(new[] { notes[i] }); continue; }
                int run = 1;
                while (i + run < notes.Count && notes[i + run].kind == "dish" &&
                    notes[i + run].beat - notes[i + run - 1].beat == RhythmConfig.HalfBeat &&
                    Accent(strength, notes[i + run].beat) >= RhythmConfig.DraftStrongAccent &&
                    Accent(strength, notes[i].beat) >= RhythmConfig.DraftStrongAccent) run++;
                if (run < RhythmConfig.DraftFlowMinNotes)
                {
                    foreach (var point in points) group.Options.Add(new[] { point });
                    continue;
                }
                foreach (double cx in new[] { RhythmConfig.DraftLeftCircleX, RhythmConfig.DraftRightCircleX })
                    for (int start = 0; start < RhythmConfig.DraftFlowSteps; start++)
                        foreach (int direction in new[] { 1, -1 })
                        {
                            var path = new ChartEvent[run];
                            for (int k = 0; k < run; k++)
                            {
                                double angle = (start + direction * k) * 2 * Math.PI / RhythmConfig.DraftFlowSteps;
                                path[k] = new ChartEvent { x = Math.Round(cx + RhythmConfig.DraftFlowRadius * Math.Cos(angle)),
                                    y = Math.Round(RhythmConfig.DraftCircleY + RhythmConfig.DraftFlowRadius * Math.Sin(angle)) };
                            }
                            group.Options.Add(path);
                        }
                i += run - 1;
            }
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                var group = groups[i];
                group.CanFinish = new bool[group.Options.Count];
                for (int p = 0; p < group.Options.Count; p++)
                {
                    var path = group.Options[p];
                    group.CanFinish[p] = i == groups.Count - 1 || Enumerable.Range(0, groups[i + 1].Options.Count).Any(q =>
                        groups[i + 1].CanFinish[q] && Connected(path[path.Length - 1], groups[i + 1].Options[q][0]));
                }
            }
            var quadrants = new int[4];
            var visits = new Dictionary<(double, double), int>();
            foreach (var group in groups)
            {
                var path = Enumerable.Range(0, group.Options.Count).Where(p => group.CanFinish[p] &&
                    (group.Start == 0 || Connected(notes[group.Start - 1], group.Options[p][0])))
                    .Select(p => group.Options[p]).OrderBy(option => option.Sum(v => quadrants[Quadrant(v)]))
                    .ThenBy(option => option.Sum(v => visits.TryGetValue((v.x, v.y), out int count) ? count : 0)).FirstOrDefault();
                if (path == null) throw new InvalidOperationException("Cannot connect planned notes within travel distance.");
                for (int k = 0; k < path.Length; k++)
                {
                    var e = notes[group.Start + k];
                    e.x = path[k].x; e.y = path[k].y;
                    quadrants[Quadrant(e)]++;
                    var key = (e.x, e.y);
                    visits[key] = visits.TryGetValue(key, out int count) ? count + 1 : 1;
                }
            }
        }

        private static bool Connected(ChartEvent a, ChartEvent b) =>
            (a.kind == "cirno" && b.kind == "cirno") || DistanceOK(a, b);

        private static int Quadrant(ChartEvent p) => (p.x < RhythmConfig.TableX ? 0 : 1) + (p.y <= RhythmConfig.DraftCircleY ? 0 : 2);
        private static bool Safe(double x, double y) => x >= RhythmConfig.DishMinX && x <= RhythmConfig.DishMaxX &&
            y >= RhythmConfig.DishMinY && y <= RhythmConfig.DishMaxY &&
            (Math.Abs(x - RhythmConfig.TableX) > RhythmConfig.TableWidth / 2 || Math.Abs(y - RhythmConfig.TableY) > RhythmConfig.TableHeight / 2);
        private static bool DistanceOK(ChartEvent a, ChartEvent b)
        {
            double dx = a.x - b.x, dy = a.y - b.y, distance = dx * dx + dy * dy;
            return distance >= RhythmConfig.DraftMinTravel * RhythmConfig.DraftMinTravel && distance <= RhythmConfig.DraftMaxTravel * RhythmConfig.DraftMaxTravel;
        }
    }
}
