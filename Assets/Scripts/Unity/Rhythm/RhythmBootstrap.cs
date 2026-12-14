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
        [SerializeField] private TMP_FontAsset font = null!;
        [SerializeField] private RhythmArt art = new RhythmArt();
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
        private FeverView feverView = null!;
        private TitleView title = null!;
        private EpisodeCardView episode = null!;
        private NightDetailsView nightDetails = null!;
        private HowToView howTo = null!;
        private PauseView pauseView = null!;
        private readonly PauseCountdown pauseCountdown = new PauseCountdown();
        private double countdownSample;
        private RhythmScreenFlow flow = null!;
        private RectTransform hudRoot = null!;
        public void Configure(Camera camera, AudioClip music, AudioClip titleMusic, TextAsset chart, TextAsset text, TMP_FontAsset font, RhythmArt art)
        { stageCamera = camera; this.music = music; this.titleMusic = titleMusic; chartJson = chart; textJson = text; this.font = font; this.art = art; }
        private void Start()
        {
            QualitySettings.vSyncCount = RhythmUnityConfig.VSyncCount;
            Application.targetFrameRate = RhythmUnityConfig.TargetFrameRate;
#if UNITY_IOS || UNITY_ANDROID
            // 起動時の向きは LandscapeLeft。以後はビルド設定で許可した横向きに回転する。
            Screen.orientation = ScreenOrientation.AutoRotation;
#endif
            if (stageCamera == null || music == null || titleMusic == null || chartJson == null || textJson == null || font == null || !art.IsComplete)
            { Debug.LogError("Rhythm scene references are missing. Run Tools/Sakuya/Setup Rhythm Scene."); enabled = false; return; }
            chart = JsonUtility.FromJson<ChartData>(chartJson.text);
            var errors = ChartValidator.Validate(chart);
            if (errors.Count != 0)
            { foreach (string error in errors) Debug.LogError(error); enabled = false; return; }
            clock = GetComponent<SongClock>(); audioPlayer = GetComponent<RhythmAudio>();
            audioPlayer.Initialize(music,titleMusic);
            audioPlayer.SetTitleMusicPaused(clock.IsPaused);
            offset = Mathf.Clamp(PlayerPrefs.GetInt(RhythmUnityConfig.CalibrationKey,RhythmConfig.DefaultCalibrationMs),RhythmConfig.MinCalibrationMs,RhythmConfig.MaxCalibrationMs);
            var text = new RhythmText(textJson); ui = new RhythmUiFactory(font);
            var canvas = new GameObject("RhythmCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform,false); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = RhythmUnityConfig.ScreenSize; scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = RhythmScreenSpace.CreateRoot(canvas.transform);
            var cutinRoot = RhythmVisualUi.Layer(root,"CutinLayer");
            feverView = new FeverView(root,cutinRoot,ui,text,art,chart);
            room = new Chapter1RoomView(root,art,feverView.RoomMaterial);
            troubles = new TroubleView(room,art,feverView.RoomMaterial);
            flashes = new SakuyaFlashView(root,room.Outside,art,feverView.RoomMaterial);
            var noteRect = RhythmUiFactory.Rect(root,"Notes",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            finale = new FinaleView(root,ui,text,art);
            feverView.PlaceOverlayBefore(noteRect);
            noteRect.SetAsLastSibling();
            noteRect.gameObject.AddComponent<CanvasRenderer>();
            notes = noteRect.gameObject.AddComponent<NoteView>(); notes.Initialize(ui,text);
            hudRoot = RhythmVisualUi.Layer(root,"Hud");
            hud = gameObject.AddComponent<RhythmHud>(); hud.Initialize(hudRoot,ui,text,art);
            cutinRoot.SetAsLastSibling();
            flow = new RhythmScreenFlow(PlayerPrefs.GetInt(RhythmUnityConfig.HowToSeenKey,0) != 0);
            title = new TitleView(root,ui,text,art,OpenEpisode,BeginCalibration);
            episode = new EpisodeCardView(root,ui,text,art,OpenHowTo,OpenNightDetails,ShowTitle);
            nightDetails = new NightDetailsView(root,ui,text,art,OpenEpisode,Retry,OpenHowTo);
            howTo = new HowToView(root,ui,text,art,CloseHowTo);
            calibration = new CalibrationView(root,ui,text,BeginCalibration,ShowTitle);
            pauseView = new PauseView(root,ui,text,PauseSong,ContinueSong,RetryPausedSong,LeavePausedSong);
            Canvas.ForceUpdateCanvases();
            space = new RhythmScreenSpace(root); room.Fit(space); title.Fit(space); episode.Fit(space); nightDetails.Fit(space); howTo.Fit(space);
            pauseView.Fit(space);
            pointers = new PointerSource(space,clock,(x,y) => pauseView.BlocksInput(x,y));
            clock.PauseChanged += PauseChanged;
            clock.ApplicationInterrupted += ApplicationInterrupted;
            ShowTitle();
        }
        private void OpenEpisode()
        {
            flow.OpenEpisode();
            if (flow.Screen != RhythmScreen.Episode) return;
            audioPlayer.PlayTitleMusic();
            ended = true; audioPlayer.Stop(); pointers!.Reset(); notes.Clear(); hud.HideResult();
            ClearPause();
            troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); room.Present(0);
            hudRoot.gameObject.SetActive(false); nightDetails.Hide(); title.Show(false); episode.Show(true);
            episode.SetHowToOpen(flow.HowToOpen);
            if (flow.HowToOpen) howTo.Show();
        }
        private void OpenNightDetails(NightDefinition night)
        {
            // Only the first night is bound to the scene's current music and chart.
            if (night.Id != RhythmUnityConfig.FirstNightId || !flow.SelectNight(night)) return;
            audioPlayer.PlayTitleMusic();
            episode.Show(false); nightDetails.Show(night);
        }
        private void OpenHowTo()
        {
            flow.OpenHowTo();
            if (!flow.HowToOpen) return;
            episode.SetHowToOpen(true); nightDetails.SetHowToOpen(true); howTo.Show();
        }
        private void CloseHowTo()
        {
            if (!flow.HowToOpen) return;
            flow.CloseHowTo(); howTo.Hide(); episode.SetHowToOpen(false); nightDetails.SetHowToOpen(false);
            PlayerPrefs.SetInt(RhythmUnityConfig.HowToSeenKey,1); PlayerPrefs.Save();
        }
        private void Retry()
        {
            if (!flow.StartSong()) return;
            ended = true; audioPlayer.Stop(); ClearPause();
            audioPlayer.StopTitleMusic();
            episode.Show(false); nightDetails.Hide(); howTo.Hide();
            calibration.Hide(); calibrating = false;
            ended = false; pointers!.Reset(); notes.Clear(); hud.HideResult();
            title.Show(false); hudRoot.gameObject.SetActive(true);
            troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); room.Present(0);
            session = new RhythmSession(chart,RhythmUnityConfig.Seed,flow.SelectedNight!.ChargeCombo);
            double latency = AudioOutputLatency.Measure();
            clock.Begin(audioPlayer.Play(),offset,latency);
            if (clock.IsPaused) audioPlayer.SetPaused(true);
            hud.Present(session);
        }
        private void ShowTitle()
        {
            if (flow.HowToOpen) return;
            flow.ShowTitle(); episode.Show(false); nightDetails.Hide(); howTo.Hide();
            calibrating = calibrationRunning = false; calibration.Hide();
            ended = true; audioPlayer.Stop(); pointers!.Reset(); notes.Clear(); hud.HideResult();
            ClearPause();
            troubles.Clear(); flashes.Clear(); feverView.Clear(); finale.Clear(); room.Present(0);
            hudRoot.gameObject.SetActive(false); title.Show(true);
            audioPlayer.PlayTitleMusic();
        }
        private void Update()
        {
            if (ui == null) return;
            room.Fit(space); title.Fit(space); episode.Fit(space); nightDetails.Fit(space); howTo.Fit(space); RhythmScreenSpace.FitCamera(stageCamera);
            pauseView.Fit(space); hud.Fit(space);
            episode.Present();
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
            troubles.Present(session,chart,time); flashes.Present(session.WorldTime(time)); feverView.Present(session,time);
            finale.Present(session,time,space);
            room.Present(feverView.FrozenAmount); notes.Present(session,time); hud.Present(session,BeatMath.SecondsToBeat(chart,time),time); audioPlayer.Present(session,chart,time);
            if (!session.Finished && !session.Failed) return;
            ended = true; pointers.Reset(); audioPlayer.Stop(); notes.Clear();
            ClearPause();
            feverView.Clear(); finale.Clear(); room.Present(0); flashes.Clear();
            flow.FinishSong();
            var earned = RhythmAchievements.Evaluate(session);
            var recorded = NightAchievementStore.Record(flow.SelectedNight!.Id,earned);
            hud.ShowResult(session,offset,ChangeOffset,Retry,OpenEpisode,recorded.NewlyEarned);
        }
        private void BeginCalibration()
        {
            audioPlayer.StopTitleMusic();
            ended = true; calibrating = calibrationRunning = true;
            title.Show(false); hudRoot.gameObject.SetActive(false); hud.HideResult();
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
            PlayerPrefs.SetInt(RhythmUnityConfig.CalibrationKey,offset); PlayerPrefs.Save(); hud.SetOffset(offset);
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
                if (!value) BeginCalibration();
                return;
            }
            if (ended) return;
            audioPlayer.SetPaused(value);
            if (!value) pointers?.Resume();
        }
        private void OnDestroy()
        {
            if (clock != null)
            { clock.PauseChanged -= PauseChanged; clock.ApplicationInterrupted -= ApplicationInterrupted; }
            pointers?.Dispose(); feverView?.Dispose(); ui?.Dispose();
        }
    }
}
