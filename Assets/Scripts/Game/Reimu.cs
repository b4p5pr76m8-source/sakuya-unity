#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Reimu
    {
        // reimu.ts: 始点が結界上なら離れられる。終点・結界の端は衝突に含む。
        public static Point? BarrierIntersection(Point a, Point b, IReadOnlyList<Barrier> barriers)
        {
            double nearest = double.PositiveInfinity, dx = b.X - a.X, dy = b.Y - a.Y;
            foreach (var wall in barriers)
            {
                double wx = wall.B.X - wall.A.X, wy = wall.B.Y - wall.A.Y;
                double cross = dx * wy - dy * wx, ox = wall.A.X - a.X, oy = wall.A.Y - a.Y;
                if (cross == Config.Zero)
                {
                    double square = dx * dx + dy * dy;
                    if (square == Config.Zero || ox * dy - oy * dx != Config.Zero) continue;
                    double first = (ox * dx + oy * dy) / square;
                    double last = ((wall.B.X - a.X) * dx + (wall.B.Y - a.Y) * dy) / square;
                    double enter = Math.Min(first, last), exit = Math.Max(first, last);
                    if (enter > Config.Zero && enter <= Config.One && exit >= Config.Zero) nearest = Math.Min(nearest, enter);
                    continue;
                }
                double t = (ox * wy - oy * wx) / cross, u = (ox * dy - oy * dx) / cross;
                if (t > Config.Zero && t <= Config.One && u >= Config.Zero && u <= Config.One) nearest = Math.Min(nearest, t);
            }
            return double.IsPositiveInfinity(nearest) ? (Point?)null : new Point(a.X + nearest * dx, a.Y + nearest * dy);
        }
    }
}
