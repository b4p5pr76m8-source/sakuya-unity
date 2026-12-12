#nullable enable
using NUnit.Framework;
using Sakuya.Game;

namespace Sakuya.Tests
{
    public sealed class SeededRandomTests
    {
        // dish.ts の random() 本体を node で実行した先頭10個。許容誤差なしで比較。
        [TestCase(1u, new double[] {
            0.23645552527159452, 0.3692706737201661, 0.5042420323006809,
            0.7048832636792213, 0.05054362863302231, 0.3695183543022722,
            0.7747629624791443, 0.556188570568338, 0.0164932357147336,
            0.6392460397910327 })]
        [TestCase(3141592653u, new double[] {
            0.0937854815274477, 0.5147074477281421, 0.6504976586438715,
            0.8513221631292254, 0.2596506467089057, 0.22878111409954727,
            0.1200145217590034, 0.40789887798018754, 0.11593794450163841,
            0.8431395625229925 })]
        [TestCase(0u, new double[] {
            0.23606797284446657, 0.278566908556968, 0.8195337599609047,
            0.6678668977692723, 0.3840773708652705, 0.6218074872158468,
            0.3437259302008897, 0.6400356087833643, 0.5077781022991985,
            0.5817975462414324 })]
        [TestCase(uint.MaxValue, new double[] {
            0.2356804204173386, 0.18786314339376986, 0.13482548762112856,
            0.6308505318593234, 0.7176111130975187, 0.8740966201294214,
            0.9126888979226351, 0.7238826469983906, 0.9990629688836634,
            0.5243490526918322 })]
        public void FirstTenValuesMatchBrowser(uint seed, double[] expected)
        {
            var state = GameState.CreateState(seed);
            foreach (double value in expected)
                Assert.That(SeededRandom.Next(state), Is.EqualTo(value));
        }

        [Test]
        public void ClonedStateConsumesItsOwnSeed()
        {
            var state = GameState.CreateState(3141592653u);
            var clone = state.Clone();
            double value = SeededRandom.Next(clone);
            Assert.That(state.RngSeed, Is.EqualTo(3141592653u));
            Assert.That(SeededRandom.Next(state), Is.EqualTo(value));
            Assert.That(state.RngSeed, Is.EqualTo(clone.RngSeed));
        }
    }
}
