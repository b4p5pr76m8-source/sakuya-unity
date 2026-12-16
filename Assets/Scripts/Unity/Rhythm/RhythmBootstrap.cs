#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    [RequireComponent(typeof(SongClock),typeof(RhythmAudio))]
    public sealed class RhythmBootstrap : MonoBehaviour
    {
        [SerializeField] private Camera stageCamera = null!;
        [SerializeField] private AudioClip music = null!;
        [SerializeField] private AudioClip titleMusic = null!;
        [SerializeField] private TextAsset chartJson = null!, textJson = null!;
        [SerializeField] private TMP_FontAsset font = null!, menuFont = null!, largeHeadingFont = null!;
        [SerializeField] private RhythmArt art = new RhythmArt();
        [SerializeField] private AudioClip secondMusic = null!;
        [SerializeField] private TextAsset secondChartJson = null!;
        private readonly Dictionary<string,ChartData> charts = new Dictionary<string,ChartData>();
        private ChartData chart = null!;
        private RhythmSession session = null!;
        private SongClock clock = null!;
        private RhythmAudio audioPlayer = null!;
        private RhythmUiFactory? ui;
        private PointerSource? pointers;
        private RhythmScreenSpace space = null!;
        private Chapter1RoomView room = null!;
        private NoteView notes = null!;
        private RhythmHud hud = null!;
        private int offset;
        private CalibrationView calibration = null!;
        private readonly List<double> calibrationTaps = new List<double>();
        private bool calibrating, calibrationRunning;
        private bool ended = true;
        private TroubleView troubles = null!;
        private SakuyaFlashView flashes = null!;
        private FinaleView finale = null!;
        private MeilingTowerView towers = null!;
        private KungFuView kungFu = null!;
        private SmallStopView smallStop = null!;
        private FeastView feast = null!;
        private FinaleCelebrationView celebration = null!;
        private BowView bow = null!;
        private CanvasGroup hudGroup = null!;
        private FeverView feverView = null!;
        private TitleView title = null!;
        private EpisodeCardView episode = null!;
        private ResultView result = null!;
        private RhythmMenuUi? menuUi;
        private MenuTransitionView transitions = null!;
        private bool CanUseMenu => !clock.IsApplicationPaused && !transitions.BlocksInput;
        private double storyOpenedAt;
        private HowToView howTo = null!;
        private PauseView pauseView = null!;
        private readonly PauseCountdown pauseCountdown = new PauseCountdown();
        private double countdownSample;
        private RhythmScreenFlow flow = null!;
        private RectTransform hudRoot = null!;
        public void Configure(Camera camera, AudioClip music, AudioClip titleMusic, TextAsset chart, TextAsset text, TMP_FontAsset font, TMP_FontAsset menuFont, TMP_FontAsset largeHeadingFont, RhythmArt art)
        { stageCamera = camera; this.music = music; this.titleMusic = titleMusic; chartJson = chart; textJson = text; this.font = font; this.menuFont = menuFont; this.largeHeadingFont = largeHeadingFont; this.art = art; }
        public void ConfigureSecondNight(AudioClip clip,TextAsset chart)
        { secondMusic = clip; secondChartJson = chart; }
        private void Start()
        {
            QualitySettings.vSyncCount = RhythmUnityConfig.VSyncCount;
            Application.targetFrameRate = RhythmUnityConfig.TargetFrameRate;
#if UNITY_IOS || UNITY_ANDROID
            // 起動時の向きは LandscapeLeft。以後はビルド設定で許可した横向きに回転する。
            Screen.orientation = ScreenOrientation.AutoRotation;
#endif
            if (secondMusic == null || secondChartJson == null || !art.HasTowerArt || stageCamera == null || music == null || titleMusic == null || chartJson == null || textJson == null || font == null || menuFont == null || largeHeadingFont == null || !art.IsComplete)
            { Debug.LogError("Rhythm scene references are missing. Run Tools/Sakuya/Setup Rhythm Scene."); enabled = false; return; }
            foreach (var pair in new[] { (NightCatalog.All[0].Id,chartJson), (NightCatalog.All[1].Id,secondChartJson) })
            {
                var loaded = JsonUtility.FromJson<ChartData>(pair.Item2.text);
                var errors = ChartValidator.Validate(loaded);
                if (errors.Count != 0)
                { foreach (string error in errors) Debug.LogError(error); enabled = false; return; }
                charts.Add(pair.Item1,loaded);
            }
            chart = charts[NightCatalog.All[0].Id];
            clock = GetComponent<SongClock>(); audioPlayer = GetComponent<RhythmAudio>();
            audioPlayer.Initialize(music,titleMusic);
            audioPlayer.SetTitleMusicPaused(clock.IsPaused);
            offset = Mathf.Clamp(PlayerPrefs.GetInt(RhythmUnityConfig.CalibrationKey,RhythmConfig.DefaultCalibrationMs),RhythmConfig.MinCalibrationMs,RhythmConfig.MaxCalibrationMs);
            var text = new RhythmText(textJson); font.TryAddCharacters(text.AllCharacters); ui = new RhythmUiFactory(font);
            largeHeadingFont.TryAddCharacters(text.Get("rankS")+text.Get("rankA")+text.Get("rankB")+text.Get("rankC")+text.Get("failed"));
            var canvas = new GameObject("RhythmCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform,false); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = RhythmUnityConfig.ScreenSize; scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = RhythmScreenSpace.CreateRoot(canvas.transform);
            var cutinRoot = RhythmVisualUi.Layer(root,"CutinLayer");
            menuUi = new RhythmMenuUi(ui,menuFont,largeHeadingFont);
            menuUi.WarmGameplayText(text);
            feverView = new FeverView(root,cutinRoot,ui,menuUi,text,art,chart);
            room = new Chapter1RoomView(root,art,feverView.RoomMaterial);
            troubles = new TroubleView(room,art,feverView.RoomMaterial);
            flashes = new SakuyaFlashView(root,room.Outside,art,feverView.RoomMaterial);
            towers = new MeilingTowerView(root,menuUi,text,art,feverView.RoomMaterial);
            var noteRect = RhythmUiFactory.Rect(root,"Notes",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            feast = new FeastView(root,art,feverView.RoomMaterial);
            finale = new FinaleView(root,ui,text,art);
            celebration = new FinaleCelebrationView(root,menuUi,text);
            celebration.PlaceAround(feast.Root);
            feast.PlaceServeAbove(root);
            celebration.BringTextToFront();
            kungFu = new KungFuView(root,cutinRoot,menuUi,text,art);
            celebration.PlaceBelow(kungFu.Root);
            feverView.PlaceOverlayBefore(noteRect);
            smallStop = new SmallStopView(root,art,feverView.RoomMaterial);
            noteRect.SetAsLastSibling();
            noteRect.gameObject.AddComponent<CanvasRenderer>();
            notes = noteRect.gameObject.AddComponent<NoteView>(); notes.Initialize(ui,text);
            hudRoot = RhythmVisualUi.Layer(root,"Hud");
            hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            bow = new BowView(root,art);
            hud = gameObject.AddComponent<RhythmHud>(); hud.Initialize(hudRoot,menuUi,text,art);
            cutinRoot.SetAsLastSibling();
            var seen = new List<string>();
            foreach (var night in NightCatalog.All)
                if (night.Playable && PlayerPrefs.GetInt(RhythmUnityConfig.HowToKey(night.Id),0) != 0) seen.Add(night.Id);
            flow = new RhythmScreenFlow(seen,PlayerPrefs.GetString(RhythmUnityConfig.LastPlayedNightKey,RhythmUnityConfig.FirstNightId));
            title = new TitleView(root,menuUi,text,art,OpenEpisode,BeginCalibration);
            episode = new EpisodeCardView(root,menuUi,text,art,OpenHowTo,SelectNight,ShowTitle,BeginNight,BackToEpisode);
            result = new ResultView(root,menuUi,text,art,ChangeOffset,Retry,OpenEpisode);
            howTo = new HowToView(root,menuUi,text,art,CloseHowTo);
            calibration = new CalibrationView(root,ui,text,BeginCalibration,ShowTitle);
            pauseView = new PauseView(root,menuUi,text,PauseSong,ContinueSong,RetryPausedSong,LeavePausedSong);
            Canvas.ForceUpdateCanvases();
            space = new RhythmScreenSpace(root); room.Fit(space); title.Fit(space); episode.Fit(space); howTo.Fit(space);
            pauseView.Fit(space);
            transitions = new MenuTransitionView(root,menuUi,text,art,title,episode);
            transitions.Fit(space);
            ui.PlaySound = audioPlayer.PlayMenuSound; ui.CanInvoke = () => CanUseMenu;
            pointers = new PointerSource(space,clock,(x,y) => transitions.BlocksInput || pauseView.BlocksInput(x,y));
            clock.PauseChanged += PauseChanged;
            clock.ApplicationInterrupted += ApplicationInterrupted;
            PresentTitle();
        }
        private void OpenEpisode()
        {
            if (!CanUseMenu) return;
            var from = flow.Screen;
            flow.OpenEpisode();
            if (flow.Screen != RhythmScreen.Episode || from == RhythmScreen.Episode) return;
            audioPlayer.PlayMenuSound(from == RhythmScreen.Title ? MenuSound.Forward : MenuSound.Back);
            transitions.Begin(from == RhythmScreen.Title ? MenuTransitionKind.ClockSweep : MenuTransitionKind.Fade,PresentEpisode);
        }
        private void PresentEpisode()
        {
            audioPlayer.PlayTitleMusic();
            ended = true; audioPlayer.Stop(); pointers!.Reset(); notes.Clear(); result.Hide();
            ClearPause();
            towers.Clear(); kungFu.Clear(); troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); smallStop.Clear(); feast.Clear(); celebration.Clear(); bow.Clear(); room.Present(0);
            hudRoot.gameObject.SetActive(false); title.Show(false); episode.Show(true);
            episode.SetHowToOpen(flow.HowToOpen);
            episode.Select(LastPlayedNight());
        }
        private static NightDefinition LastPlayedNight()
        {
            string id=PlayerPrefs.GetString(RhythmUnityConfig.LastPlayedNightKey,RhythmUnityConfig.FirstNightId);
            foreach (var night in NightCatalog.All) if (night.Playable && night.Id==id) return night;
            return NightCatalog.All[0];
        }
        private void SelectNight(NightDefinition night)
        {
            if (!CanUseMenu || !flow.SelectNight(night)) return;
            audioPlayer.PlayMenuSound(MenuSound.Forward);
            episode.Select(night);
            transitions.Begin(MenuTransitionKind.KnifeCut,() =>
            {
                episode.Select(night);
                storyOpenedAt = double.PositiveInfinity;
                episode.SetStory(true);
            });
        }
        private void BeginNight()
        {
            if (!CanUseMenu) return;
            bool start = flow.StartSong(Time.realtimeSinceStartupAsDouble-storyOpenedAt);
            if (!start && !flow.HowToOpen) return;
            audioPlayer.PlayMenuSound(MenuSound.Forward);
            PresentBeforeSong();
        }
        private void BackToEpisode()
        {
            if (!CanUseMenu || !flow.BackToEpisode(Time.realtimeSinceStartupAsDouble-storyOpenedAt)) return;
            audioPlayer.PlayMenuSound(MenuSound.Back);
            transitions.Begin(MenuTransitionKind.Fade,() => { episode.Select(LastPlayedNight()); episode.SetStory(false); });
        }
        private void PresentBeforeSong()
        {
            if (flow.Screen == RhythmScreen.Song) transitions.Begin(MenuTransitionKind.Curtain,BeginSong);
            else if (flow.HowToOpen)
            {
                episode.SetHowToOpen(true); howTo.Show(true,flow.HowToPages);
            }
        }
        private void OpenHowTo()
        {
            if (!CanUseMenu) return;
            flow.OpenHowTo(Time.realtimeSinceStartupAsDouble-storyOpenedAt);
            if (!flow.HowToOpen) return;
            audioPlayer.PlayMenuSound(MenuSound.Normal);
            episode.SetHowToOpen(true); howTo.Show(false,flow.HowToPages);
        }
        private void CloseHowTo()
        {
            if (!CanUseMenu || !flow.HowToOpen) return;
            flow.CloseHowTo(); howTo.Hide(); episode.SetHowToOpen(false);
            PlayerPrefs.SetInt(RhythmUnityConfig.HowToKey(flow.SelectedNight!.Id),1); PlayerPrefs.Save();
            if (flow.Screen == RhythmScreen.Song) transitions.Begin(MenuTransitionKind.Curtain,BeginSong);
        }
        private void Retry()
        {
            if (CanUseMenu && flow.StartSong()) BeginSong();
        }
        private void BeginSong()
        {
            ended = true; audioPlayer.Stop(); ClearPause();
            audioPlayer.StopTitleMusic();
            episode.Show(false); howTo.Hide();
            calibration.Hide(); calibrating = false;
            ended = false; pointers!.Reset(); notes.Clear(); result.Hide();
            title.Show(false); hudRoot.gameObject.SetActive(true); hudGroup.alpha = 1;
            pauseView.SetGameplayAlpha(1,true);
            towers.Clear(); kungFu.Clear(); troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); smallStop.Clear(); feast.Clear(); celebration.Clear(); bow.Clear(); room.Present(0);
            var night = flow.SelectedNight!;
            chart = charts[night.Id];
            feverView.UseChart(chart);
            session = new RhythmSession(chart,RhythmUnityConfig.Seed,night);
            notes.Bind(session);
            audioPlayer.UseMusic(night == NightCatalog.All[1] ? secondMusic : music);
            PlayerPrefs.SetString(RhythmUnityConfig.LastPlayedNightKey,night.Id); PlayerPrefs.Save();
            double latency = AudioOutputLatency.Measure();
            clock.Begin(audioPlayer.Play(),offset,latency);
            if (clock.IsPaused) audioPlayer.SetPaused(true);
            hud.Reset(); hud.Present(session);
        }
        private void ShowTitle()
        {
            if (!CanUseMenu || flow.HowToOpen || flow.Screen == RhythmScreen.Story) return;
            flow.ShowTitle(); audioPlayer.PlayMenuSound(MenuSound.Back);
            transitions.Begin(MenuTransitionKind.Fade,PresentTitle);
        }
        private void PresentTitle()
        {
            if (flow.HowToOpen) return;
            flow.ShowTitle(); episode.Show(false); howTo.Hide();
            calibrating = calibrationRunning = false; calibration.Hide();
            ended = true; audioPlayer.Stop(); pointers!.Reset(); notes.Clear(); result.Hide();
            ClearPause();
            towers.Clear(); kungFu.Clear(); troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); smallStop.Clear(); feast.Clear(); celebration.Clear(); bow.Clear(); room.Present(0);
            hudRoot.gameObject.SetActive(false); title.Show(true);
            audioPlayer.PlayTitleMusic();
        }
        private void Update()
        {
            if (ui == null) return;
            room.Fit(space); title.Fit(space); episode.Fit(space); howTo.Fit(space); RhythmScreenSpace.FitCamera(stageCamera);
            pauseView.Fit(space); hud.Fit(space); result.Fit(space);
            episode.Present(clock.IsApplicationPaused ? 0 : Time.unscaledDeltaTime); result.Present();
            if (double.IsPositiveInfinity(storyOpenedAt) && episode.StoryHasAppeared)
                storyOpenedAt = Time.realtimeSinceStartupAsDouble;
            transitions.Fit(space);
            transitions.Advance(Time.unscaledDeltaTime,clock.IsApplicationPaused);
            if (calibrating)
            {
                if (calibrationRunning && !clock.IsPaused) UpdateCalibration();
                else pointers!.Take();
                return;
            }
            UpdatePause();
            if (ended || clock.IsPaused) { pointers!.Take(); return; }
            double time = clock.Sample();
            session.Step(time,pointers!.Take());
            foreach (var e in session.TakeEvents())
            {
                audioPlayer.PresentJudgement(e,session.Notes[e.NoteId].Kind);
                if (e.Kind == JudgeEventKind.HoldStarted) continue;
                notes.Judge(e,time); troubles.Judge(session,chart,e,time); flashes.Judge(session,e,time);
            }
            foreach (var e in session.TakeFinaleEvents()) audioPlayer.PresentFinale(e);
            troubles.Present(session,chart,time); flashes.Present(session.WorldTime(time)); feverView.Present(session,time);
            smallStop.Present(session,time); towers.Present(session,time);
            kungFu.Present(session,chart,time,space);
            feast.Present(session,time);
            finale.Present(session,time,space);
            celebration.Present(session,time,space);
            bow.Present(session,time,space);
            bool bowing = session.IsBowing(time);
            float hudAlpha = bowing ? 1-Mathf.Clamp01((float)(time-session.BowStartTime)/RhythmUnityConfig.BowFadeSeconds) : 1;
            hudGroup.alpha = hudAlpha; pauseView.SetGameplayAlpha(hudAlpha,!bowing);
            room.Present(feverView.FrozenAmount); notes.Present(session,time); hud.Present(session,BeatMath.SecondsToBeat(chart,time),time,troubles.SeatPose); audioPlayer.Present(session,chart,time);
            if (!session.Finished && !session.Failed) return;
            ended = true; pointers.Reset(); audioPlayer.Stop(); notes.Clear();
            ClearPause();
            towers.Clear(); kungFu.Clear(); feverView.Clear(); finale.Clear(); smallStop.Clear(); feast.Clear(); celebration.Clear(); bow.Clear(); room.Present(0); flashes.Clear(); troubles.Clear();
            flow.FinishSong();
            var earned = RhythmAchievements.Evaluate(session);
            var recorded = NightAchievementStore.Record(flow.SelectedNight!.Id,earned);
            hudRoot.gameObject.SetActive(false);
            result.Show(session,flow.SelectedNight!,offset,recorded.NewlyEarned);
            result.Fit(space);
        }
        private void BeginCalibration()
        {
            if (!CanUseMenu) return;
            audioPlayer.PlayMenuSound(MenuSound.Normal);
            if (calibrating) StartCalibration();
            else transitions.Begin(MenuTransitionKind.Fade,StartCalibration);
        }
        private void StartCalibration()
        {
            audioPlayer.StopTitleMusic();
            ended = true; calibrating = calibrationRunning = true;
            title.Show(false); hudRoot.gameObject.SetActive(false); result.Hide();
            pointers!.Reset(); calibrationTaps.Clear();
            double latency = AudioOutputLatency.Measure();
            clock.Begin(audioPlayer.PlayMetronome(),RhythmConfig.DefaultCalibrationMs,latency);
            calibration.Begin();
            if (clock.IsPaused) audioPlayer.Stop();
        }
        private void UpdateCalibration()
        {
            double time = clock.Sample();
            foreach (var input in pointers!.Take())
            {
                if (input.Phase != PointerPhase.Down || calibration.IsBackInput(input.X,input.Y)) continue;
                calibration.Flash(time);
                if (CalibrationMath.TryGetDelta(input.Time,out _)) calibrationTaps.Add(input.Time);
                if (CalibrationMath.TapRemaining(calibrationTaps.Count) == 0) break;
            }
            var result = CalibrationMath.Estimate(calibrationTaps);
            calibration.Present(time,result);
            if (!result.IsComplete) return;
            calibrationRunning = false; audioPlayer.Stop(); pointers.Reset();
            offset = result.OffsetMs;
            PlayerPrefs.SetInt(RhythmUnityConfig.CalibrationKey,offset); PlayerPrefs.Save();
            calibration.Result(result);
        }
        private void ChangeOffset(int delta)
        {
            offset = Mathf.Clamp(offset+delta,RhythmConfig.MinCalibrationMs,RhythmConfig.MaxCalibrationMs);
            PlayerPrefs.SetInt(RhythmUnityConfig.CalibrationKey,offset); PlayerPrefs.Save(); result.SetOffset(offset);
        }
        private void PauseSong()
        {
            if (ended || calibrating || clock.Current < 0) return;
            pauseCountdown.Pause(); clock.SetManualPaused(true);
            pointers!.Take(); pauseView.Present(true,pauseCountdown);
        }
        private void ContinueSong()
        {
            if (clock.IsApplicationPaused) return;
            pauseCountdown.Continue(); countdownSample = Time.realtimeSinceStartupAsDouble;
            pauseView.Present(true,pauseCountdown);
        }
        private void UpdatePause()
        {
            if (pauseCountdown.IsCountingDown && !clock.IsApplicationPaused)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                pauseCountdown.Advance(now-countdownSample); countdownSample = now;
                if (!pauseCountdown.IsPaused) clock.SetManualPaused(false);
            }
            pauseView.Present(!ended && clock.Current >= 0,pauseCountdown);
        }
        private void ClearPause()
        { pauseCountdown.Reset(); pauseView.Hide(); clock.SetManualPaused(false); }
        private void RetryPausedSong()
        { flow.FinishSong(); Retry(); }
        private void LeavePausedSong()
        { flow.FinishSong(); OpenEpisode(); }
        private void ApplicationInterrupted() => PauseSong();
        private void PauseChanged(bool value)
        {
            audioPlayer.SetTitleMusicPaused(value);
            if (calibrating && calibrationRunning)
            {
                audioPlayer.Stop(); pointers?.Reset(); calibrationTaps.Clear();
                if (!value) StartCalibration();
                return;
            }
            if (ended) return;
            audioPlayer.SetPaused(value);
            if (!value) pointers?.Resume();
        }
        private void LateUpdate() { if (transitions != null) transitions.KeepInFront(); }
        private void OnDestroy()
        {
            if (clock != null)
            { clock.PauseChanged -= PauseChanged; clock.ApplicationInterrupted -= ApplicationInterrupted; }
            pointers?.Dispose(); feverView?.Dispose(); smallStop?.Dispose(); feast?.Dispose(); menuUi?.Dispose(); ui?.Dispose();
        }
    }
}
