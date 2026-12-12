#nullable enable
using System.Linq;
using NUnit.Framework;
using Sakuya.Game;

namespace Sakuya.Tests
{
    public sealed class GameStateTests
    {
        [Test]
        public void DefaultTitleStateMatchesBrowser()
        {
            var state = GameState.CreateState();
            Assert.That(state.Screen, Is.EqualTo(Screen.Title));
            Assert.That(state.Mode, Is.EqualTo(TimeMode.Normal));
            Assert.That(state.RngSeed, Is.EqualTo(Config.DefaultRngSeed));
            Assert.That(state.Gauge, Is.EqualTo(Config.GaugeStart));
            Assert.That(state.Mood, Is.EqualTo(Config.MoodStart));
            Assert.That(new[] { state.WorldTime, state.Score, state.ShockRemaining,
                state.HappyRemaining, state.EatRemaining, state.ReimuRemaining,
                state.StopElapsed, state.ScoreMessageRemaining, state.WindDegrees }, Is.All.Zero);
            Assert.That(state.NextTroubleId, Is.Zero);
            Assert.That(state.HasStopped, Is.False);
            Assert.That(state.StrokeBlocked, Is.False);
            Assert.That(state.Troubles, Is.Empty);
            Assert.That(state.Barriers, Is.Empty);
            Assert.That(state.Stroke, Is.Empty);
            Assert.That(new object?[] { state.StopSession, state.AyaExit, state.TableDish,
                state.BarrierHit, state.StrokePressId, state.Dash, state.Result,
                state.ResultShownAt, state.ScoreMessage, state.WindPressMode, state.Wind }, Is.All.Null);
            Assert.That(state.Log.Judges.Keys, Is.EquivalentTo(new[] { Judge.Perfect, Judge.Shosha, Judge.Normal }));
            Assert.That(state.Log.Judges.Values, Is.All.Zero);
            Assert.That(state.Log.ComboCount, Is.Zero);
            Assert.That(state.Log.BrokenDishes, Is.Zero);
            Assert.That(state.VisitorOrder, Is.EqualTo(new[] { Visitor.Meiling, Visitor.Flandre, Visitor.Marisa }));
            Assert.That(state.Maids.Count, Is.EqualTo(3));
            Assert.That(state.Maids.Select(maid => maid.X), Is.EqualTo(new[] { -40d, 400d, -40d }));
            Assert.That(state.Maids.Select(maid => maid.Y), Is.EqualTo(new[] { 380d, 285d, 285d }));
            Assert.That(state.Maids.Select(maid => maid.Direction), Is.EqualTo(new[] { 1d, -1d, 1d }));
            Assert.That(state.Maids.Select(maid => maid.Phase), Is.EqualTo(new[] { MaidPhase.Carry, MaidPhase.Rest, MaidPhase.Rest }));
            Assert.That(state.Maids.Select(maid => maid.Remaining), Is.EqualTo(new[] { 0d, 1.5d, 3d }));
            Assert.That(state.Maids.Select(maid => maid.EntrySide), Is.EqualTo(new[] { EntrySide.Left, EntrySide.Right, EntrySide.Left }));
        }

        [TestCase(Screen.Title)]
        [TestCase(Screen.Result)]
        public void NonPlayingScreenDoesNotConsumeRandom(Screen screen)
        {
            var state = GameState.CreateState(3141592653u, screen);
            Assert.That(state.Screen, Is.EqualTo(screen));
            Assert.That(state.RngSeed, Is.EqualTo(3141592653u));
            Assert.That(state.VisitorOrder, Has.Count.EqualTo(3));
        }

        // visitors.test.ts の初期化部分を移植。出現処理の検証は Schedule の移植時に行う。
        [Test]
        public void PlayingShufflesThreeVisitorsAndAddsADifferentFourth()
        {
            var orders = Enumerable.Range(0, 10).Select(seed =>
                string.Join(",", GameState.CreateState((uint)seed, Screen.Play).VisitorOrder));
            Assert.That(orders.Distinct().Count(), Is.GreaterThan(1));
            Assert.That(GameState.CreateState(42).RngSeed, Is.EqualTo(42u));
            Assert.That(GameState.CreateState(42, Screen.Play).RngSeed, Is.Not.EqualTo(42u));
            for (uint seed = 0; seed < 100; seed++)
            {
                var initial = GameState.CreateState(seed, Screen.Play);
                var repeated = GameState.CreateState(seed, Screen.Play);
                Assert.That(initial.VisitorOrder, Has.Count.EqualTo(4));
                Assert.That(initial.VisitorOrder.Take(3), Is.EquivalentTo(new[] { Visitor.Meiling, Visitor.Flandre, Visitor.Marisa }));
                Assert.That(initial.VisitorOrder[3], Is.Not.EqualTo(initial.VisitorOrder[2]));
                Assert.That(repeated.VisitorOrder, Is.EqualTo(initial.VisitorOrder));
                Assert.That(repeated.RngSeed, Is.EqualTo(initial.RngSeed));
            }
        }

