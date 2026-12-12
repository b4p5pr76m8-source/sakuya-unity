#nullable enable
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using NUnit.Framework;
using Sakuya.Game;

namespace Sakuya.Tests
{
    public sealed class GoldenNightTests
    {
        private static string SourceDirectory([CallerFilePath] string source = "") => Path.GetDirectoryName(source)!;
        private static Dictionary<string, object?> Obj(object? value) => (Dictionary<string, object?>)value!;
        private static List<object?> Arr(object? value) => (List<object?>)value!;
        private static double Number(Dictionary<string, object?> value, string key) => (double)value[key]!;
        private static string Text(Dictionary<string, object?> value, string key) => (string)value[key]!;

        [TestCase("1")]
        [TestCase("20261212")]
        [TestCase("3141592653")]
        public void RecordedNightMatchesEveryCheckpointAndFinalState(string seed)
            => Replay(seed, false);

        [Test]
        public void TimedFullNightMatchesRecordedState()
            => Replay("20261212", true);

        private static void Replay(string seed, bool measure)
        {
            long totalTicks = 0, maxTicks = 0;
            var record = Obj(new GoldenJson(File.ReadAllText(Path.Combine(SourceDirectory(), "Golden", "golden-" + seed + ".json"))).Read());
            var events = Arr(record["events"]);
            var checkpoints = Arr(record["checkpoints"]);
            var final = Obj(record["final"]);
            double fixedStep = Number(record, "fixedStep"), startNow = Number(record, "startNow");
            var gestures = new GestureRecognizer();
            var state = GameState.CreateState((uint)Number(record, "seed"), Screen.Play);
            int step = 0, eventIndex = 0, checkpointIndex = 0;
            int expectedSteps = (int)Number(final, "steps");
            // 余分に1ステップだけ許して、終了が遅い場合も実際の終了ステップを示す。
            for (; state.Screen == Screen.Play && step <= expectedSteps; step++)
            {
                double now = startNow + step * fixedStep;
                while (eventIndex < events.Count && Number(Obj(events[eventIndex]), "step") == step)
                {
                    var e = Obj(events[eventIndex++]);
                    var sample = new PointerSample(now, Number(e, "x"), Number(e, "y"), (int)Number(e, "pointerId"));
                    switch (Text(e, "type"))
                    {
                        case "press": gestures.Press(sample); break;
                        case "move": gestures.Move(sample); break;
                        case "release": gestures.Release(sample); break;
                        default: Assert.Fail("Unknown recorded event"); break;
                    }
                }
                GestureFrame input = gestures.Read(now);
                if (measure)
                {
                    long started = Stopwatch.GetTimestamp();
                    state = Simulation.Step(state, input, fixedStep);
                    long ticks = Stopwatch.GetTimestamp() - started;
                    totalTicks += ticks; maxTicks = Math.Max(maxTicks, ticks);
                    if (state.Screen == Screen.Result) { state = state.Clone(); state.ResultShownAt = now; }
                }
                else state = Screens.UpdateScreens(state, input, fixedStep, now);
                if (checkpointIndex < checkpoints.Count && Number(Obj(checkpoints[checkpointIndex]), "step") == step)
                {
                    var checkpoint = Obj(checkpoints[checkpointIndex++]);
                    CheckState(state, checkpoint, $"seed {seed}, checkpoint step {step}");
                    Assert.That(state.Mode.ToString().ToLowerInvariant(), Is.EqualTo(Text(checkpoint, "mode")), $"seed {seed}, checkpoint step {step}: mode");
                }
            }
            if (measure)
            {
                double msPerTick = 1000d / Stopwatch.Frequency;
                TestContext.WriteLine($"Night seed={seed}, steps={step}: Simulation.Step total={totalTicks * msPerTick:F3} ms, average={totalTicks * msPerTick / step:F6} ms, max={maxTicks * msPerTick:F3} ms");
            }
            string context = $"seed {seed}, final after {step} steps (last step {step - 1})";
            Assert.That(step, Is.EqualTo(expectedSteps), context + ": steps");
            Assert.That(eventIndex, Is.EqualTo(events.Count), context + ": consumed events");
            Assert.That(checkpointIndex, Is.EqualTo(checkpoints.Count), context + ": consumed checkpoints");
            CheckState(state, final, context);
            Assert.That(state.Screen.ToString().ToLowerInvariant(), Is.EqualTo(Text(final, "screen")), context + ": screen");
            Assert.That(state.Result?.ToString().ToLowerInvariant(), Is.EqualTo(final["result"]), context + ": result");
            var log = Obj(final["log"]); var judges = Obj(log["judges"]);
            foreach (Judge judge in Enum.GetValues(typeof(Judge)))
                Assert.That(state.Log.Judges[judge], Is.EqualTo(Number(judges, judge.ToString().ToLowerInvariant())), context + ": judges." + judge);
            Assert.That(state.Log.ComboCount, Is.EqualTo(Number(log, "comboCount")), context + ": comboCount");
            Assert.That(state.Log.BrokenDishes, Is.EqualTo(Number(log, "brokenDishes")), context + ": brokenDishes");
        }
        private static void CheckState(GameState state, Dictionary<string, object?> expected, string context)
        {
            // 許容誤差を指定しない。JSONのdoubleと計算結果の完全一致を要求する。
            Assert.That(state.WorldTime, Is.EqualTo(Number(expected, "worldTime")), context + ": worldTime");
            Assert.That(state.Score, Is.EqualTo(Number(expected, "score")), context + ": score");
            Assert.That(state.Mood, Is.EqualTo(Number(expected, "mood")), context + ": mood");
            Assert.That(state.Gauge, Is.EqualTo(Number(expected, "gauge")), context + ": gauge");
        }
    }

