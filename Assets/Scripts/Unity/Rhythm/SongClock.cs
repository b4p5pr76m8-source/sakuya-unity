#nullable enable
using System;
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public sealed class SongClock : MonoBehaviour
    {
        private readonly SongTimeSmoother smoother = new SongTimeSmoother();
        private double start, pausedTotal, pauseStart, offset, automaticLatency;
        private bool started, appPaused, manuallyPaused, focused = true;
        public bool IsPaused { get; private set; }
        public double Current { get; private set; }
        public event Action<bool>? PauseChanged;
        public event Action? ApplicationInterrupted;
        public bool IsApplicationPaused => appPaused || !focused;
        public void SetManualPaused(bool value) { manuallyPaused = value; RefreshPause(); }
        public void Begin(double dspStart, int offsetMs, double automaticLatencySeconds)
        {
            automaticLatency = automaticLatencySeconds;
            start = dspStart; offset = offsetMs; pausedTotal = 0; started = true;
            IsPaused = IsApplicationPaused || manuallyPaused;
            pauseStart = UnityEngine.AudioSettings.dspTime;
            smoother.Reset();
            Current = SongTimeMath.SongTime(pauseStart,start,0,offset,automaticLatency); Sample();
        }
        public double Sample()
        {
            if (!started) return Current;
            double dsp = IsPaused ? pauseStart : UnityEngine.AudioSettings.dspTime;
            double raw = SongTimeMath.SongTime(dsp, start, pausedTotal, offset, automaticLatency);
            if (IsPaused) return Current;
            return Current = smoother.Update(raw, Time.realtimeSinceStartupAsDouble);
        }
        private void OnApplicationPause(bool value)
        { appPaused = value; RefreshPause(); if (value) ApplicationInterrupted?.Invoke(); }
        private void OnApplicationFocus(bool value)
        { focused = value; RefreshPause(); if (!value) ApplicationInterrupted?.Invoke(); }
        private void RefreshPause()
        {
            bool value = IsApplicationPaused || manuallyPaused;
            if (value == IsPaused) return;
            double now = UnityEngine.AudioSettings.dspTime;
            if (value) { Sample(); pauseStart = now; }
            else if (started) pausedTotal += now - pauseStart;
            IsPaused = value;
            smoother.Reset();
            smoother.Update(Current,Time.realtimeSinceStartupAsDouble);
            PauseChanged?.Invoke(value);
        }
    }
}
