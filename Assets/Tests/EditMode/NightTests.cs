#nullable enable
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
namespace Sakuya.Tests
{
    public sealed class NightTests
    {
        private static GameState NightState()
        {
            var s = GameState.CreateState(); s.VisitorOrder = new[] { Visitor.Marisa, Visitor.Meiling, Visitor.Flandre, Visitor.Marisa }.ToList(); return s;
        }
        // 元テスト: stateの来客順と霊夢を合わせ、時刻順で返す（皿と日光は含めない）
        [Test]
        public void ArrivalOrder()
        {
            var night = NightState();
            Equal(Night.VisitorArrivals(night), new[] {
                new VisitorArrival(23, NightVisitor.Marisa), new VisitorArrival(33, NightVisitor.Reimu), new VisitorArrival(39, NightVisitor.Meiling),
                new VisitorArrival(55, NightVisitor.Flandre), new VisitorArrival(64, NightVisitor.Reimu), new VisitorArrival(70, NightVisitor.Marisa) });
            Equal(Night.NextVisitor(night), new VisitorArrival(23, NightVisitor.Marisa));
            night.VisitorOrder = new[] { Visitor.Flandre, Visitor.Marisa, Visitor.Meiling, Visitor.Flandre }.ToList();
            Equal(Night.NextVisitor(night), new VisitorArrival(23, NightVisitor.Flandre));
        }
        // 元テスト: world時刻%sでは次が%s秒の%s（出現時刻ちょうどで次へ）
        [TestCase(22.99, 23d, NightVisitor.Marisa), TestCase(23d, 33d, NightVisitor.Reimu), TestCase(33d, 39d, NightVisitor.Meiling)]
        [TestCase(39d, 55d, NightVisitor.Flandre), TestCase(55d, 64d, NightVisitor.Reimu), TestCase(64d, 70d, NightVisitor.Marisa)]
        public void Next(double worldTime, double time, NightVisitor visitor)
        { var night = NightState(); night.WorldTime = worldTime; Equal(Night.NextVisitor(night), new VisitorArrival(time, visitor)); }
        // 元テスト: 全員到着後（%s秒）はなし
        [TestCase(70d), TestCase(NightDuration)]
        public void AfterArrivals(double time) { var night = NightState(); night.WorldTime = time; Equal(Night.NextVisitor(night), null); }
        // 元テスト: 読み取りで来客順を変更しない
        [Test]
        public void ReadOnly() { var night = NightState(); var order = night.VisitorOrder.ToArray(); Night.NextVisitor(night); Night.VisitorArrivals(night); Equal(night.VisitorOrder, order); }
        // 元テスト: %s秒の割合は%s（0〜1に収める）
        [TestCase(-1d, 0d), TestCase(0d, 0d), TestCase(NightDuration / 4, 0.25), TestCase(NightDuration / 2, 0.5)]
        [TestCase(NightDuration, 1d), TestCase(NightDuration + 1, 1d)]
        public void Progress(double time, double ratio) => Equal(Night.NightProgress(time), ratio);
    }
}
