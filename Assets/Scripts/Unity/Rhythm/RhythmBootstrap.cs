#nullable enable
using System;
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
        private bool ended = true;
        private TroubleView troubles = null!;
        private SakuyaFlashView flashes = null!;
        private FeverView feverView = null!;
        private TitleView title = null!;
        private RectTransform hudRoot = null!;
        public void Configure(Camera camera, AudioClip music, TextAsset chart, TextAsset text, TMP_FontAsset font, RhythmArt art)
        { stageCamera = camera; this.music = music; chartJson = chart; textJson = text; this.font = font; this.art = art; }
        private void Start()
        {
            if (stageCamera == null || music == null || chartJson == null || textJson == null || font == null || !art.IsComplete)
            { Debug.LogError("Rhythm scene references are missing. Run Tools/Sakuya/Setup Rhythm Scene."); enabled = false; return; }
            chart = JsonUtility.FromJson<ChartData>(chartJson.text);
            var errors = ChartValidator.Validate(chart);
            if (errors.Count != 0)
            { foreach (string error in errors) Debug.LogError(error); enabled = false; return; }
            clock = GetComponent<SongClock>(); audioPlayer = GetComponent<RhythmAudio>();
            audioPlayer.Initialize(music);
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
            feverView.PlaceOverlayBefore(noteRect);
            noteRect.gameObject.AddComponent<CanvasRenderer>();
            notes = noteRect.gameObject.AddComponent<NoteView>(); notes.Initialize(ui,text);
            hudRoot = RhythmVisualUi.Layer(root,"Hud");
            hud = gameObject.AddComponent<RhythmHud>(); hud.Initialize(hudRoot,ui,text);
            cutinRoot.SetAsLastSibling();
            title = new TitleView(root,ui,text,art,Retry);
            Canvas.ForceUpdateCanvases();
            space = new RhythmScreenSpace(root); room.Fit(space); title.Fit(space);
            pointers = new PointerSource(space,clock);
            clock.PauseChanged += PauseChanged;
            ShowTitle();
        }
        private void Retry()
        {
            ended = false; pointers!.Reset(); notes.Clear(); hud.HideResult();
            title.Show(false); hudRoot.gameObject.SetActive(true);
            troubles.Clear(); flashes.Clear(); feverView.Clear(); room.Present(0);
            session = new RhythmSession(chart,RhythmUnityConfig.Seed);
            clock.Begin(audioPlayer.Play(),offset);
            if (clock.IsPaused) audioPlayer.SetPaused(true);
            hud.Present(session);
        }
        private void ShowTitle()
        {
            ended = true; audioPlayer.Stop(); pointers!.Reset(); notes.Clear(); hud.HideResult();
            troubles.Clear(); flashes.Clear(); feverView.Clear(); room.Present(0);
            hudRoot.gameObject.SetActive(false); title.Show(true);
        }
        private void Update()
        {
            if (ui == null) return;
            room.Fit(space); title.Fit(space); RhythmScreenSpace.FitCamera(stageCamera);
            if (ended || clock.IsPaused) return;
            double time = clock.Sample();
            session.Step(time,pointers!.Take());
            foreach (var e in session.TakeEvents())
            {
                notes.Judge(e,time); troubles.Judge(session,chart,e,time); flashes.Judge(session,e,time);
                if (e.Result != Judgement.Miss) audioPlayer.Tap();
            }
            troubles.Present(session,chart,time); flashes.Present(session.WorldTime(time)); feverView.Present(session,time);
            room.Present(feverView.FrozenAmount); notes.Present(session,time); hud.Present(session,BeatMath.SecondsToBeat(chart,time),time); audioPlayer.Present(session,chart,time);
            if (!session.Finished && !session.Failed) return;
            ended = true; pointers.Reset(); audioPlayer.Stop(); notes.Clear();
            feverView.Clear(); room.Present(0); flashes.Clear();
            hud.ShowResult(session,offset,ChangeOffset,Retry,ShowTitle);
        }
        private void ChangeOffset(int delta)
        {
            offset = Mathf.Clamp(offset+delta,RhythmConfig.MinCalibrationMs,RhythmConfig.MaxCalibrationMs);
            PlayerPrefs.SetInt(RhythmUnityConfig.CalibrationKey,offset); PlayerPrefs.Save(); hud.SetOffset(offset);
        }
        private void PauseChanged(bool value)
        {
            if (ended) return;
            audioPlayer.SetPaused(value);
            if (!value) pointers?.Resume();
        }
        private void OnDestroy()
        {
            if (clock != null) clock.PauseChanged -= PauseChanged;
            pointers?.Dispose(); feverView?.Dispose(); ui?.Dispose();
        }
    }
}
