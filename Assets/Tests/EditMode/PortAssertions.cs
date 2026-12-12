#nullable enable
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Tests
{
    internal static class PortAssertions
    {
        public static void Equal(object? actual, object? expected) => Assert.That(actual, Is.EqualTo(expected));
        public static void Near(double actual, double expected) => Assert.That(actual, Is.EqualTo(expected).Within(0.005));
        // Vitest toMatchObject の部分比較。配列は順序・件数も一致させる。
        public static void Match(object? actual, object? expected)
        {
            if (expected == null || expected is string || expected.GetType().IsValueType) { Equal(actual, expected); return; }
            Assert.That(actual, Is.Not.Null);
            if (expected is IEnumerable sequence)
            {
                Assert.That(actual, Is.InstanceOf<IEnumerable>());
                var a = ((IEnumerable)actual!).Cast<object?>().ToArray(); var b = sequence.Cast<object?>().ToArray();
                Equal(a.Length, b.Length);
                for (int i = 0; i < b.Length; i++) Match(a[i], b[i]);
                return;
            }
            foreach (var property in expected.GetType().GetProperties())
            {
                var found = actual!.GetType().GetProperty(property.Name);
                Assert.That(found, Is.Not.Null, property.Name);
                Match(found!.GetValue(actual), property.GetValue(expected));
            }
        }
    }
}
