#nullable enable
using NUnit.Framework;
namespace Sakuya.Rhythm.Tests
{
    public sealed class PauseCountdownTests
    {
        [TestCase(2.4,3)] [TestCase(1.60001,3)] [TestCase(1.6,2)]
        [TestCase(0.80001,2)] [TestCase(0.8,1)] [TestCase(0.001,1)]
        [TestCase(0,0)] [TestCase(-1,0)]
        public void Remaining_time_selects_number_or_completion(double seconds, int number) =>
            Assert.That(PauseCountdown.NumberAt(seconds), Is.EqualTo(number));

        [Test]
        public void Song_stays_paused_for_all_three_numbers()
        {
            var countdown = new PauseCountdown(); countdown.Pause();
            countdown.Advance(10); Assert.That(countdown.IsPaused, Is.True);
            countdown.Continue();
            for (int number = 3; number > 0; number--)
            {
                Assert.That(countdown.Number, Is.EqualTo(number));
                Assert.That(countdown.IsPaused, Is.True);
                countdown.Advance(RhythmConfig.ResumeCountdownStepSeconds);
            }
            Assert.That(countdown.IsPaused, Is.False);
            Assert.That(countdown.IsCountingDown, Is.False);
        }

        [Test]
        public void Background_interruption_cancels_countdown_and_requires_continue_again()
        {
            var countdown = new PauseCountdown(); countdown.Pause(); countdown.Continue(); countdown.Advance(1);
            countdown.Pause(); countdown.Advance(20);
            Assert.That(countdown.IsPaused, Is.True); Assert.That(countdown.IsCountingDown, Is.False);
            countdown.Continue(); Assert.That(countdown.Number, Is.EqualTo(3));
            countdown.Advance(10); Assert.That(countdown.IsPaused, Is.False);
        }

        [Test]
        public void Reset_clears_pause_for_retry_or_menu_and_duplicate_continue_does_not_restart_timer()
        {
            var countdown = new PauseCountdown(); countdown.Continue();
            Assert.That(countdown.IsCountingDown, Is.False);
            countdown.Pause(); countdown.Continue(); countdown.Advance(1); countdown.Continue();
            Assert.That(countdown.Number, Is.EqualTo(2));
            countdown.Reset(); Assert.That(countdown.IsPaused, Is.False); Assert.That(countdown.Number, Is.Zero);
        }
    }
}
