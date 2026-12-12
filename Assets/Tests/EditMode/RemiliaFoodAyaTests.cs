#nullable enable
using System;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Sakuya.Game;
using static Sakuya.Game.Config;
using static Sakuya.Tests.PortAssertions;
using static Sakuya.Tests.Task3Assertions;
using RemiliaLogic = Sakuya.Game.Remilia;
using MarisaLogic = Sakuya.Game.Marisa;
using ChandelierLogic = Sakuya.Game.Chandelier;
namespace Sakuya.Tests
{
    public sealed class RemiliaFoodAyaTests
    {
        private static GameState Play(uint seed = 123) => GameState.CreateState(seed, Screen.Play);
        private static GameState Serving(uint seed = 123)
        {
            var s = Play(seed); for (int i = 0; i < s.Maids.Count; i++) { s.Maids[i].Phase = i == 0 ? MaidPhase.Serve : MaidPhase.Rest; s.Maids[i].Remaining = i == 0 ? MaidServeTime : 100; } return s;
        }
        private static GameState Update(GameState s, double dt) => WebUpdateHarness.Update(s, new GestureFrame(), dt);
        // 元テスト: 配膳したときだけシードを進めて4種類から選び、同じシードで再現する
        [Test]
        public void FoodRandomness()
        {
            var foods = new HashSet<FoodKind>();
            for (uint seed = 1; seed <= 100; seed++)
            {
                var state = Serving(seed * 7919); var snapshot = state.Clone(); var first = Dish.UpdateDishes(state, MaidServeTime);
                DeepEqual(first, Dish.UpdateDishes(state, MaidServeTime)); DeepEqual(state, snapshot); Assert.That(FoodKinds, Does.Contain(first.TableDish!.Food));
                Assert.That(first.RngSeed, Is.Not.EqualTo(state.RngSeed)); foods.Add(first.TableDish.Food!.Value);
            }
            Assert.That(foods, Is.EquivalentTo(FoodKinds));
        }
        // 元テスト: shock > eat > happy > grumpy > idle の優先順位と境界
        [Test]
        public void ExpressionPriority()
        {
            var state = Play(); state.Mood = Config.Remilia.GrumpyMood; Equal(RemiliaLogic.RemiliaExpression(state), "idle");
            state.Mood -= One; Equal(RemiliaLogic.RemiliaExpression(state), "grumpy"); state.HappyRemaining = Config.Remilia.HappyTime;
            Equal(RemiliaLogic.RemiliaExpression(state), "happy"); state.EatRemaining = RemiliaEatTime; Equal(RemiliaLogic.RemiliaExpression(state), "eat");
            state.ShockRemaining = Config.Remilia.ShockTime; Equal(RemiliaLogic.RemiliaExpression(state), "shock"); Equal(RemiliaLogic.RemiliaJump(state), (double)Zero);
            state.ShockRemaining -= Config.Remilia.JumpTime * Config.Half; Near(RemiliaLogic.RemiliaJump(state), Config.Remilia.JumpHeight);
            state.ShockRemaining = Config.Remilia.ShockTime - Config.Remilia.JumpTime; Near(RemiliaLogic.RemiliaJump(state), Zero);
        }
        // 元テスト: 配膳でeat、2件以上の停止精算でhappyになり、1件ではならない
        [Test]
        public void HappyCombo()
        {
            Equal(Dish.UpdateDishes(Serving(), MaidServeTime).EatRemaining, RemiliaEatTime);
            foreach (int count in new[] { 1, 2, 3 })
            {
                var state = Play(); state.StopSession = new StopSession();
                for (int i = 0; i < count; i++) state.StopSession.Resolved.Add(new ResolvedTrouble { TroubleId = i.ToString(), Judge = Judge.Normal });
                Equal(Scoring.SettleStop(state).HappyRemaining, count > One ? Config.Remilia.HappyTime : Zero);
            }
        }
        // 元テスト: %sの失敗でshockになり二重に延長しない
        [TestCase(TroubleKind.Dish), TestCase(TroubleKind.Sun), TestCase(TroubleKind.Chandelier), TestCase(TroubleKind.Marisa)]
        public void FailureShock(TroubleKind kind)
        {
            var state = Play();
            state = kind == TroubleKind.Dish ? Dish.UpdateDishes(Dish.SpawnDish(state, One), 10)
                : kind == TroubleKind.Sun ? Sun.UpdateSuns(Sun.SpawnSun(state), SunWarning + SunOpenTime)
                : kind == TroubleKind.Chandelier ? ChandelierLogic.UpdateChandelier(ChandelierLogic.SpawnChandelier(state), 10)
                : MarisaLogic.UpdateMarisa(MarisaLogic.SpawnMarisa(state), 10);
            Equal(state.ShockRemaining, Config.Remilia.ShockTime); Equal(RemiliaLogic.RemiliaExpression(state), "shock"); state.ShockRemaining = Zero;
            var next = kind == TroubleKind.Dish ? Dish.UpdateDishes(state, Zero) : kind == TroubleKind.Sun ? Sun.UpdateSuns(state, Zero)
                : kind == TroubleKind.Chandelier ? ChandelierLogic.UpdateChandelier(state, Zero) : MarisaLogic.UpdateMarisa(state, Zero);
            Equal(next.ShockRemaining, (double)Zero);
        }
        // 元テスト: 食事中は0.5world秒ごとにeatとidleが交互。happyとgrumpyより優先する
        [Test]
        public void AlternatingBites()
        {
            var state = Dish.UpdateDishes(Serving(), MaidServeTime); foreach (var m in state.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 100; }
            state.HappyRemaining = Config.Remilia.HappyTime; state.Mood = Config.Remilia.GrumpyMood - One; Equal(Config.Remilia.EatInterval, 0.5);
            for (int bite = 0; bite < RemiliaEatTime / Config.Remilia.EatInterval; bite++)
            {
                Equal(RemiliaLogic.RemiliaExpression(state), bite % 2 == 0 ? "eat" : "idle"); var before = Dish.UpdateDishes(state, Config.Remilia.EatInterval - 0.01);
                Equal(RemiliaLogic.RemiliaExpression(before), bite % 2 == 0 ? "eat" : "idle"); var shocked = state.Clone(); shocked.ShockRemaining = Config.Remilia.ShockTime;
                Equal(RemiliaLogic.RemiliaExpression(shocked), "shock"); state = Dish.UpdateDishes(state, Config.Remilia.EatInterval);
            }
            Equal(RemiliaLogic.RemiliaExpression(state), "happy");
        }
        // 元テスト: 停止中は食事と交互の表情が止まり、shockとhappyは実時間で減る
        [Test]
        public void StoppedTimers()
        {
            var state = Dish.UpdateDishes(Serving(), MaidServeTime); state.Mode = TimeMode.Stopped; state.Gauge = 100;
            state.ShockRemaining = Config.Remilia.ShockTime; state.HappyRemaining = Config.Remilia.HappyTime; var next = Update(state, Config.Remilia.ShockTime);
            Equal(RemiliaLogic.RemiliaExpression(next), "eat"); Equal(next.EatRemaining, RemiliaEatTime); DeepEqual(next.TableDish, state.TableDish);
            Equal(next.WorldTime, state.WorldTime); Near(next.HappyRemaining, Config.Remilia.HappyTime - Config.Remilia.ShockTime); Equal(state.ShockRemaining, Config.Remilia.ShockTime);
        }
        // 元テスト: 食事中の配膳で、idleのひと口からeatに戻り4秒を数え直す
        [Test]
        public void RestartMeal()
        {
            var state = Serving(); state.TableDish = new TableDish { Food = FoodKind.Steak }; state.EatRemaining = RemiliaEatTime - Config.Remilia.EatInterval;
            Equal(RemiliaLogic.RemiliaExpression(state), "idle"); var next = Dish.UpdateDishes(state, MaidServeTime);
            Equal(next.EatRemaining, RemiliaEatTime); Equal(RemiliaLogic.RemiliaExpression(next), "eat");
        }
        // 元テスト: 通常のupdateでも食事はworld時間で進む
        [Test]
        public void WorldMeal()
        {
            var state = Dish.UpdateDishes(Serving(), MaidServeTime); foreach (var m in state.Maids) { m.Phase = MaidPhase.Rest; m.Remaining = 100; }
            var next = Update(state, Config.Remilia.EatInterval / NormalScale); Near(next.EatRemaining, RemiliaEatTime - Config.Remilia.EatInterval);
            Equal(RemiliaLogic.RemiliaExpression(next), "idle");
        }
        // 元テスト: 文の失敗・解決に退場用の記録が付き、実時間で消える（停止中も同じ）
        [Test]
        public void AyaExit()
        {
            var before = Sun.SpawnSun(Play()); var failed = Sun.UpdateSuns(before, SunWarning + SunOpenTime);
            DeepEqual(failed.AyaExit, new AyaExit { Kind = AyaExitKind.Failed, Remaining = SunDraw.FlashTime + SunDraw.FadeTime }); Equal(before.AyaExit, null);
            DeepEqual(Sun.UpdateSuns(failed, Zero).AyaExit, failed.AyaExit); var stopped = failed.Clone(); stopped.Mode = TimeMode.Stopped; stopped.Gauge = 100;
            var faded = Update(stopped, SunDraw.FlashTime); Near(faded.AyaExit!.Remaining, SunDraw.FadeTime); Equal(Update(faded, SunDraw.FadeTime + 1e-9).AyaExit, null);
            var after = before.Clone(); foreach (var t in after.Troubles) t.Status = TroubleStatus.Resolved;
            var resolved = Scoring.ScoreResolved(before, after); DeepEqual(resolved.AyaExit, new AyaExit { Kind = AyaExitKind.Resolved, Remaining = SunDraw.FadeTime });
            Equal(Update(resolved, SunDraw.FadeTime).AyaExit, null);
        }
    }
}
