#nullable enable
using System;
using System.Collections.Generic;
namespace Sakuya.Rhythm
{
    // Pure sample generation for the effect sounds. Unity only wraps the arrays in AudioClips.
    public static class EffectSynth
    {
        private static int Count(double seconds) => (int)(seconds*RhythmConfig.SoundRate);
        private static double[] Ring(double seconds,IReadOnlyList<(double f,double a,double d)> parts)
        {
            var x = new double[Count(seconds)];
            for (int i = 0; i < x.Length; i++)
            {
                double t = (double)i/RhythmConfig.SoundRate;
                foreach (var p in parts) x[i] += p.a*Math.Sin(2*Math.PI*p.f*t)*Math.Exp(-p.d*t);
            }
            return x;
        }
        private static double[] Sweep(double seconds,double from,double to,double fall,double decay)
        {
            var x = new double[Count(seconds)]; double phase = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = (double)i/RhythmConfig.SoundRate;
                phase += 2*Math.PI*(to+(from-to)*Math.Exp(-fall*t))/RhythmConfig.SoundRate;
                x[i] = Math.Sin(phase)*Math.Exp(-decay*t);
            }
            return x;
        }
        // Fixed-seed xorshift: the same sound every launch.
        private static double[] Noise(double seconds,uint seed,double decay)
        {
            var x = new double[Count(seconds)]; uint s = seed == 0 ? 1u : seed;
            for (int i = 0; i < x.Length; i++)
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                x[i] = ((double)s/uint.MaxValue*2-1)*Math.Exp(-decay*i/RhythmConfig.SoundRate);
            }
            return x;
        }
        private static double[] BandPass(double[] x,double frequency,double q)
        {
            double w = 2*Math.PI*frequency/RhythmConfig.SoundRate, alpha = Math.Sin(w)/(2*q);
            double a0 = 1+alpha, a1 = -2*Math.Cos(w), a2 = 1-alpha;
            var y = new double[x.Length]; double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double o = (alpha*x[i]-alpha*x2-a1*y1-a2*y2)/a0;
                x2 = x1; x1 = x[i]; y2 = y1; y1 = o; y[i] = o;
            }
            return y;
        }
        private static double[] HighPass(double[] x,double frequency)
        {
            double k = Math.Exp(-2*Math.PI*frequency/RhythmConfig.SoundRate), previous = 0, o = 0;
            var y = new double[x.Length];
            for (int i = 0; i < x.Length; i++) { o = k*(o+x[i]-previous); previous = x[i]; y[i] = o; }
            return y;
        }
        private static void Add(double[] into,double[] x,double at = 0,double gain = 1)
        {
            int start = Count(at);
            for (int i = 0; i < x.Length && start+i < into.Length; i++) into[start+i] += x[i]*gain;
        }
        private static double Scale(double[] x)
        {
            double peak = 0; foreach (double v in x) peak = Math.Max(peak,Math.Abs(v));
            return peak > 0 ? RhythmConfig.SoundPeak/peak : 0;
        }
        private static float[] ToFloats(double[] x,double scale)
        {
            var y = new float[x.Length]; for (int i = 0; i < x.Length; i++) y[i] = (float)(x[i]*scale); return y;
        }
        private static double[] Bite(uint seed)
        {
            var x = Ring(RhythmConfig.DialSeconds,RhythmConfig.DialBody);
            Add(x,BandPass(Noise(RhythmConfig.DialBiteSeconds,seed,RhythmConfig.DialBiteDecay),RhythmConfig.DialBiteFrequency,RhythmConfig.DialBiteQ));
            return x;
        }
        public static float[] DialClick()
        {
            var x = Bite(RhythmConfig.DialSeedFirst);
            Add(x,Bite(RhythmConfig.DialSeedSecond),RhythmConfig.DialSecondBiteAt,RhythmConfig.DialSecondBiteGain);
            return ToFloats(x,Scale(x));
        }
        private static double[] RawTap()
        {
            var x = Sweep(RhythmConfig.TapSeconds,RhythmConfig.TapPitchFrom,RhythmConfig.TapPitchTo,RhythmConfig.TapPitchFall,RhythmConfig.TapBodyDecay);
            Add(x,HighPass(Noise(RhythmConfig.TapSkinSeconds,RhythmConfig.TapSkinSeed,RhythmConfig.TapSkinDecay),RhythmConfig.TapSkinHighPass));
            Add(x,BandPass(Noise(RhythmConfig.TapSnapSeconds,RhythmConfig.TapSnapSeed,RhythmConfig.TapSnapDecay),RhythmConfig.TapSnapFrequency,RhythmConfig.TapSnapQ));
            return x;
        }
        public static float[] Tap() { var x = RawTap(); return ToFloats(x,Scale(x)); }
        // Played on top of Tap for a perfect hit, so it shares the tap's loudness scale.
        public static float[] Shine()
        {
            var x = Ring(RhythmConfig.ShineSeconds,RhythmConfig.ShineParts);
            return ToFloats(x,RhythmConfig.ShineGain*Scale(RawTap()));
        }
    }
}
