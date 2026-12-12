#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    internal sealed class SoundPlayer : IDisposable
    {
        private readonly SoundSynth synth=new SoundSynth();
        private readonly SoundFeedback feedback=new SoundFeedback();
        private readonly GameObject root;
        private readonly AudioSource effects,tick,ambient;
        private readonly AudioClip room;
        public SoundPlayer(Transform parent,AudioClip? stopTick)
        {
            root=new GameObject("Room audio"); root.transform.SetParent(parent,false);
            effects=Source("Effects",false,AudioSettings.EffectsVolume);
            tick=Source("Stopped seconds",true,0); tick.clip=stopTick;
            room=CreateRoom(); ambient=Source("Quiet dining room",true,0); ambient.clip=room; ambient.Play();
        }
        private AudioSource Source(string name,bool loop,float volume)
        {
            var go=new GameObject(name); go.transform.SetParent(root.transform,false);
            var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;source.volume=volume;return source;
        }
        public void Observe(GameState before,GameState after,double dt)
        {
            bool stopped=after.Screen==Sakuya.Game.Screen.Play && after.Mode==TimeMode.Stopped;
            if(stopped && before.Mode!=TimeMode.Stopped && tick.clip!=null) { tick.volume=(float)Config.Sound.StopTickVolume;tick.Play(); }
            foreach(var cue in feedback.Observe(before,after,dt)) effects.PlayOneShot(synth.Clip(cue));
        }
        public void Render(GameState state,float dt)
        {
            bool stopped=state.Screen==Sakuya.Game.Screen.Play && state.Mode==TimeMode.Stopped;
            if(!stopped && tick.isPlaying)
            {
                tick.volume=Mathf.MoveTowards(tick.volume,0,dt*(float)(Config.Sound.StopTickVolume/Config.Sound.StopTickFadeTime));
                if(tick.volume==0) tick.Stop();
            }
            bool quiet=state.Screen!=Sakuya.Game.Screen.Play || stopped && state.StopElapsed>=Config.Cutin.ExitTime;
            ambient.volume=Mathf.MoveTowards(ambient.volume,quiet?0:AudioSettings.AmbientVolume,dt*AudioSettings.AmbientVolume/(quiet?AudioSettings.AmbientCut:AudioSettings.AmbientReturn));
        }
        // ゲームの乱数列は消費しない。ループ境界の空気音も連続。
        private static AudioClip CreateRoom()
        {
            var random=new System.Random(AudioSettings.AmbientSeed);
            var data=new float[(int)(AudioSettings.AmbientDuration*AudioSettings.SampleRate)];
            double air=0;
            for(int i=0;i<data.Length;i++)
            {
                double t=(double)i/AudioSettings.SampleRate;
                air+=(random.NextDouble()*2-1-air)*AudioSettings.AirSmoothing;
                double seam=Math.Min(1,Math.Min(t,AudioSettings.AmbientDuration-t)/AudioSettings.AmbientSeamTime);
                data[i]+=(float)(Math.Sin(2*Math.PI*AudioSettings.AirHz*t)*AudioSettings.AirVolume+air*AudioSettings.AirNoiseVolume*seam);
                if(random.NextDouble()<AudioSettings.CrackleRate/AudioSettings.SampleRate)
                    for(int j=0;j<AudioSettings.CrackleTime*AudioSettings.SampleRate && i+j<data.Length;j++) data[i+j]+=(float)((random.NextDouble()*2-1)*Math.Exp(-j/(AudioSettings.SampleRate*AudioSettings.CrackleTime)*AudioSettings.CrackleDecay)*AudioSettings.CrackleVolume);
            }
            for(double start=AudioSettings.CrockeryGapMin;start<AudioSettings.AmbientDuration-AudioSettings.CrockeryTime;start+=AudioSettings.CrockeryGapMin+random.NextDouble()*AudioSettings.CrockeryGapRange)
                for(int j=0;j<AudioSettings.CrockeryTime*AudioSettings.SampleRate;j++)
                { double t=(double)j/AudioSettings.SampleRate;data[(int)(start*AudioSettings.SampleRate)+j]+=(float)(Math.Sin(2*Math.PI*AudioSettings.CrockeryHz*t)*Math.Exp(-t/AudioSettings.CrockeryTime*AudioSettings.CrockeryDecay)*AudioSettings.CrockeryVolume); }
            return SoundSynth.MakeClip("Candle, air and distant crockery",data);
        }
        public void Suspend(bool value) { foreach(var source in new[]{effects,tick,ambient}) { if(value) source.Pause();else source.UnPause(); } }
        public void Dispose() { UnityEngine.Object.Destroy(root);synth.Dispose();UnityEngine.Object.Destroy(room); }
    }
}
