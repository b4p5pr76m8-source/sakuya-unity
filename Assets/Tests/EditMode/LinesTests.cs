#nullable enable
using NUnit.Framework;
using Sakuya.Game;
namespace Sakuya.Tests
{
    public sealed class LinesTests
    {
        // 元テスト: mood=%s perfect=%s broken=%s
        [TestCase(0d, 3, 10, "……咲夜、今夜はもう下がっていいわ")]
        [TestCase(80d, 3, 10, "今夜も完璧ね、咲夜")]
        [TestCase(80d, 2, 10, "悪くない夜だったわ")]
        [TestCase(79d, 3, 10, "今夜はずいぶん割れる音がしたわね")]
        [TestCase(79d, 0, 11, "今夜はずいぶん割れる音がしたわね")]
        [TestCase(79d, 3, 9, "……なんだか騒がしくなかった？")]
        [TestCase(100d, 0, 0, "悪くない夜だったわ")]
        [TestCase(100d, 4, 0, "今夜も完璧ね、咲夜")]
        public void ResultLine(double mood, int perfect, int broken, string line)
        {
            var s = GameState.CreateState(); s.Mood = mood; s.Log.Judges[Judge.Perfect] = perfect; s.Log.BrokenDishes = broken;
            Assert.That(Lines.GetResultLine(s), Is.EqualTo(line));
        }
    }
}
