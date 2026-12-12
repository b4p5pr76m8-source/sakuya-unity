#nullable enable
using System;
using System.Diagnostics;
using NUnit.Framework;
using Sakuya.Game;

namespace Sakuya.Tests
{
    public sealed class JsMathTests
    {
        // Baseline: node v26.15.0, V8 14.6.202.34-node.58, macOS arm64.
        // This V8 binary contracts fdlibm multiply/add expressions to FMA.
        // Reproduction script (node, no dependencies):
        // const v = new DataView(new ArrayBuffer(8));
        // function hash(seed, count, fn) {
        //   let h = 0xcbf29ce484222325n;
        //   const r = () => {
        //     seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
        //     return seed / 4294967296;
        //   };
        //   for (let i = 0; i < count; i++) {
        //     v.setFloat64(0, fn(r), true);
        //     for (let j = 0; j < 8; j++)
        //       h = BigInt.asUintN(64, (h ^ BigInt(v.getUint8(j))) * 0x100000001b3n);
        //   }
        //   return h.toString(16).padStart(16, '0');
        // }
        // console.log(hash(12345, 100000, r => Math.hypot((r()-.5)*800, (r()-.5)*800)));
        // console.log(hash(23456, 100000, r => Math.atan2((r()-.5)*800, (r()-.5)*800)));
        // console.log(hash(34567, 100000, r => Math.sin(r()*2000)));
        // console.log(hash(45678, 10000, r => Math.sin((r()-.5)*1e6)));
        // Output: 69e3c8163896feb2 / 9fae5bb4ae2586f8 /
        //         537fbe68916cf93d / de2de9e68f146ee6
        // Individual expected bits below were generated with:
        // const bits = x => {
        //   v.setFloat64(0, x, false);
        //   return v.getBigUint64(0, false).toString(16).padStart(16, '0');
        // };
        // const cases = {
        //   hypot: [[0,-0],[-0,-0],[Infinity,NaN],[NaN,Infinity],[NaN,1],
        //     [-Infinity,-Infinity],[3,4],[1e308,1e308],[1e-300,1e-300],
        //     [Number.MIN_VALUE,Number.MIN_VALUE],[Number.MAX_VALUE,1]],
        //   atan2: [[0,0],[-0,0],[0,-0],[-0,-0],[Infinity,Infinity],
        //     [-Infinity,Infinity],[Infinity,-Infinity],[-Infinity,-Infinity],
        //     [1,Infinity],[-1,Infinity],[1,-Infinity],[-1,-Infinity],
        //     [Infinity,1],[-Infinity,1],[NaN,1],[1,NaN],
        //     [1e308,1e-308],[1e-308,-1e308],[Number.MIN_VALUE,1],[1,Number.MIN_VALUE]],
        //   sin: [[0],[-0],[Infinity],[-Infinity],[NaN],[Number.MIN_VALUE],
        //     [-Number.MIN_VALUE],[1e-300],[1e20],[-1e20],[1e100],
        //     [Number.MAX_VALUE],[Math.PI/2],[Math.PI],[2*Math.PI],[1e6],[1e10]]
        // };
        // for (const [name, rows] of Object.entries(cases))
        //   for (const args of rows) console.log(name, args, bits(Math[name](...args)));

        private static double FromBits(ulong bits) => BitConverter.Int64BitsToDouble(unchecked((long)bits));
        private static readonly double NegativeZero = FromBits(0x8000000000000000UL);
        // JavaScript's NaN constant has this sign/payload, unlike .NET's double.NaN.
        private static readonly double JsNaN = FromBits(0x7ff8000000000000UL);
        private const double Inf = double.PositiveInfinity;

        private static ulong Hash(uint seed, int count, Func<Func<double>, double> function)
        {
            ulong hash = 0xcbf29ce484222325UL;
            // Deliberately independent of SeededRandom / Config so a regression
            // in either cannot silently change this browser conformance corpus.
            double Next()
            {
                seed = unchecked(seed * 1664525u + 1013904223u);
                return seed / 4294967296d;
            }
            for (int i = 0; i < count; i++)
            {
                ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(function(Next)));
                // FNV-1a over eight bytes per result, explicitly little endian.
                for (int j = 0; j < 8; j++)
                {
                    hash = unchecked((hash ^ (byte)bits) * 0x100000001b3UL);
                    bits >>= 8;
                }
            }
            return hash;
        }

        private static void Bits(double actual, ulong expected, string context)
            => Assert.That(unchecked((ulong)BitConverter.DoubleToInt64Bits(actual)),
                Is.EqualTo(expected), context);

        // Public entry points exercise the private BigInteger MulAdd without reflection.
        // Hashing and deterministic input generation are included in these timings.
        [TestCase("Atan2")]
        [TestCase("Sin")]
        public void BigIntegerPath100000CallsMatchesExistingNodeHash(string function)
        {
            bool atan = function == "Atan2";
            Func<Func<double>, double> operation = atan
                ? r => JsMath.Atan2((r() - .5) * 800, (r() - .5) * 800)
                : r => JsMath.Sin(r() * 2000);
            Hash(atan ? 23456u : 34567u, 100, operation); // Warm up outside the measured run.
            var timer = Stopwatch.StartNew();
            ulong hash = Hash(atan ? 23456u : 34567u, 100000, operation);
            timer.Stop();
            TestContext.WriteLine($"JsMath.{function}: 100000 calls, {timer.Elapsed.TotalMilliseconds:F3} ms (includes input/hash)");
            Assert.That(hash, Is.EqualTo(atan ? 0x9fae5bb4ae2586f8UL : 0x537fbe68916cf93dUL));
        }

