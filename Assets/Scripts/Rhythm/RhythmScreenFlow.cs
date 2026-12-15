#nullable enable
namespace Sakuya.Rhythm
{
    public enum RhythmScreen { Title, Episode, Story, Song, Result }
    public enum HowToOrigin { Story, BeforeSong }
    public sealed class RhythmScreenFlow
    {
        public RhythmScreen Screen { get; private set; } = RhythmScreen.Title;
        public NightDefinition? SelectedNight { get; private set; }
        public bool HowToOpen { get; private set; }
        public bool HowToSeen { get; private set; }
        public HowToOrigin HowToOrigin { get; private set; }
        public RhythmScreenFlow(bool howToSeen)
        {
            HowToSeen = howToSeen;
            foreach (var night in NightCatalog.All) if (night.Playable) { SelectedNight = night; break; }
        }
        public void OpenEpisode()
        {
            if (HowToOpen || (Screen != RhythmScreen.Title && Screen != RhythmScreen.Result)) return;
            Screen = RhythmScreen.Episode;
        }
        public bool SelectNight(NightDefinition night)
        {
            if (HowToOpen || Screen != RhythmScreen.Episode || !night.Playable) return false;
            SelectedNight = night; Screen = RhythmScreen.Story; return true;
        }
        public void OpenHowTo(double elapsedSeconds)
        {
            if (!CanUseStoryButtons(elapsedSeconds)) return;
            HowToOrigin = HowToOrigin.Story; HowToOpen = true;
        }
        public void CloseHowTo()
        {
            if (!HowToOpen) return;
            HowToOpen = false; HowToSeen = true;
            if (HowToOrigin == HowToOrigin.BeforeSong) Screen = RhythmScreen.Song;
        }
        // Result retries bypass the story guard, as do pause retries routed through Result.
        public bool StartSong(double elapsedSeconds = 0)
        {
            if (HowToOpen || SelectedNight == null || !SelectedNight.Playable) return false;
            if (Screen == RhythmScreen.Result) { Screen = RhythmScreen.Song; return true; }
            if (!CanUseStoryButtons(elapsedSeconds)) return false;
            if (!HowToSeen) { HowToOrigin = HowToOrigin.BeforeSong; HowToOpen = true; return false; }
            Screen = RhythmScreen.Song; return true;
        }
        public bool BackToEpisode(double elapsedSeconds)
        {
            if (!CanUseStoryButtons(elapsedSeconds)) return false;
            Screen = RhythmScreen.Episode; return true;
        }
        private bool CanUseStoryButtons(double elapsedSeconds) =>
            !HowToOpen && Screen == RhythmScreen.Story && elapsedSeconds >= RhythmConfig.StoryInputDelaySeconds;
        public void FinishSong() { if (Screen == RhythmScreen.Song) Screen = RhythmScreen.Result; }
        public void ShowTitle() { if (!HowToOpen && Screen != RhythmScreen.Story) Screen = RhythmScreen.Title; }
    }
}
