#nullable enable
namespace Sakuya.Rhythm
{
    public enum ResultExpression { Happy, Normal, Pout }
    public static class RhythmResultPresentation
    {
        public static ResultExpression Expression(Rank? rank,bool failed) => failed ? ResultExpression.Pout :
            rank == Rank.S || rank == Rank.A ? ResultExpression.Happy : ResultExpression.Normal;
        // Kept outside ScreenFlow: pause retries also pass through Result without showing it.
        public static bool CanUseButtons(double elapsedSeconds) => elapsedSeconds >= RhythmConfig.ResultInputDelaySeconds;
    }
}
