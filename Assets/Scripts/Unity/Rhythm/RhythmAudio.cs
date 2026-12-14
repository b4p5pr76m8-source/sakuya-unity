#nullable enable
using System;
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public sealed class RhythmAudio : MonoBehaviour
    {
        private AudioSource music = null!, effects = null!;
        private AudioSource titleMusic = null!;
        private bool titleMusicPlaying, titleMusicStopping, titleMusicRequested, titleMusicPaused;
        private float titleFadeElapsed, titleFadeStartVolume;
        private AudioLowPassFilter lowPass = null!;
        private AudioClip tick = null!, tap = null!, perfect = null!, click = null!;
        private AudioSource[] metronome = Array.Empty<AudioSource>();
        private double scheduled, remaining;
        private bool pausedBeforeStart;
        private int lastTick = int.MinValue;
        public void Initialize(AudioClip clip, AudioClip titleClip)
        {
            music = gameObject.AddComponent<AudioSource>(); music.playOnAwake = false; music.clip = clip;
            lowPass = gameObject.AddComponent<AudioLowPassFilter>(); lowPass.cutoffFrequency = RhythmUnityConfig.NormalCutoff;
            // A separate object also keeps the title music outside the song's low-pass filter.
            var titleChild = new GameObject("RhythmTitleMusic"); titleChild.transform.SetParent(transform,false);
            titleMusic = titleChild.AddComponent<AudioSource>(); titleMusic.playOnAwake = false;
            titleMusic.clip = titleClip; titleMusic.loop = true; titleMusic.volume = 0;
            // Separate object keeps the tap/tick crisp while only the music is filtered.
            var child = new GameObject("RhythmEffects"); child.transform.SetParent(transform,false);
            effects = child.AddComponent<AudioSource>(); effects.playOnAwake = false;
            tick = Wave("Tick",RhythmUnityConfig.TickSeconds,RhythmUnityConfig.TickFrequency);
            tap = Impact(); perfect = Chime();
            click = Wave("Metronome",RhythmUnityConfig.ClickSeconds,RhythmUnityConfig.ClickFrequency);
            metronome = new AudioSource[RhythmConfig.CalibrationClickCount];
            for (int i = 0; i < metronome.Length; i++)
            {
                var source = child.AddComponent<AudioSource>(); source.playOnAwake = false;
                source.clip = click; source.volume = RhythmUnityConfig.ClickVolume; metronome[i] = source;
            }
        }
        public void PlayTitleMusic()
        {
            titleMusicRequested = true;
            // Track playback explicitly: AudioSource.isPlaying is false while paused.
            if (titleMusicPlaying) return;
            titleMusicPlaying = true; titleMusicStopping = false; titleFadeElapsed = 0;
            titleMusic.volume = 0; titleMusic.Play();
            if (titleMusicPaused) titleMusic.Pause();
        }
        public void StopTitleMusic()
        {
            titleMusicRequested = false;
            if (!titleMusicPlaying || titleMusicStopping) return;
            titleMusicStopping = true; titleFadeElapsed = 0; titleFadeStartVolume = titleMusic.volume;
        }
        public void SetTitleMusicPaused(bool paused)
        {
            titleMusicPaused = paused;
            if (!titleMusicPlaying) return;
            if (paused) titleMusic.Pause(); else titleMusic.UnPause();
        }
        private void Update()
        {
            if (!titleMusicPlaying || titleMusicPaused) return;
            titleFadeElapsed += Time.unscaledDeltaTime;
            float duration = titleMusicStopping ? RhythmUnityConfig.TitleMusicFadeOutSeconds : RhythmUnityConfig.TitleMusicFadeInSeconds;
            titleMusic.volume = Mathf.Lerp(titleMusicStopping ? titleFadeStartVolume : 0,
                titleMusicStopping ? 0 : RhythmUnityConfig.TitleMusicVolume,titleFadeElapsed / duration);
            if (!titleMusicStopping || titleFadeElapsed < duration) return;
            titleMusic.Stop(); titleMusicPlaying = false; titleMusicStopping = false;
            // A quick return to a menu during fade-out still restarts from the beginning after stopping.
            if (titleMusicRequested) PlayTitleMusic();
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
        private static AudioClip Impact()
        {
            int count = (int)(RhythmUnityConfig.TapSeconds * RhythmUnityConfig.SampleRate);
            var data = new float[count]; uint noise = RhythmUnityConfig.TapNoiseSeed;
            for (int i = 0; i < count; i++)
            {
                // Fixed-seed xorshift makes the attack reproducible.
                noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                double t = (double)i / RhythmUnityConfig.SampleRate;
                double n = (double)noise / uint.MaxValue * 2 - 1;
                data[i] = (float)(n * RhythmUnityConfig.TapNoiseMix * Math.Exp(-t * RhythmUnityConfig.TapNoiseDecay) +
                    Math.Sin(2 * Math.PI * RhythmUnityConfig.TapFrequency * t) * RhythmUnityConfig.TapToneMix * Math.Exp(-t * RhythmUnityConfig.TapDecay));
            }
            return Clip("Tap",data);
        }
        private static AudioClip Chime()
        {
            int count = (int)(RhythmUnityConfig.PerfectSeconds * RhythmUnityConfig.SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / RhythmUnityConfig.SampleRate;
                double phase = 2 * Math.PI * RhythmUnityConfig.PerfectFrequency * t;
                data[i] = (float)((Math.Sin(phase) + RhythmUnityConfig.PerfectMix2 * Math.Sin(phase * RhythmUnityConfig.PerfectHarmonic2) +
                    RhythmUnityConfig.PerfectMix3 * Math.Sin(phase * RhythmUnityConfig.PerfectHarmonic3)) /
                    (1 + RhythmUnityConfig.PerfectMix2 + RhythmUnityConfig.PerfectMix3) * Math.Exp(-t * RhythmUnityConfig.PerfectDecay));
            }
            return Clip("Perfect",data);
        }
        private static AudioClip Clip(string name, float[] data)
        { var clip = AudioClip.Create(name,data.Length,1,RhythmUnityConfig.SampleRate,false); clip.SetData(data,0); return clip; }
        public double PlayMetronome()
        {
            Stop();
            double start = UnityEngine.AudioSettings.dspTime + RhythmUnityConfig.ScheduleLead;
            for (int i = 0; i < metronome.Length; i++) metronome[i].PlayScheduled(start + i * CalibrationMath.BeatSeconds);
            return start;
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
        public void PresentJudgement(JudgeEvent e, NoteKind noteKind)
        {
            if (e.Result == Judgement.Miss) return;
            if (e.Kind == JudgeEventKind.HoldStarted) effects.PlayOneShot(tap,RhythmUnityConfig.TapVolume);
            else if (noteKind == NoteKind.Hold) effects.PlayOneShot(perfect,RhythmUnityConfig.PerfectVolume);
            else
            {
                effects.PlayOneShot(tap,RhythmUnityConfig.TapVolume);
                if (e.Result == Judgement.Perfect) effects.PlayOneShot(perfect,RhythmUnityConfig.PerfectVolume);
            }
        }
        public void Stop() { foreach (var source in metronome) source.Stop(); music.Stop(); effects.Stop(); }
        private void OnDestroy()
        { if (tick != null) Destroy(tick); if (tap != null) Destroy(tap); if (perfect != null) Destroy(perfect); if (click != null) Destroy(click); }
    }
}
