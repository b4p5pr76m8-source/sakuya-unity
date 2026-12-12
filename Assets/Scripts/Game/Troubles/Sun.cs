#nullable enable
namespace Sakuya.Game
{
    public sealed class SunTrouble : TroubleBase
    {
        public override TroubleKind Kind => TroubleKind.Sun;
        public double WarningRemaining { get; set; }
        public double Progress { get; set; }
        // 失敗時の記録（ブラウザ版との互換性のため維持）。
        public bool MistressJumped { get; set; }
    }
}
