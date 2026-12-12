#nullable enable
namespace Sakuya.Game
{
    public static class SeededRandom
    {
        // dish.ts random(): Math.imul の下位32ビットと >>> 0 を再現する。
        // checked ビルドでも同じ数列にするため、桁あふれを明示的に許可する。
        public static double Next(GameState state)
        {
            state.RngSeed = unchecked(state.RngSeed * (uint)Config.Rng.Multiplier + (uint)Config.Rng.Increment);
            return state.RngSeed / Config.Rng.Range;
        }
    }
}
