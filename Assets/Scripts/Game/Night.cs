#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public enum NightVisitor { Meiling, Flandre, Marisa, Reimu }
    public readonly struct VisitorArrival
    {
        public double Time { get; }
        public NightVisitor Visitor { get; }
        public VisitorArrival(double time, NightVisitor visitor) { Time = time; Visitor = visitor; }
    }
    public static class Night
    {
        public static IReadOnlyList<VisitorArrival> VisitorArrivals(GameState state)
        {
            var arrivals = new List<VisitorArrival>();
            foreach (var e in Config.TroubleSchedule)
            {
                if (e.Kind == "reimu") arrivals.Add(new VisitorArrival(e.Time, NightVisitor.Reimu));
                else if (e.Kind == "visitor" && e.VisitorIndex!.Value < state.VisitorOrder.Count)
                {
                    var v = state.VisitorOrder[e.VisitorIndex.Value];
                    arrivals.Add(new VisitorArrival(e.Time, v == Visitor.Meiling ? NightVisitor.Meiling : v == Visitor.Flandre ? NightVisitor.Flandre : NightVisitor.Marisa));
                }
            }
            return arrivals.OrderBy(a => a.Time).ToArray();
        }
        public static VisitorArrival? NextVisitor(GameState state)
        {
            foreach (var a in VisitorArrivals(state)) if (a.Time > state.WorldTime) return a;
            return null;
        }
        public static double NightProgress(double worldTime) => Math.Min(Config.One, Math.Max(Config.Zero, worldTime / Config.NightDuration));
    }
}
