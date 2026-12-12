#nullable enable
namespace Sakuya.Unity
{
    public static class AudioSettings
    {
        public const int SampleRate=44100, AmbientSeed=7419;
        public const float EffectsVolume=1, AmbientVolume=.018f, AmbientCut=.05f, AmbientReturn=.3f;
        public const double AmbientDuration=24, AirHz=42, AirVolume=.13, AirNoiseVolume=.06, AirSmoothing=.002, AmbientSeamTime=.02, CrackleRate=1.1, CrackleTime=.018, CrackleVolume=.35;
        public const double CrockeryGapMin=3, CrockeryGapRange=4, CrockeryHz=1700, CrockeryTime=.22, CrockeryVolume=.16;
        public const double CrackleDecay=6, CrockeryDecay=8, FilterDefaultQ=1;
        public const string TickPath="Assets/Audio/stop-tick.wav";
    }
}
