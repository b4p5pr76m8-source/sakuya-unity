#nullable enable
using System.Collections.Generic;
using System.Linq;
namespace Sakuya.Rhythm
{
    public enum HowToPage { Dish, Cirno, TimeStop, Tower }
    public enum RhythmScreen { Title, Episode, Story, Song, Result }
    public enum HowToOrigin { Story, BeforeSong }
    public sealed class RhythmScreenFlow
    {
        public RhythmScreen Screen { get; private set; } = RhythmScreen.Title;
        public NightDefinition? SelectedNight { get; private set; }
        public bool HowToOpen { get; private set; }
        private readonly HashSet<string> seen = new HashSet<string>();
        public bool HowToSeen => SelectedNight != null && HasSeenHowTo(SelectedNight.Id);
        public bool HasSeenHowTo(string nightId) => seen.Contains(nightId);
        public IReadOnlyList<string> SeenNightIds => seen.ToArray();
        public IReadOnlyList<HowToPage> HowToPages { get; private set; } = System.Array.Empty<HowToPage>();
        private void PreparePages(bool manual)
        {
            bool second = SelectedNight == NightCatalog.All[1];
            HowToPages = System.Array.AsReadOnly(second && !manual && HasSeenHowTo(NightCatalog.All[0].Id)
                ? new[] { HowToPage.Tower }
                : new[] { HowToPage.Dish, HowToPage.Cirno, second ? HowToPage.Tower : HowToPage.TimeStop });
        }
        public HowToOrigin HowToOrigin { get; private set; }
        public RhythmScreenFlow(bool howToSeen) : this(howToSeen ? new[] { NightCatalog.All[0].Id } : System.Array.Empty<string>()) { }
        public RhythmScreenFlow(IEnumerable<string> seenNightIds,string? lastPlayedNightId = null)
        {
            foreach (var id in seenNightIds) seen.Add(id);
            SelectedNight = NightCatalog.All.FirstOrDefault(n => n.Playable && n.Id == lastPlayedNightId)
                ?? NightCatalog.All.First(n => n.Playable);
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
            PreparePages(true); HowToOrigin = HowToOrigin.Story; HowToOpen = true;
        }
        public void CloseHowTo()
        {
            if (!HowToOpen) return;
            HowToOpen = false; if (SelectedNight != null) seen.Add(SelectedNight.Id);
            if (HowToOrigin == HowToOrigin.BeforeSong) Screen = RhythmScreen.Song;
        }
        // Result retries bypass the story guard, as do pause retries routed through Result.
        public bool StartSong(double elapsedSeconds = 0)
        {
            if (HowToOpen || SelectedNight == null || !SelectedNight.Playable) return false;
            if (Screen == RhythmScreen.Result) { Screen = RhythmScreen.Song; return true; }
            if (!CanUseStoryButtons(elapsedSeconds)) return false;
            if (!HowToSeen) { PreparePages(false); HowToOrigin = HowToOrigin.BeforeSong; HowToOpen = true; return false; }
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
