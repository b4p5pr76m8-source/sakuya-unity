#nullable enable
using System;
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmAudio : MonoBehaviour
    {
        private AudioSource music = null!, effects = null!;
        private AudioLowPassFilter lowPass = null!;
        private AudioClip tick = null!, tap = null!;
        private double scheduled, remaining;
        private bool pausedBeforeStart;
        private int lastTick = int.MinValue;
        public void Initialize(AudioClip clip)
        {
            music = gameObject.AddComponent<AudioSource>(); music.playOnAwake = false; music.clip = clip;
            lowPass = gameObject.AddComponent<AudioLowPassFilter>(); lowPass.cutoffFrequency = RhythmUnityConfig.NormalCutoff;
            // Separate object keeps the tap/tick crisp while only the music is filtered.
            var child = new GameObject("RhythmEffects"); child.transform.SetParent(transform,false);
            effects = child.AddComponent<AudioSource>(); effects.playOnAwake = false;
            tick = Wave("Tick",RhythmUnityConfig.TickSeconds,RhythmUnityConfig.TickFrequency);
            tap = Wave("Tap",RhythmUnityConfig.TapSeconds,RhythmUnityConfig.TapFrequency);
        }
        private static AudioClip Wave(string name, float seconds, float frequency)
        {
            int count = (int)(seconds * RhythmUnityConfig.SampleRate); var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                double envelope = 1.0 - (double)i / count;
                data[i] = (float)(Math.Sin(2 * Math.PI * frequency * i / RhythmUnityConfig.SampleRate) * envelope * envelope);
            }
            var clip = AudioClip.Create(name,count,1,RhythmUnityConfig.SampleRate,false); clip.SetData(data,0); return clip;
        }
        public double Play()
        {
            music.Stop(); effects.Stop(); lastTick = int.MinValue;
            scheduled = UnityEngine.AudioSettings.dspTime + RhythmUnityConfig.ScheduleLead;
            music.PlayScheduled(scheduled); return scheduled;
        }
        public void SetPaused(bool paused)
        {
            if (paused)
            {
                remaining = Math.Max(0, scheduled - UnityEngine.AudioSettings.dspTime);
                pausedBeforeStart = remaining > 0;
                if (pausedBeforeStart) music.Stop(); else music.Pause();
                effects.Stop();
            }
            else if (pausedBeforeStart)
            { scheduled = UnityEngine.AudioSettings.dspTime + remaining; music.PlayScheduled(scheduled); }
            else music.UnPause();
        }
        public void Present(RhythmSession session, ChartData chart, double time)
        {
            bool frozen = session.IsFrozen(time);
            lowPass.cutoffFrequency = frozen ? RhythmUnityConfig.FrozenCutoff : RhythmUnityConfig.NormalCutoff;
            music.volume = frozen ? RhythmUnityConfig.FrozenVolume : 1;
            int beat = (int)Math.Floor(BeatMath.SecondsToBeat(chart,time));
            if (frozen && beat != lastTick) effects.PlayOneShot(tick,RhythmUnityConfig.SoundVolume);
            lastTick = beat;
        }
        public void Tap() => effects.PlayOneShot(tap,RhythmUnityConfig.SoundVolume);
        public void Stop() { music.Stop(); effects.Stop(); }
        private void OnDestroy()
        { if (tick != null) Destroy(tick); if (tap != null) Destroy(tap); }
    }
}