    // Golden記録の読み取り専用。Unityの.NET Standard 2.1でも外部JSONライブラリなしで読む。
    internal sealed class GoldenJson
    {
        private readonly string source;
        private int position;
        public GoldenJson(string source) { this.source = source; }
        public object? Read()
        {
            var result = Value(); White();
            if (position != source.Length) throw Error("Trailing content");
            return result;
        }
        private FormatException Error(string message) => new FormatException(message + " at offset " + position);
        private void White() { while (position < source.Length && char.IsWhiteSpace(source[position])) position++; }
        private bool Take(char c) { White(); if (position >= source.Length || source[position] != c) return false; position++; return true; }
        private void Require(char c) { if (!Take(c)) throw Error("Expected " + c); }
        private object? Value()
        {
            White(); if (position >= source.Length) throw Error("Missing value");
            char c = source[position];
            if (c == '"') return String();
            if (Take('{'))
            {
                var result = new Dictionary<string, object?>();
                if (Take('}')) return result;
                do { string key = String(); Require(':'); result.Add(key, Value()); } while (Take(','));
                Require('}'); return result;
            }
            if (Take('['))
            {
                var result = new List<object?>();
                if (Take(']')) return result;
                do { result.Add(Value()); } while (Take(','));
                Require(']'); return result;
            }
            if (c == 'n') { Literal("null"); return null; }
            if (c == 't') { Literal("true"); return true; }
            if (c == 'f') { Literal("false"); return false; }
            int start = position;
            while (position < source.Length && "-+0123456789.eE".IndexOf(source[position]) >= 0) position++;
            if (start == position) throw Error("Expected number");
            return double.Parse(source.Substring(start, position - start), CultureInfo.InvariantCulture);
        }
        private void Literal(string literal)
        {
            foreach (char c in literal)
                if (position >= source.Length || source[position++] != c) throw Error("Expected " + literal);
        }
        private string String()
        {
            Require('"'); var result = new StringBuilder();
            while (position < source.Length)
            {
                char c = source[position++]; if (c == '"') return result.ToString();
                if (c != '\\') { result.Append(c); continue; }
                if (position >= source.Length) throw Error("Incomplete escape");
                c = source[position++];
                switch (c)
                {
                    case '"': case '\\': case '/': result.Append(c); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;
                    case 'u':
                        if (position + 4 > source.Length) throw Error("Incomplete unicode escape");
                        result.Append((char)int.Parse(source.Substring(position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); position += 4; break;
                    default: throw Error("Unknown escape");
                }
            }
            throw Error("Unterminated string");
        }
    }
}
