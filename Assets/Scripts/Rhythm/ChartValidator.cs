#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
namespace Sakuya.Rhythm
{
    public static class ChartValidator
    {
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static bool OnGrid(double beat) => Finite(beat) &&
            Math.Abs(beat / RhythmConfig.HalfBeat - Math.Round(beat / RhythmConfig.HalfBeat)) < RhythmConfig.BeatTolerance;
        private static bool Normal(ChartEvent e) => e.kind == "dish" || e.kind == "cirno";
        public static IReadOnlyList<string> Validate(ChartData c)
        {
            var errors = new List<string>();
            if (c == null) { errors.Add("Chart is null."); return errors; }
            if (c.lengthBeats <= 0 || !Finite(c.offsetSeconds)) errors.Add("Invalid length or offset.");
            if (c.tempos == null || c.tempos.Length == 0) errors.Add("At least one tempo is required.");
            else for (int i = 0; i < c.tempos.Length; i++)
            {
                var t = c.tempos[i];
                if (t == null || !OnGrid(t.beat) || !Finite(t.bpm) || t.bpm <= 0 || t.beat < 0 ||
                    t.beat >= c.lengthBeats || (i == 0 ? t.beat != 0 : c.tempos[i - 1] == null || t.beat <= c.tempos[i - 1].beat))
                    errors.Add($"Tempo {i}: invalid beat/BPM or order.");
            }
            var fevers = c.fevers ?? Array.Empty<FeverSection>();
            var items = c.events ?? Array.Empty<ChartEvent>();
            if (c.fevers == null || c.events == null) errors.Add("Missing fever or event array.");
            for (int i = 0; i < fevers.Length; i++)
            {
                var f = fevers[i];
                if (f == null) { errors.Add($"Fever {i}: null."); continue; }
                if (!OnGrid(f.beat) || f.beat < 0 || f.beat + RhythmConfig.FeverSectionBeats > c.lengthBeats)
                    errors.Add($"Fever {i}: invalid beat or end.");
                for (int j = 0; j < i; j++)
                    if (fevers[j] != null && Math.Abs(f.beat - fevers[j].beat) < RhythmConfig.FeverSectionBeats)
                        errors.Add($"Fever {i}: overlapping section {j}.");
            }
            var towers = c.towers ?? Array.Empty<TowerSection>();
            bool finale = c.meilingFinale != null && !(c.meilingFinale.beat <= 0);
            double finaleStart = finale ? c.meilingFinale!.beat-RhythmConfig.MeilingFinaleLeadBeats : double.PositiveInfinity;
            if (finale && (!OnGrid(c.meilingFinale!.beat) || c.meilingFinale.beat % 1 != 0 || finaleStart < 0 || c.meilingFinale.beat >= c.lengthBeats))
                errors.Add("Meiling finale: invalid beat or range.");
            for (int i=0;i<towers.Length;i++)
            {
                var t = towers[i];
                if (t == null) { errors.Add($"Tower {i}: null."); continue; }
                double start = t.beat-RhythmConfig.TowerLeadBeats, end = t.beat+RhythmConfig.TowerReservedEndBeats;
                if (!OnGrid(t.beat) || t.beat % 1 != 0 || start < 0 || end > c.lengthBeats || t.plates <= 0)
                    errors.Add($"Tower {i}: invalid beat, range or plates.");
                if (end > finaleStart) errors.Add($"Tower {i}: overlapping Meiling finale.");
                for (int j=0;j<i;j++)
                    if (towers[j] != null && start < towers[j].beat+RhythmConfig.TowerReservedEndBeats &&
                        end > towers[j].beat-RhythmConfig.TowerLeadBeats) errors.Add($"Tower {i}: overlapping tower {j}.");
                foreach (var f in fevers)
                    if (f != null && start < f.beat+RhythmConfig.FeverSectionBeats &&
                        end > f.beat) errors.Add($"Tower {i}: overlapping fever.");
            }
            for (int i = 0; i < items.Length; i++)
            {
                var e = items[i];
                if (e == null) { errors.Add($"Event {i}: null."); continue; }
                string label = $"Event {i} ({e.kind}, beat {e.beat})";
                if (Normal(e))
                {
                    double end = e.beat + (e.kind == "cirno" ? RhythmConfig.HoldBeats : 0);
                    if (e.beat >= finaleStart || end > finaleStart || towers.Any(t => t != null &&
                        e.beat < t.beat+RhythmConfig.TowerReservedEndBeats &&
                        (e.beat >= t.beat-RhythmConfig.TowerLeadBeats || end > t.beat-RhythmConfig.TowerLeadBeats)))
                        errors.Add(label + ": normal note in tower/finale reserved interval.");
                }
                if (!OnGrid(e.beat)) errors.Add(label + ": beat must be a multiple of half a beat.");
                if (!Finite(e.beat) || e.beat < 0 || e.beat >= c.lengthBeats) errors.Add(label + ": beat out of range.");
                if (!Normal(e) && e.kind != "bonus") errors.Add(label + ": unknown kind.");
                if (!Finite(e.x) || !Finite(e.y)) errors.Add(label + ": invalid position.");
                if (e.kind == "dish")
                {
                    if (e.x < RhythmConfig.DishMinX || e.x > RhythmConfig.DishMaxX ||
                        e.y < RhythmConfig.DishMinY || e.y > RhythmConfig.DishMaxY)
                        errors.Add(label + ": dish out of range.");
                    if (Math.Abs(e.x - RhythmConfig.TableX) <= RhythmConfig.TableWidth / 2 &&
                        Math.Abs(e.y - RhythmConfig.TableY) <= RhythmConfig.TableHeight / 2)
                        errors.Add(label + ": dish on table.");
                }
                if (e.kind == "bonus" && !fevers.Any(f => f != null &&
                    e.beat >= f.beat + RhythmConfig.BonusLeadBeats && e.beat < f.beat + RhythmConfig.FeverSectionBeats))
                    errors.Add(label + ": bonus outside window.");
                if (Normal(e)) foreach (var f in fevers.Where(f => f != null))
                {
                    double end = f.beat + RhythmConfig.FeverSectionBeats;
                    if (Math.Abs(e.beat - f.beat) < RhythmConfig.BeatTolerance)
                        errors.Add(label + ": normal note on fever start.");
                    if (e.beat >= end && e.beat < end + RhythmConfig.FeverRecoveryBeats)
                        errors.Add(label + ": normal note in fever recovery.");
                }
                for (int j = 0; j < i; j++)
                {
                    var other = items[j];
                    if (other == null) continue;
                    if (e.kind == "cirno" && other.kind == "cirno" && Math.Abs(e.beat - other.beat) < RhythmConfig.HoldBeats)
                        errors.Add(label + $": overlapping cirno {j}.");
                    if (!Normal(e) || !Normal(other) || Math.Abs(e.beat - other.beat) >= RhythmConfig.BeatTolerance) continue;
                    double dx = (e.kind == "cirno" ? RhythmConfig.TasselX : e.x) - (other.kind == "cirno" ? RhythmConfig.TasselX : other.x);
                    double dy = (e.kind == "cirno" ? RhythmConfig.TasselY : e.y) - (other.kind == "cirno" ? RhythmConfig.TasselY : other.y);
                    if (dx * dx + dy * dy < 4 * RhythmConfig.HitRadius * RhythmConfig.HitRadius)
                        errors.Add(label + $": too close to simultaneous normal note {j}.");
                }
            }
            return errors;
        }
    }
}