        [Test]
        public void HypotMatchesNodeBits()
        {
            Assert.That(Hash(12345, 100000, r => JsMath.Hypot((r() - .5) * 800, (r() - .5) * 800)),
                Is.EqualTo(0x69e3c8163896feb2UL));
            var cases = new (double X, double Y, ulong Expected)[] {
                (0, NegativeZero, 0x0000000000000000UL),
                (NegativeZero, NegativeZero, 0x0000000000000000UL),
                (Inf, JsNaN, 0x7ff0000000000000UL), (JsNaN, Inf, 0x7ff0000000000000UL),
                (JsNaN, 1, 0x7ff8000000000000UL), (-Inf, -Inf, 0x7ff0000000000000UL),
                (3, 4, 0x4014000000000000UL), (1e308, 1e308, 0x7fe92c80954c51f5UL),
                (1e-300, 1e-300, 0x01ae4e8d12762226UL),
                (double.Epsilon, double.Epsilon, 0x0000000000000001UL),
                (double.MaxValue, 1, 0x7fefffffffffffffUL) };
            foreach (var c in cases) Bits(JsMath.Hypot(c.X, c.Y), c.Expected, $"hypot({c.X:R}, {c.Y:R})");
        }

        [Test]
        public void Atan2MatchesNodeBits()
        {
            // Consume y first, then x, exactly as Math.atan2(y, x).
            Assert.That(Hash(23456, 100000, r => JsMath.Atan2((r() - .5) * 800, (r() - .5) * 800)),
                Is.EqualTo(0x9fae5bb4ae2586f8UL));
            var cases = new (double Y, double X, ulong Expected)[] {
                (0, 0, 0x0000000000000000UL), (NegativeZero, 0, 0x8000000000000000UL),
                (0, NegativeZero, 0x400921fb54442d18UL),
                (NegativeZero, NegativeZero, 0xc00921fb54442d18UL),
                (Inf, Inf, 0x3fe921fb54442d18UL), (-Inf, Inf, 0xbfe921fb54442d18UL),
                (Inf, -Inf, 0x4002d97c7f3321d2UL), (-Inf, -Inf, 0xc002d97c7f3321d2UL),
                (1, Inf, 0x0000000000000000UL), (-1, Inf, 0x8000000000000000UL),
                (1, -Inf, 0x400921fb54442d18UL), (-1, -Inf, 0xc00921fb54442d18UL),
                (Inf, 1, 0x3ff921fb54442d18UL), (-Inf, 1, 0xbff921fb54442d18UL),
                (JsNaN, 1, 0x7ff8000000000000UL), (1, JsNaN, 0x7ff8000000000000UL),
                (1e308, 1e-308, 0x3ff921fb54442d18UL),
                (1e-308, -1e308, 0x400921fb54442d18UL),
                (double.Epsilon, 1, 0x0000000000000001UL),
                (1, double.Epsilon, 0x3ff921fb54442d18UL) };
            foreach (var c in cases) Bits(JsMath.Atan2(c.Y, c.X), c.Expected, $"atan2({c.Y:R}, {c.X:R})");
        }

        [Test]
        public void SinMatchesNodeBits()
        {
            Assert.That(Hash(34567, 100000, r => JsMath.Sin(r() * 2000)), Is.EqualTo(0x537fbe68916cf93dUL));
            Assert.That(Hash(45678, 10000, r => JsMath.Sin((r() - .5) * 1e6)), Is.EqualTo(0xde2de9e68f146ee6UL));
            var cases = new (double X, ulong Expected)[] {
                (0, 0x0000000000000000UL), (NegativeZero, 0x8000000000000000UL),
                (Inf, 0x7ff8000000000000UL), (-Inf, 0x7ff8000000000000UL),
                (JsNaN, 0x7ff8000000000000UL),
                (double.Epsilon, 0x0000000000000001UL), (-double.Epsilon, 0x8000000000000001UL),
                (1e-300, 0x01a56e1fc2f8f359UL),
                (1e20, 0xbfe4a5e605fd6450UL), (-1e20, 0x3fe4a5e605fd6450UL),
                (1e100, 0xbfd85c5e5b929359UL), (double.MaxValue, 0x3f7452fc98b34e97UL),
                (Math.PI / 2, 0x3ff0000000000000UL), (Math.PI, 0x3ca1a62633145c07UL),
                (2 * Math.PI, 0xbcb1a62633145c07UL),
                (1e6, 0xbfd6664b2568d867UL), (1e10, 0xbfdf334c7896a4e3UL) };
            foreach (var c in cases) Bits(JsMath.Sin(c.X), c.Expected, $"sin({c.X:R})");
        }
    }
}
