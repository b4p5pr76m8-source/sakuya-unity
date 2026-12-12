#nullable enable
using System;
namespace Sakuya.Game
{
    public readonly struct ClockInput
    {
        public int Taps { get; }
        public ClockInput(int taps) { Taps = taps; }
    }
    public static class TimeControl
    {
        public static double TimeScale(TimeMode mode) => mode == TimeMode.Stopped ? Config.Zero : Config.NormalScale;
        public static GameState UpdateTime(GameState state, ClockInput input, double dtReal)
        {
            if (state.Screen != Screen.Play) return state;
            var next = state.Clone();
            for (int tap = Config.Zero; tap < input.Taps; tap += Config.One)
            {
                if (next.Mode == TimeMode.Stopped)
                {
                    if (next.StopElapsed < Config.CutinTime || next.Stroke.Count > Config.Zero || next.Dash != null) continue;
                    next.Mode = TimeMode.Normal; next = Scoring.SettleStop(next);
                }
                else if (next.Mode == TimeMode.Normal && next.Gauge >= Config.GaugeMinToStop)
                { next.Mode = TimeMode.Stopped; next = Scoring.BeginStop(next); }
            }
            next.WorldTime = Math.Min(Config.NightDuration, next.WorldTime + dtReal * TimeScale(next.Mode));
            if (next.Mode == TimeMode.Stopped) next = Stroke.AdvanceStroke(next, dtReal);
            return next;
        }
    }
}
