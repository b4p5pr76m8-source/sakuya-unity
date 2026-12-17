#nullable enable
using System;
using NUnit.Framework;
using Sakuya.Rhythm;
namespace Sakuya.Tests.Rhythm
{
    public sealed class EffectSynthTests
    {
        private static double Peak(float[] x) { double p = 0; foreach (float v in x) { Assert.That(float.IsNaN(v) || float.IsInfinity(v),Is.False); p = Math.Max(p,Math.Abs(v)); } return p; }
        private static double Rms(float[] x,int from,int to) { double s = 0; for (int i = from; i < to; i++) s += x[i]*x[i]; return Math.Sqrt(s/(to-from)); }
        [Test]
        public void SoundsHaveTheirLengthsAndPeaks()
        {
            var dial = EffectSynth.DialClick(); var tap = EffectSynth.Tap(); var shine = EffectSynth.Shine();
            Assert.That(dial.Length,Is.EqualTo(14112)); Assert.That(tap.Length,Is.EqualTo(7056)); Assert.That(shine.Length,Is.EqualTo(14112));
            Assert.That(Peak(dial),Is.EqualTo(0.9).Within(1e-6)); Assert.That(Peak(tap),Is.EqualTo(0.9).Within(1e-6));
            Assert.That(Peak(shine),Is.InRange(0.2,0.9));
        }
        [Test]
        public void SoundsAreRepeatableAndFadeOut()
        {
            Assert.That(EffectSynth.Tap(),Is.EqualTo(EffectSynth.Tap())); Assert.That(EffectSynth.DialClick(),Is.EqualTo(EffectSynth.DialClick()));
            foreach (var x in new[]{EffectSynth.DialClick(),EffectSynth.Tap(),EffectSynth.Shine()})
            {
                int n = x.Length, tail = n/10;
                Assert.That(Rms(x,n-tail,n),Is.LessThan(Rms(x,0,tail)*0.1));
                Assert.That(Math.Abs(x[n-1]),Is.LessThan(0.03));
            }
        }
        [Test]
        public void DialBitesTwice()
        {
            var x = EffectSynth.DialClick(); int at = 970; // 22 ms
            Assert.That(Rms(x,at,at+130),Is.GreaterThan(Rms(x,at-260,at-130)));
        }
    }
}
