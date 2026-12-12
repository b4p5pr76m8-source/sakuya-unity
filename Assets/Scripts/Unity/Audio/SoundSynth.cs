#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    // AudioClip の寿命・重ね方・指数減衰を WebAudio の予約と合わせる。
    internal sealed class SoundSynth : IDisposable
    {
        private readonly Dictionary<(SoundKind,int),AudioClip> clips=new Dictionary<(SoundKind,int),AudioClip>();
        private enum Wave { Sine, Triangle, Square }
        public SoundSynth()
        {
            foreach(SoundKind kind in Enum.GetValues(typeof(SoundKind)))
                for(int p=0;p<=(kind==SoundKind.Plate?(int)Config.Sound.MaxPitchStep:0);p++) clips[(kind,p)]=Create(kind,p);
        }
        public AudioClip Clip(SoundCue cue) => clips[(cue.Kind,Math.Min((int)Config.Sound.MaxPitchStep,cue.PitchStep))];
        private static AudioClip Create(SoundKind kind,int pitch)
        {
            var notes=new List<float[]>();
            void Note(double hz,double time,double delay=0,double volume=Config.Sound.Volume,Wave wave=Wave.Sine,double lowpass=0,double vibrato=0,double depth=0,double tremolo=0,double tremoloDepth=0)
            {
                var data=new float[(int)Math.Ceiling((delay+time)*AudioSettings.SampleRate)];
                double phase=0; var filter=new Biquad();
                for(int i=(int)(delay*AudioSettings.SampleRate);i<data.Length;i++)
                {
                    double t=(double)i/AudioSettings.SampleRate-delay;
                    double frequency=hz+depth*Math.Sin(2*Math.PI*vibrato*t);
                    double value=Oscillator(phase,wave,frequency);
                    phase+=frequency/AudioSettings.SampleRate;
                    if(lowpass>0) value=filter.Apply(value,lowpass,AudioSettings.FilterDefaultQ,Filter.Lowpass);
                    data[i]=(float)(value*volume*Math.Pow(Config.Sound.Floor/volume,t/time)*(1+tremoloDepth*Math.Sin(2*Math.PI*tremolo*t)));
                }
                notes.Add(data);
            }
            void Sequence(IReadOnlyList<double> hz,double time,double gap,double volume=Config.Sound.Volume,Wave wave=Wave.Sine,double ratio=1)
            { for(int i=0;i<hz.Count;i++) Note(hz[i]*ratio,time,i*gap,volume,wave); }
            void Noise(double time,double hz,Filter type,double q,double volume=1,double endHz=0)
            {
                var data=new float[(int)Math.Ceiling(time*AudioSettings.SampleRate)]; uint seed=(uint)Config.Sound.NoiseSeed; var filter=new Biquad();
                for(int i=0;i<data.Length;i++)
                {
                    seed=unchecked(seed*(uint)Config.Rng.Multiplier+(uint)Config.Rng.Increment);
                    double t=(double)i/data.Length;
                    double value=(seed/Config.Rng.Range*2-1)*(1-t);
                    data[i]=(float)(filter.Apply(value,hz*Math.Pow((endHz>0?endHz:hz)/hz,t),q,type)*Config.Sound.Volume*volume);
                }
                notes.Add(data);
            }
            switch(kind)
            {
                case SoundKind.Button:
                    for(int i=0;i<Config.Sound.Button.Notes.Count;i++) Note(Config.Sound.Button.Notes[i],Config.Sound.Button.Time,i*Config.Sound.Button.Gap,Config.Sound.Button.Volume*(i==0?1:Config.Sound.Button.UpperVolumeRatio)); break;
                case SoundKind.ResultSuccess:
                    var phrase=new List<double>(Config.Sound.ResultSuccess.Notes); phrase.AddRange(Config.Sound.ResultSuccess.Chord);
                    for(int i=0;i<phrase.Count;i++) { int beat=Math.Min(i,Config.Sound.ResultSuccess.Notes.Count-1); double time=Config.Sound.ResultSuccess.Beat*(beat==Config.Sound.ResultSuccess.Notes.Count-1?Config.Sound.ResultSuccess.LastBeats:1), delay=beat*Config.Sound.ResultSuccess.Beat;
                        Note(phrase[i],time,delay,Config.Sound.ResultSuccess.Volume,Wave.Triangle); Note(phrase[i]*Config.Sound.ResultSuccess.OvertoneRatio,time,delay,Config.Sound.ResultSuccess.OvertoneVolume); } break;
                case SoundKind.ResultFailure:
                    for(int i=0;i<Config.Sound.ResultFailure.Notes.Count;i++) Note(Config.Sound.ResultFailure.Notes[i],Config.Sound.ResultFailure.Time,i*Config.Sound.ResultFailure.Time,Config.Sound.ResultFailure.Volume,Wave.Square,Config.Sound.ResultFailure.LowpassHz,Config.Sound.ResultFailure.VibratoHz,Config.Sound.ResultFailure.VibratoDepth);
                    Note(Config.Sound.ResultFailure.BassHz,Config.Sound.ResultFailure.BassTime,Config.Sound.ResultFailure.Notes.Count*Config.Sound.ResultFailure.Time+Config.Sound.ResultFailure.BassGap,Config.Sound.ResultFailure.BassVolume); break;
                case SoundKind.BundleTwo:
                    Sequence(Config.Sound.BundleTwo.Notes,Config.Sound.BundleTwo.Time,Config.Sound.BundleTwo.Gap,Config.Sound.BundleTwo.Volume,Wave.Triangle);
                    Note(Config.Sound.BundleTwo.AccentHz,Config.Sound.BundleTwo.AccentTime,Config.Sound.BundleTwo.AccentDelay,Config.Sound.BundleTwo.AccentVolume); break;
                case SoundKind.BundleMany:
                    Sequence(Config.Sound.BundleMany.Notes,Config.Sound.BundleMany.Time,Config.Sound.BundleMany.Gap,Config.Sound.BundleMany.Volume,Wave.Triangle);
                    foreach(double hz in Config.Sound.BundleMany.Chord) Note(hz,Config.Sound.BundleMany.ChordTime,Config.Sound.BundleMany.ChordDelay,Config.Sound.BundleMany.ChordVolume,tremolo:Config.Sound.BundleMany.TremoloHz,tremoloDepth:Config.Sound.BundleMany.TremoloDepth); break;
                case SoundKind.Fanfare: Sequence(Config.Sound.FanfareNotes,Config.Sound.FanfareTime,Config.Sound.FanfareGap); break;
                case SoundKind.Resolved: Sequence(Config.Sound.Notes,Config.Sound.NoteTime,Config.Sound.NoteGap); break;
                case SoundKind.Warning: Sequence(Config.Sound.WarningNotes,Config.Sound.WarningTime,Config.Sound.WarningTime); break;
                case SoundKind.Plate: Sequence(Config.Sound.PlateNotes,Config.Sound.PlateTime,Config.Sound.PlateGap,wave:Wave.Triangle,ratio:Feedback.PlatePitch(pitch)); break;
                case SoundKind.Cutin: Note(Config.Sound.CutinHz,Config.Sound.CutinTime); break;
                case SoundKind.Perfect: Note(Config.Sound.PerfectHz,Config.Sound.PerfectTime); break;
                case SoundKind.Stop: Note(Config.Sound.StopHz,Config.Sound.ClickTime); break;
                case SoundKind.Resume: Note(Config.Sound.ResumeHz,Config.Sound.ClickTime); break;
                case SoundKind.WindClick: Note(Config.WindSound.ClickHz,Config.WindSound.ClickTime,volume:Config.Sound.Volume*Config.WindSound.ClickVolume); break;
                case SoundKind.WindFull: Note(Config.WindSound.FullHz,Config.WindSound.FullTime); break;
                case SoundKind.Barrier: Note(Config.Reimu.HitHz,Config.Reimu.HitTime); break;
                case SoundKind.Curtain: Noise(Config.Sound.CurtainTime,Config.Sound.CurtainHz,Filter.Bandpass,Config.Sound.CurtainQ); break;
                case SoundKind.Broken: Noise(Config.Sound.NoiseTime,Config.Sound.NoiseHz,Filter.Highpass,Config.Sound.NoiseQ); break;
                case SoundKind.SunFailed: Noise(Config.SunDraw.NoiseTime,Config.Sound.NoiseHz,Filter.Allpass,0); Note(Config.SunDraw.ClickHz,Config.SunDraw.ClickTime); break;
                case SoundKind.Pen: Noise(Config.StrokeSound.PenTime,Config.StrokeSound.PenHz,Filter.Bandpass,Config.StrokeSound.Q,Config.StrokeSound.PenVolume); break;
                case SoundKind.Dash: Noise(Config.StrokeSound.DashTime,Config.StrokeSound.DashHz,Filter.Bandpass,Config.StrokeSound.Q,endHz:Config.StrokeSound.DashEndHz); break;
            }
            int length=1; foreach(var n in notes) length=Math.Max(length,n.Length);
            var mix=new float[length]; foreach(var n in notes) for(int i=0;i<n.Length;i++) mix[i]+=n[i];
            return MakeClip(kind.ToString()+pitch,mix);
        }
        private static double PolyBlep(double t,double dt) { if(t<dt) { t/=dt; return t+t-t*t-1; } if(t>1-dt) { t=(t-1)/dt; return t*t+t+t+1; } return 0; }
        private static double Oscillator(double phase,Wave wave,double hz)
        {
            double t=phase-Math.Floor(phase);
            if(wave==Wave.Sine) return Math.Sin(2*Math.PI*t);
            if(wave==Wave.Square) return (t<.5?1:-1)+PolyBlep(t,hz/AudioSettings.SampleRate)-PolyBlep((t+.5)%1,hz/AudioSettings.SampleRate);
            // WebAudio の帯域制限された三角波を奇数倍音で合成。
            double value=0; for(int n=1;n*hz<AudioSettings.SampleRate*.5;n+=2) value+=((n%4==1)?1:-1)*Math.Sin(2*Math.PI*n*t)/(n*n);
            return value*8/(Math.PI*Math.PI);
        }
        internal static AudioClip MakeClip(string name,float[] data) { var clip=AudioClip.Create(name,data.Length,1,AudioSettings.SampleRate,false); clip.SetData(data,0); return clip; }
        private enum Filter { Lowpass, Highpass, Bandpass, Allpass }
        private struct Biquad
        {
            private double x1,x2,y1,y2;
            public double Apply(double x,double hz,double q,Filter type)
            {
                double w=2*Math.PI*hz/AudioSettings.SampleRate,c=Math.Cos(w),s=Math.Sin(w);
                // WebAudio low/highpass Q は dB。bandpass/allpass は線形 Q。
                double alpha=type==Filter.Lowpass || type==Filter.Highpass?s/(2*Math.Pow(10,q/20)):s/(2*Math.Max(double.Epsilon,q));
                if(type==Filter.Allpass && q==0) return x;
                double b0,b1,b2,a0=1+alpha,a1=-2*c,a2=1-alpha;
                if(type==Filter.Lowpass) { b0=(1-c)/2;b1=1-c;b2=b0; }
                else if(type==Filter.Highpass) { b0=(1+c)/2;b1=-(1+c);b2=b0; }
                else if(type==Filter.Bandpass) { b0=alpha;b1=0;b2=-alpha; }
                else { b0=1-alpha;b1=-2*c;b2=1+alpha; }
                double y=(b0*x+b1*x1+b2*x2-a1*y1-a2*y2)/a0;x2=x1;x1=x;y2=y1;y1=y;return y;
            }
        }
        public void Dispose() { foreach(var clip in clips.Values) UnityEngine.Object.Destroy(clip); }
    }
}
