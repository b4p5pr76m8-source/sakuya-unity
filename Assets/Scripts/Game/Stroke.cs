#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
namespace Sakuya.Game
{
    public static class Stroke
    {
        public static double StrokeLength(IReadOnlyList<Point> points)
        {
            double sum = Config.Zero;
            for (int i = Config.One; i < points.Count; i += Config.One) sum += ViewMath.Distance(points[i - Config.One], points[i]);
            return sum;
        }
        public static bool StrokeReaches(IReadOnlyList<Point> points, Point point, double reach = Config.StrokeReach)
        {
            for (int i = Config.Zero; i < points.Count; i += Config.One)
            {
                var a = points[Math.Max(Config.Zero, i - Config.One)]; var b = points[i];
                double dx = b.X - a.X, dy = b.Y - a.Y, square = dx * dx + dy * dy;
                double t = square == Config.Zero ? Config.Zero : Math.Max(Config.Zero, Math.Min(Config.One, ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / square));
                if (ViewMath.Distance(point, new Point(a.X + t * dx, a.Y + t * dy)) <= reach) return true;
            }
            return false;
        }
        private static bool Clip(double start, double delta, double min, double max, ref double enter, ref double exit)
        {
            if (delta == Config.Zero) return start >= min && start <= max;
            double first = (min - start) / delta, last = (max - start) / delta;
            enter = Math.Max(enter, Math.Min(first, last)); exit = Math.Min(exit, Math.Max(first, last));
            return enter <= exit;
        }
        public static bool StrokeCrossesCurtain(IReadOnlyList<Point> points)
        {
            for (int i = Config.Zero; i < points.Count; i += Config.One)
            {
                var a = points[Math.Max(Config.Zero, i - Config.One)]; var b = points[i];
                double enter = Config.Zero, exit = Config.One;
                if (Clip(a.X, b.X - a.X, Config.StrokeCurtain.MinX, Config.StrokeCurtain.MaxX, ref enter, ref exit)
                    && Clip(a.Y, b.Y - a.Y, Config.StrokeCurtain.MinY, Config.StrokeCurtain.MaxY, ref enter, ref exit)) return true;
            }
            return false;
        }
        public static Point StrokePosition(IReadOnlyList<Point> points, double progress)
        {
            double remaining = StrokeLength(points) * Math.Max(Config.Zero, Math.Min(Config.One, progress));
            for (int i = Config.One; i < points.Count; i += Config.One)
            {
                var a = points[i - Config.One]; var b = points[i]; double length = ViewMath.Distance(a, b);
                if (length > Config.Zero && remaining <= length) return new Point(a.X + (b.X - a.X) * remaining / length, a.Y + (b.Y - a.Y) * remaining / length);
                remaining -= length;
            }
            return points.Count > Config.Zero ? points[points.Count - Config.One] : default;
        }
        public static GameState BeginDash(GameState state)
        {
            var next = state.Clone(); next.StrokePressId = null;
            next.Dash = new Dash { Elapsed = Config.Zero, Duration = Math.Max(Config.DashMinTime, Math.Min(Config.DashMaxTime, StrokeLength(state.Stroke) / Config.DashSpeed)) };
            return next;
        }
        private static Point ClampStrokePoint(Point p) => new Point(Math.Max(Config.StrokeBounds.MinX, Math.Min(Config.StrokeBounds.MaxX, p.X)), Math.Max(Config.StrokeBounds.MinY, Math.Min(Config.StrokeBounds.MaxY, p.Y)));
        public static GameState DrawStrokeInput(GameState state, IReadOnlyList<Drag> drags)
        {
            if (state.Mode != TimeMode.Stopped || state.StopElapsed < Config.CutinTime || state.Dash != null) return state;
            var next = state;
            foreach (var drag in drags)
            {
                if (next.Dash != null) break;
                if (drag.Phase == DragPhase.Start && next.Stroke.Count == Config.Zero && ViewMath.Distance(drag.Start, new Point(Config.Layout.Clock.X, Config.Layout.Clock.Y)) > Config.Layout.Clock.Radius)
                { next = next.Clone(); next.Stroke = new List<Point> { ClampStrokePoint(drag.Start) }; next.StrokePressId = drag.PressId; }
                if (next.StrokePressId != drag.PressId) continue;
                if (drag.Phase == DragPhase.Move && next.Gauge > Config.Zero && !next.StrokeBlocked)
                {
                    var target = ClampStrokePoint(drag.Position); var last = next.Stroke[next.Stroke.Count - Config.One];
                    double length = ViewMath.Distance(last, target);
                    if (length > Config.Zero)
                    {
                        double available = next.Gauge / Config.StrokeInkPerPx, inkRatio = Math.Min(Config.One, available / length);
                        var inkTarget = new Point(last.X + (target.X - last.X) * inkRatio, last.Y + (target.Y - last.Y) * inkRatio);
                        Point? hit = next.ReimuRemaining > Config.Zero && next.ReimuRemaining <= Config.ReimuTime ? Reimu.BarrierIntersection(last, inkTarget, next.Barriers) : null;
                        double used = hit == null ? Math.Min(length, available) : Math.Max(Config.Zero, ViewMath.Distance(last, hit.Value) - Config.Reimu.StopGap);
                        next = next.Clone();
                        if (hit != null) { next.StrokeBlocked = true; next.BarrierHit = hit; }
                        double ratio = used / length;
                        next.Stroke.Add(new Point(last.X + (target.X - last.X) * ratio, last.Y + (target.Y - last.Y) * ratio));
                        next.Gauge = hit == null && length >= available ? Config.Zero : Math.Max(Config.Zero, next.Gauge - used * Config.StrokeInkPerPx);
                    }
                }
                if (drag.Phase == DragPhase.End) next = BeginDash(next);
            }
            return next;
        }
        private static GameState CompleteDash(GameState state)
        {
            bool curtain = StrokeCrossesCurtain(state.Stroke);
            var occupied = new HashSet<int>(state.Troubles.OfType<DishTrouble>().SelectMany(t => t.Plates).Where(p => p.Slot != null).Select(p => p.Slot!.Value));
            var after = state.Clone();
            foreach (var t in after.Troubles)
            {
                if (t.Status != TroubleStatus.Active) continue;
                if (t is SunTrouble) { if (curtain) t.Status = TroubleStatus.Resolved; }
                else if (t is MarisaTrouble m) { if (StrokeReaches(state.Stroke, new Point(m.X, m.Y), Config.MarisaReach)) t.Status = TroubleStatus.Resolved; }
                else if (t is ChandelierTrouble c) { if (Chandelier.LoopDegrees(state.Stroke, new Point(c.X, c.Y)) >= Config.ChandelierLoopDegrees) t.Status = TroubleStatus.Resolved; }
                else if (t is DishTrouble dish)
                {
                    foreach (var p in dish.Plates)
                    {
                        if (p.Status != PlateStatus.Flying || !StrokeReaches(state.Stroke, new Point(p.X, p.Y))) continue;
                        int slot = Config.Zero;
                        while (slot < Config.Layout.Slots.Count && occupied.Contains(slot)) slot += Config.One;
                        bool free = slot < Config.Layout.Slots.Count;
                        if (free) occupied.Add(slot);
                        var target = Config.Layout.Slots[free ? slot : Config.Zero];
                        p.CaptureFrom = new Point(p.X, p.Y); p.X = target.X; p.Y = target.Y;
                        p.Status = PlateStatus.Saved; p.Slot = free ? slot : (int?)null; p.StoredFor = Config.Zero;
                    }
                    dish.Status = dish.Plates.Any(p => p.Status == PlateStatus.Flying) ? dish.Status
                        : dish.Plates.Any(p => p.Status == PlateStatus.Saved) ? TroubleStatus.Resolved : TroubleStatus.Failed;
                }
            }
            var next = Scoring.ScoreResolved(state, after);
            next = next.Clone(); next.Mode = TimeMode.Normal; next.Stroke.Clear(); next.StrokePressId = null; next.Dash = null;
            return Scoring.SettleStop(next);
        }
        public static GameState AdvanceStroke(GameState state, double dtReal)
        {
            var next = state.Clone();
            if (next.Dash != null)
            {
                next.Dash.Elapsed = Math.Min(next.Dash.Duration, next.Dash.Elapsed + dtReal);
                return next.Dash.Elapsed >= next.Dash.Duration ? CompleteDash(next) : next;
            }
            next.StopElapsed = Math.Min(Config.CutinTime + Config.StopPlanTime, next.StopElapsed + dtReal);
            if (next.StopElapsed < Config.CutinTime + Config.StopPlanTime) return next;
            if (next.Stroke.Count > Config.Zero) return BeginDash(next);
            next.Mode = TimeMode.Normal; return Scoring.SettleStop(next);
        }
    }
}
