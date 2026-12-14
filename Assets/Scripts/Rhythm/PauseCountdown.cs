#nullable enable
using System;
namespace Sakuya.Rhythm
{
    public sealed class PauseCountdown
    {
        public bool IsPaused { get; private set; }
        public bool IsCountingDown { get; private set; }
        public double RemainingSeconds { get; private set; }
        public int Number => NumberAt(RemainingSeconds);
        public static int NumberAt(double remainingSeconds) => Math.Max(0, Math.Min(
            RhythmConfig.ResumeCountdownCount,
            (int)Math.Ceiling((remainingSeconds - RhythmConfig.CountdownToleranceSeconds) / RhythmConfig.ResumeCountdownStepSeconds)));

        public void Pause()
        { IsPaused = true; IsCountingDown = false; RemainingSeconds = 0; }
        public void Continue()
        {
            if (!IsPaused || IsCountingDown) return;
            RemainingSeconds = RhythmConfig.ResumeCountdownCount * RhythmConfig.ResumeCountdownStepSeconds;
            IsCountingDown = true;
        }
        // Caller supplies real elapsed time; the song itself stays frozen until completion.
        public void Advance(double seconds)
        {
            if (!IsCountingDown) return;
            RemainingSeconds = Math.Max(0, RemainingSeconds - Math.Max(0, seconds));
            if (Number != 0) return;
            Reset();
        }
        public void Reset()
        { IsPaused = IsCountingDown = false; RemainingSeconds = 0; }
    }
}
