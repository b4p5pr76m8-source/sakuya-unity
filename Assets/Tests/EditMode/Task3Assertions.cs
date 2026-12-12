#nullable enable
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
namespace Sakuya.Tests
{
    internal static class Task3Assertions
    {
        public static void DeepNotEqual(object? actual, object? expected)
            => Assert.That(StructurallyEqual(actual, expected), Is.False);
        private static bool StructurallyEqual(object? actual, object? expected)
        {
            if (expected == null || expected is string || expected.GetType().IsValueType) return Equals(actual, expected);
            if (actual == null || actual.GetType() != expected.GetType()) return false;
            if (expected is IDictionary dictionary)
            {
                var a = (IDictionary)actual;
                if (a.Count != dictionary.Count) return false;
                foreach (DictionaryEntry e in dictionary) if (!a.Contains(e.Key) || !StructurallyEqual(a[e.Key], e.Value)) return false;
                return true;
            }
            if (expected is IEnumerable sequence)
            {
                var a = ((IEnumerable)actual).Cast<object?>().ToArray(); var b = sequence.Cast<object?>().ToArray();
                return a.Length == b.Length && a.Zip(b, StructurallyEqual).All(equal => equal);
            }
            return expected.GetType().GetProperties().All(p => StructurallyEqual(p.GetValue(actual), p.GetValue(expected)));
        }
        // Vitest toEqual: クラスの参照ではなく、配列・辞書を含む全プロパティを再帰比較。
        public static void DeepEqual(object? actual, object? expected)
        {
            if (expected == null || expected is string || expected.GetType().IsValueType)
            { Assert.That(actual, Is.EqualTo(expected)); return; }
            Assert.That(actual, Is.Not.Null);
            Assert.That(actual!.GetType(), Is.EqualTo(expected.GetType()));
            if (expected is IDictionary dictionary)
            {
                var a = (IDictionary)actual;
                Assert.That(a.Count, Is.EqualTo(dictionary.Count));
                foreach (DictionaryEntry e in dictionary) { Assert.That(a.Contains(e.Key), Is.True); DeepEqual(a[e.Key], e.Value); }
            }
            else if (expected is IEnumerable sequence)
            {
                var a = ((IEnumerable)actual).Cast<object?>().ToArray(); var b = sequence.Cast<object?>().ToArray();
                Assert.That(a.Length, Is.EqualTo(b.Length));
                for (int i = 0; i < b.Length; i++) DeepEqual(a[i], b[i]);
            }
            else foreach (var p in expected.GetType().GetProperties()) DeepEqual(p.GetValue(actual), p.GetValue(expected));
        }
    }
}
