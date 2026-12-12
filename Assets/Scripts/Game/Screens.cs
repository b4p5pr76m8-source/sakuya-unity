#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
namespace Sakuya.Game
{
    public static class Screens
    {
        private static bool Contains(Point point, double x, double y, double width, double height)
            => point.X >= x && point.X <= x + width && point.Y >= y && point.Y <= y + height;
        public static bool ResultInputEnabled(GameState state, double now) => state.Screen == Screen.Result
            && state.ResultShownAt != null && now >= state.ResultShownAt.Value + Config.ResultInputDelay;

        // update.ts はタスク4で接続する。呼び出し側が更新関数を渡し、本体に仮の更新を置かない。
        public static GameState UpdateScreens(GameState state, GestureFrame input, double dtReal, double now,
            Func<GameState, GestureFrame, double, GameState> update)
        {
            if (state.Screen == Screen.Play)
            {
                var next = update(state, input, dtReal);
                if (next.Screen == Screen.Result) { next = next.Clone(); next.ResultShownAt = now; }
                return next;
            }
            if (state.Screen == Screen.Title)
                return input.Taps.Any(p => Contains(p, Config.ScreenButtons.Start.X, Config.ScreenButtons.Start.Y, Config.ScreenButtons.Start.Width, Config.ScreenButtons.Start.Height))
                    ? GameState.CreateState(state.RngSeed, Screen.Play) : state;
            if (state.ResultShownAt == null) { var next = state.Clone(); next.ResultShownAt = now; return next; }
            if (!ResultInputEnabled(state, now)) return state;
            foreach (var tap in input.Taps)
            {
                if (Contains(tap, Config.ScreenButtons.Retry.X, Config.ScreenButtons.Retry.Y, Config.ScreenButtons.Retry.Width, Config.ScreenButtons.Retry.Height))
                { var next = state.Clone(); SeededRandom.Next(next); return GameState.CreateState(next.RngSeed, Screen.Play); }
                if (Contains(tap, Config.ScreenButtons.Title.X, Config.ScreenButtons.Title.Y, Config.ScreenButtons.Title.Width, Config.ScreenButtons.Title.Height))
                    return GameState.CreateState(state.RngSeed);
            }
            return state;
        }
    }
}
