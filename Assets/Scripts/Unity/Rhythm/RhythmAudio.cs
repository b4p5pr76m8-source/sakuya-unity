#nullable enable
using System;
using Sakuya.Rhythm;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    public enum MenuSound { None, Forward, Normal, Back }
    public sealed class RhythmAudio : MonoBehaviour
    {
        private AudioSource music = null!, effects = null!;
        private AudioSource titleMusic = null!, menuEffects = null!;
        private AudioClip menuForward = null!, menuNormal = null!, menuBack = null!;
        private bool titleMusicPlaying, titleMusicStopping, titleMusicRequested, titleMusicPaused;
        private float titleFadeElapsed, titleFadeStartVolume;
        private AudioLowPassFilter lowPass = null!;
        private AudioClip tick = null!, tap = null!, perfect = null!, click = null!, chargeClick = null!;
        private AudioClip finaleWhoosh = null!;
        private AudioClip towerClink = null!, towerCrash = null!;
        private readonly System.Collections.Generic.HashSet<int> transfersPlayed = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.HashSet<int> crashesPlayed = new System.Collections.Generic.HashSet<int>();
        private AudioClip knifeImpact = null!;
        private int releasesPlayed, tidyPlayed, smallResumesPlayed;
        private readonly System.Collections.Generic.HashSet<int> impactsPlayed = new System.Collections.Generic.HashSet<int>();
        private AudioSource[] metronome = Array.Empty<AudioSource>();
        private double metronomeStart;
        private long nextMetronomeBeat;
        private bool metronomePlaying;
        private double scheduled, remaining;
        private bool pausedBeforeStart;
        private int lastTick = int.MinValue, lastCharge;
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
            var menuChild = new GameObject("RhythmMenuEffects"); menuChild.transform.SetParent(transform,false);
            menuEffects = menuChild.AddComponent<AudioSource>(); menuEffects.playOnAwake = false; menuEffects.ignoreListenerPause = true;
            menuNormal = MenuWave(MenuSound.Normal); menuForward = MenuWave(MenuSound.Forward); menuBack = MenuWave(MenuSound.Back);
            tick = Wave("Tick",RhythmUnityConfig.TickSeconds,RhythmUnityConfig.TickFrequency);
            towerClink = TowerSound(false); towerCrash = TowerSound(true);
            tap = Impact(); perfect = Chime(); finaleWhoosh = Whoosh();
            knifeImpact = Wave("KnifeImpact",RhythmUnityConfig.KnifeImpactSeconds,RhythmUnityConfig.KnifeImpactFrequency);
            chargeClick = Wave("ChargeClick",RhythmUnityConfig.ChargeClickSeconds,RhythmUnityConfig.ChargeClickFrequency);
            click = Wave("Metronome",RhythmUnityConfig.ClickSeconds,RhythmUnityConfig.ClickFrequency);
            metronome = new AudioSource[RhythmUnityConfig.CalibrationAudioSourceCount];
            for (int i = 0; i < metronome.Length; i++)
            {
                var source = child.AddComponent<AudioSource>(); source.playOnAwake = false;
                source.clip = click; source.volume = RhythmUnityConfig.ClickVolume; metronome[i] = source;
            }
        }
        public void PlayMenuSound(MenuSound sound)
        {
            if (sound == MenuSound.None) return;
            menuEffects.PlayOneShot(sound == MenuSound.Forward ? menuForward : sound == MenuSound.Back ? menuBack : menuNormal,RhythmUnityConfig.MenuSoundVolume);
        }
        private static AudioClip MenuWave(MenuSound sound)
        {
            float seconds = sound == MenuSound.Forward ? RhythmUnityConfig.MenuForwardSeconds :
                sound == MenuSound.Back ? RhythmUnityConfig.MenuBackSeconds : RhythmUnityConfig.MenuNormalSeconds;
            float frequency = sound == MenuSound.Back ? RhythmUnityConfig.MenuBackFrequency : RhythmUnityConfig.MenuNormalFrequency;
            int count = (int)(seconds*RhythmUnityConfig.SampleRate); var data = new float[count];
            for (int i=0;i<count;i++)
            {
                double t=(double)i/RhythmUnityConfig.SampleRate;
                double latch = t < RhythmUnityConfig.MenuNormalSeconds ? Math.Sin(2*Math.PI*frequency*t)*
                    Math.Exp(-RhythmUnityConfig.MenuSoundDecay*t/RhythmUnityConfig.MenuNormalSeconds)*
                    (1-t/RhythmUnityConfig.MenuNormalSeconds) : 0;
                double value=latch;
                if (sound == MenuSound.Forward)
                {
                    double chimeTime=t-RhythmUnityConfig.MenuForwardChimeDelay;
                    value*=RhythmUnityConfig.MenuLatchMix;
                    if (chimeTime>=0)
                    {
                        double phase=2*Math.PI*RhythmUnityConfig.MenuForwardFrequency*chimeTime;
                        value+=(Math.Sin(phase)+RhythmUnityConfig.MenuChimeHarmonicMix*Math.Sin(phase*RhythmUnityConfig.MenuChimeHarmonic))*
                            Math.Exp(-RhythmUnityConfig.MenuChimeDecay*chimeTime)*(1-t/seconds)*RhythmUnityConfig.MenuChimeMix;
                    }
                }
                data[i]=(float)value;
            }
            return Clip("Menu"+sound,data);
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
            ScheduleMetronome();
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
        private static AudioClip Whoosh()
        {
            int count = (int)(RhythmUnityConfig.FinaleWhooshSeconds * RhythmUnityConfig.SampleRate);
            var data = new float[count]; uint seed = RhythmUnityConfig.FinaleWhooshSeed;
            double previous = 0;
            for (int i = 0; i < count; i++)
            {
                seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
                double noise = (double)seed / uint.MaxValue * 2 - 1;
                double p = (double)i / count;
                double envelope = Math.Min(1,p / RhythmUnityConfig.FinaleWhooshAttackFraction) *
                    Math.Exp(-p * RhythmUnityConfig.FinaleWhooshDecay) * (1-p);
                data[i] = (float)((noise - previous * RhythmUnityConfig.FinaleWhooshHighPass) * envelope);
                previous = noise;
            }
            return Clip("FinaleWhoosh",data);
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
            metronomeStart = UnityEngine.AudioSettings.dspTime + RhythmUnityConfig.ScheduleLead;
            nextMetronomeBeat = 0; metronomePlaying = true;
            ScheduleMetronome();
            return metronomeStart;
        }
        private void ScheduleMetronome()
        {
            if (!metronomePlaying) return;
            double now = UnityEngine.AudioSettings.dspTime;
            // After a stalled frame, skip missed beats while preserving the original DSP grid.
            if (metronomeStart + nextMetronomeBeat * CalibrationMath.BeatSeconds < now)
                nextMetronomeBeat = (long)Math.Ceiling((now - metronomeStart) / CalibrationMath.BeatSeconds);
            double horizon = now + RhythmUnityConfig.CalibrationScheduleAheadBeats * CalibrationMath.BeatSeconds;
            while (metronomeStart + nextMetronomeBeat * CalibrationMath.BeatSeconds <= horizon)
            {
                double clickTime = metronomeStart + nextMetronomeBeat * CalibrationMath.BeatSeconds;
                metronome[nextMetronomeBeat % metronome.Length].PlayScheduled(clickTime);
                nextMetronomeBeat++;
            }
        }
        public void UseMusic(AudioClip clip) { music.Stop(); music.clip = clip; }
        private static AudioClip TowerSound(bool crash)
        {
            float seconds = crash ? RhythmUnityConfig.TowerCrashSeconds : RhythmUnityConfig.TowerClinkSeconds;
            float frequency = crash ? RhythmUnityConfig.TowerCrashFrequency : RhythmUnityConfig.TowerClinkFrequency;
            float decay = crash ? RhythmUnityConfig.TowerCrashDecay : RhythmUnityConfig.TowerClinkDecay;
            var data = new float[(int)(seconds*RhythmUnityConfig.SampleRate)];
            uint seed = RhythmUnityConfig.TowerSoundSeed;
            for (int i=0;i<data.Length;i++)
            {
                seed ^= seed<<13; seed ^= seed>>17; seed ^= seed<<5;
                double t=(double)i/RhythmUnityConfig.SampleRate, phase=2*Math.PI*frequency*t;
                double noise=(double)seed/uint.MaxValue*2-1;
                double metal=(Math.Sin(phase)+RhythmUnityConfig.TowerSoundHarmonicMix*Math.Sin(phase*RhythmUnityConfig.TowerSoundHarmonic))/
                    (1+RhythmUnityConfig.TowerSoundHarmonicMix);
                data[i]=(float)((crash ? metal*(1-RhythmUnityConfig.TowerSoundNoiseMix)+noise*RhythmUnityConfig.TowerSoundNoiseMix : metal)*
                    Math.Exp(-decay*t)*(1-t/seconds));
            }
            return Clip(crash ? "TowerCrash" : "TowerClink",data);
        }
        public double Play()
        {
            transfersPlayed.Clear(); crashesPlayed.Clear();
            releasesPlayed = tidyPlayed = smallResumesPlayed = 0; impactsPlayed.Clear();
            music.Stop(); effects.Stop(); lastTick = int.MinValue; lastCharge = 0;
            music.volume = 1; lowPass.cutoffFrequency = RhythmUnityConfig.NormalCutoff;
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
                effects.Pause();
            }
            else if (pausedBeforeStart)
            { scheduled = UnityEngine.AudioSettings.dspTime + remaining; music.PlayScheduled(scheduled); }
            else music.UnPause();
            if (!paused) effects.UnPause();
        }
        public void Present(RhythmSession session, ChartData chart, double time)
        {
            foreach (var tower in session.Towers)
            {
                if (tower.State == MeilingTowerState.Collapsed && time >= tower.CollapseTime && crashesPlayed.Add(tower.Index))
                    effects.PlayOneShot(towerCrash,RhythmUnityConfig.TowerCrashVolume);
                if (tower.State == MeilingTowerState.Supported && time >= tower.TransferTime && transfersPlayed.Add(tower.Index))
                    effects.PlayOneShot(towerClink,RhythmUnityConfig.TowerClinkVolume);
            }
            if (session.KungFu != null && session.KungFu.Climaxed && time >= session.KungFu.ServeArrivalTime && transfersPlayed.Add(-1))
                effects.PlayOneShot(towerClink,RhythmUnityConfig.TowerClinkVolume);
            while (releasesPlayed < session.KnifeReleases.Count)
            {
                effects.PlayOneShot(finaleWhoosh,RhythmUnityConfig.FinaleWhooshVolume);
                releasesPlayed++;
            }
            for (int i = 0; i < session.Knives.Count; i++)
            {
                var knife = session.Knives[i];
                if (time < knife.ImpactTime || !impactsPlayed.Add(i)) continue;
                if (time < knife.ReleaseTime) effects.PlayOneShot(knifeImpact,RhythmUnityConfig.KnifeImpactVolume);
            }
            int collected = 0, resumed = 0;
            for (int i = 0; i < session.TimeStops.Count; i++)
            {
                var stop = session.TimeStops[i];
                if (stop.Tidy != null)
                {
                    collected += stop.Tidy.CollectedCount;
                    if (time >= stop.EndTime) resumed++;
                }
                if (stop.Feast != null && time >= stop.Feast.ArrivalTime) resumed++;
                if (stop.Tower != null && time >= stop.EndTime) resumed++;
            }
            while (tidyPlayed < collected) { effects.PlayOneShot(tap,RhythmUnityConfig.TapVolume); tidyPlayed++; }
            while (smallResumesPlayed < resumed) { effects.PlayOneShot(perfect,RhythmUnityConfig.PerfectVolume); smallResumesPlayed++; }
            bool frozen = session.IsFrozen(time);
            lowPass.cutoffFrequency = frozen ? RhythmUnityConfig.FrozenCutoff : RhythmUnityConfig.NormalCutoff;
            if (session.IsCutIn(time))
                music.volume = 1-Mathf.Clamp01((float)(time-session.LastTimeStopTime)/RhythmUnityConfig.CutinMuteFadeSeconds);
            else music.volume = frozen ? RhythmUnityConfig.FrozenVolume : 1;
            if (session.ChargeEarnedCount != lastCharge)
                effects.PlayOneShot(chargeClick,RhythmUnityConfig.ChargeClickVolume);
            lastCharge = session.ChargeEarnedCount;
            int beat = (int)Math.Floor(BeatMath.SecondsToBeat(chart,time));
            if ((frozen || session.IsAnticipating(time)) && beat != lastTick) effects.PlayOneShot(tick,RhythmUnityConfig.SoundVolume);
            lastTick = beat;
        }
        public void PresentFinale(FinaleEvent e)
        {
            if (e.Kind == FinaleEventKind.Now) effects.PlayOneShot(finaleWhoosh,RhythmUnityConfig.FinaleWhooshVolume);
            else if (e.Kind == FinaleEventKind.SelfCaught) effects.PlayOneShot(tap,RhythmUnityConfig.KungFuSelfCatchVolume);
            else if (e.Kind != FinaleEventKind.AllCaught) effects.PlayOneShot(perfect,RhythmUnityConfig.PerfectVolume);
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
        public void Stop() { lowPass.cutoffFrequency = RhythmUnityConfig.NormalCutoff; music.volume = 1; metronomePlaying = false; foreach (var source in metronome) source.Stop(); music.Stop(); effects.Stop(); }
        private void OnDestroy()
        { if (towerClink != null) Destroy(towerClink); if (towerCrash != null) Destroy(towerCrash); if (menuForward != null) Destroy(menuForward); if (menuNormal != null) Destroy(menuNormal); if (menuBack != null) Destroy(menuBack); if (tick != null) Destroy(tick); if (tap != null) Destroy(tap); if (perfect != null) Destroy(perfect); if (click != null) Destroy(click); if (chargeClick != null) Destroy(chargeClick); if (finaleWhoosh != null) Destroy(finaleWhoosh); if (knifeImpact != null) Destroy(knifeImpact); }
    }
}
