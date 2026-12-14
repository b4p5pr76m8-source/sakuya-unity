#nullable enable
namespace Sakuya.Rhythm
{
    public enum RhythmScreen { Title, Episode, NightDetails, Song, Result }
    public sealed class RhythmScreenFlow
    {
        public RhythmScreen Screen { get; private set; } = RhythmScreen.Title;
        public NightDefinition? SelectedNight { get; private set; }
        public bool HowToOpen { get; private set; }
        public bool HowToSeen { get; private set; }
        public RhythmScreenFlow(bool howToSeen) { HowToSeen = howToSeen; }
        public void OpenEpisode()
        {
            if (HowToOpen || (Screen != RhythmScreen.Title && Screen != RhythmScreen.NightDetails && Screen != RhythmScreen.Result)) return;
            Screen = RhythmScreen.Episode;
            HowToOpen = HowToPolicy.ShouldAutoOpen(HowToSeen);
        }
        public bool SelectNight(NightDefinition night)
        {
            if (HowToOpen || Screen != RhythmScreen.Episode || !night.Playable) return false;
            SelectedNight = night; Screen = RhythmScreen.NightDetails; return true;
        }
        public void OpenHowTo() { if (Screen == RhythmScreen.Episode || Screen == RhythmScreen.NightDetails) HowToOpen = true; }
        public void CloseHowTo()
        {
            if (!HowToOpen) return;
            HowToOpen = false; HowToSeen = true;
        }
        public bool StartSong()
        {
            if (HowToOpen || (Screen != RhythmScreen.NightDetails && Screen != RhythmScreen.Result)) return false;
            Screen = RhythmScreen.Song; return true;
        }
        public void FinishSong() { if (Screen == RhythmScreen.Song) Screen = RhythmScreen.Result; }
        public void ShowTitle() { if (!HowToOpen) Screen = RhythmScreen.Title; }
    }
    public static class HowToPolicy
    {
        public static bool ShouldAutoOpen(bool seen) => !seen;
    }
}