        // node でブラウザ版の初期化と同じ手順を実行した値。乱数の消費回数も比較。
        [TestCase(42u, 2479403867u, new[] { Visitor.Flandre, Visitor.Marisa, Visitor.Meiling, Visitor.Marisa })]
        [TestCase(20261212u, 1217896821u, new[] { Visitor.Marisa, Visitor.Meiling, Visitor.Flandre, Visitor.Meiling })]
        [TestCase(3141592653u, 2793866170u, new[] { Visitor.Marisa, Visitor.Flandre, Visitor.Meiling, Visitor.Marisa })]
        public void PlayingOrderAndFinalSeedMatchBrowser(uint seed, uint finalSeed, Visitor[] order)
        {
            var state = GameState.CreateState(seed, Screen.Play);
            Assert.That(state.VisitorOrder, Is.EqualTo(order));
            Assert.That(state.RngSeed, Is.EqualTo(finalSeed));
        }

        [Test]
        public void NewStatesHaveIndependentMutableData()
        {
            var first = GameState.CreateState();
            var second = GameState.CreateState();
            first.Maids[0].Remaining = 99;
            first.Log.Judges[Judge.Perfect] = 7;
            first.VisitorOrder.Clear();
            first.Stroke.Add(new Point(10, 20));
            Assert.That(second.Maids[0].Remaining, Is.Zero);
            Assert.That(second.Log.Judges[Judge.Perfect], Is.Zero);
            Assert.That(second.VisitorOrder, Has.Count.EqualTo(3));
            Assert.That(second.Stroke, Is.Empty);
        }

        [Test]
        public void CloneCopiesNestedMutableState()
        {
            var state = GameState.CreateState(42, Screen.Play);
            state.Troubles.Add(new DishTrouble { Plates = { new Plate { X = 50 } } });
            state.StopSession = new StopSession
            {
                Resolved = { new ResolvedTrouble { TroubleId = "dish-1", Judge = Judge.Perfect } },
                TimeToImpacts = { ["dish-1"] = 0.2 },
            };
            state.AyaExit = new AyaExit { Remaining = 0.4 };
            state.TableDish = new TableDish { Food = FoodKind.Cake };
            state.Dash = new Dash { Duration = 0.5 };
            state.Wind = new WindPress { Degrees = 30 };
            var clone = state.Clone();
            ((DishTrouble)clone.Troubles[0]).Plates[0].X = 99;
            clone.StopSession!.Resolved[0].TroubleId = "changed";
            clone.StopSession.TimeToImpacts.Clear();
            clone.Log.Judges[Judge.Perfect] = 1;
            clone.Maids[0].X = 99;
            clone.VisitorOrder.Clear();
            clone.Barriers.Add(new Barrier(new Point(1, 2), new Point(3, 4)));
            clone.Stroke.Add(new Point(5, 6));
            clone.AyaExit!.Remaining = 0;
            clone.TableDish!.Food = null;
            clone.Dash!.Duration = 1;
            clone.Wind!.Degrees = 90;
            Assert.That(((DishTrouble)state.Troubles[0]).Plates[0].X, Is.EqualTo(50));
            Assert.That(state.StopSession.Resolved[0].TroubleId, Is.EqualTo("dish-1"));
            Assert.That(state.StopSession.TimeToImpacts, Has.Count.EqualTo(1));
            Assert.That(state.Log.Judges[Judge.Perfect], Is.Zero);
            Assert.That(state.Maids[0].X, Is.EqualTo(-40));
            Assert.That(state.VisitorOrder, Has.Count.EqualTo(4));
            Assert.That(state.Barriers, Is.Empty);
            Assert.That(state.Stroke, Is.Empty);
            Assert.That(state.AyaExit.Remaining, Is.EqualTo(0.4));
            Assert.That(state.TableDish.Food, Is.EqualTo(FoodKind.Cake));
            Assert.That(state.Dash.Duration, Is.EqualTo(0.5));
            Assert.That(state.Wind.Degrees, Is.EqualTo(30));
        }
    }
}
