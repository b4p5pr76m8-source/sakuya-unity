#nullable enable
using System;
using System.Runtime.InteropServices;
using UnityEngine;
namespace Sakuya.Unity.Rhythm
{
    internal static class AudioOutputLatency
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern double SakuyaAudioOutputLatency();
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureBuffer()
        {
#if UNITY_IOS && !UNITY_EDITOR
            var config = UnityEngine.AudioSettings.GetConfiguration();
            config.dspBufferSize = RhythmUnityConfig.IosDspBufferSize;
            UnityEngine.AudioSettings.Reset(config);
#endif
        }
        public static double Measure()
        {
#if UNITY_IOS && !UNITY_EDITOR
            double latency = SakuyaAudioOutputLatency();
#else
            UnityEngine.AudioSettings.GetDSPBufferSize(out int length,out int count);
            double latency = UnityEngine.AudioSettings.outputSampleRate > 0 ?
                (double)length * count / UnityEngine.AudioSettings.outputSampleRate : 0;
#endif
            return double.IsNaN(latency) ? 0 : Math.Max(0,Math.Min(RhythmUnityConfig.MaxOutputLatencySeconds,latency));
        }
    }
}
