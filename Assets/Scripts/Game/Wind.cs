#nullable enable
using System;
namespace Sakuya.Game
{
    public static class Wind
    {
        private static double? Angle(Point point)
        {
            double x = point.X - Config.Layout.Clock.X, y = point.Y - Config.Layout.Clock.Y;
            return JsMath.Hypot(x, y) <= Config.WindDeadRadius ? (double?)null
                : JsMath.Atan2(y, x) * Config.DegreesPerTurn / Config.FullCircle;
        }
        public static (GameState State, int Taps) WindInput(GameState state, GestureFrame input, double dtReal)
        {
            TimeMode? pressMode = state.WindPressMode ?? (input.Pointer != null ? state.Mode : (TimeMode?)null);
            var next = state.Clone();
            next.WindPressMode = pressMode;
            if (state.Mode != TimeMode.Normal)
            {
                next.Wind = null; next.WindPressMode = input.Pointer == null ? null : pressMode;
                return (next, Config.Zero);
            }
            int taps = Config.Zero;
            double budget = Math.Max(Config.Zero, dtReal) * Config.WindMaxTurnsPerSec * Config.DegreesPerTurn;
            foreach (var drag in input.Drags)
            {
                if (drag.Phase == DragPhase.Start && pressMode != TimeMode.Stopped && ViewMath.Distance(drag.Start,
                    new Point(Config.Layout.Clock.X, Config.Layout.Clock.Y)) <= Config.WindStartRadius)
                    next.Wind = new WindPress { PressId = drag.PressId, Angle = Angle(drag.Start), Degrees = Config.Zero };
                if (next.Wind == null || next.Wind.PressId != drag.PressId) continue;
                if (drag.Phase == DragPhase.Move)
                {
                    double? current = Angle(drag.Position);
                    if (current != null)
                    {
                        double delta = next.Wind.Angle == null ? Config.Zero : current.Value - next.Wind.Angle.Value;
                        double wrapped = ((delta + Config.HalfTurnDegrees + Config.DegreesPerTurn) % Config.DegreesPerTurn) - Config.HalfTurnDegrees;
                        double degrees = Math.Min(Math.Abs(wrapped), budget); budget -= degrees;
                        next.Wind.Angle = current; next.Wind.Degrees += degrees; next.WindDegrees += degrees;
                        next.Gauge = Math.Min(Config.GaugeMax, next.Gauge + degrees / Config.DegreesPerTurn * Config.WindPerTurn);
                    }
                }
                if (drag.Phase == DragPhase.End)
                {
                    if (!drag.Cancelled && next.Wind.Degrees < Config.WindTapCancelDegrees && drag.Duration != null && drag.Duration < Config.LongPressSeconds) taps += Config.One;
                    next.Wind = null;
                }
            }
            if (input.Pointer == null) { next.Wind = null; next.WindPressMode = null; }
            return (next, taps);
        }
    }
}
