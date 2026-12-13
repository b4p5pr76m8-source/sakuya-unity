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
        [SerializeField] private Sprite background = null!;
        [SerializeField] private TMP_FontAsset font = null!;
        private ChartData chart = null!;
        private RhythmSession session = null!;
        private SongClock clock = null!;
        private RhythmAudio audioPlayer = null!;
        private RhythmUiFactory? ui;
        private PointerSource? pointers;
        private RhythmScreenSpace space = null!;
        private RawImage backdrop = null!;
        private NoteView notes = null!;
        private RhythmHud hud = null!;
        private int offset;
        private bool ended;
        public void Configure(Camera camera, AudioClip music, TextAsset chart, TextAsset text, Sprite background, TMP_FontAsset font)
        { stageCamera = camera; this.music = music; chartJson = chart; textJson = text; this.background = background; this.font = font; }
        private void Start()
        {
            if (stageCamera == null || music == null || chartJson == null || textJson == null || background == null || font == null)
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
            var bg = new GameObject("HallBackground",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            bg.transform.SetParent(canvas.transform,false); bg.texture = background.texture; backdrop = bg; bg.raycastTarget = false;
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;
            var root = RhythmScreenSpace.CreateRoot(canvas.transform);
            var noteRect = RhythmUiFactory.Rect(root,"Notes",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize));
            noteRect.gameObject.AddComponent<CanvasRenderer>();
            notes = noteRect.gameObject.AddComponent<NoteView>(); notes.Initialize(ui,text);
            hud = gameObject.AddComponent<RhythmHud>(); hud.Initialize(root,ui,text);
            Canvas.ForceUpdateCanvases();
            space = new RhythmScreenSpace(root); space.FitBackground(backdrop);
            pointers = new PointerSource(space,clock);
            clock.PauseChanged += PauseChanged;
            Retry();
        }
        private void Retry()
        {
            ended = false; pointers!.Reset(); notes.Clear(); hud.HideResult();
            session = new RhythmSession(chart,RhythmUnityConfig.Seed);
            clock.Begin(audioPlayer.Play(),offset);
            if (clock.IsPaused) audioPlayer.SetPaused(true);
            hud.Present(session);
        }
        private void Update()
        {
            if (session == null) return;
            space.FitBackground(backdrop); RhythmScreenSpace.FitCamera(stageCamera);
            if (ended || clock.IsPaused) return;
            double time = clock.Sample();
            session.Step(time,pointers!.Take());
            foreach (var e in session.TakeEvents())
            { notes.Judge(e,time); if (e.Result != Judgement.Miss) audioPlayer.Tap(); }
            notes.Present(session,time); hud.Present(session); audioPlayer.Present(session,chart,time);
            if (!session.Finished && !session.Failed) return;
            ended = true; pointers.Reset(); audioPlayer.Stop(); notes.Clear();
            hud.ShowResult(session,offset,ChangeOffset,Retry);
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
            pointers?.Dispose(); ui?.Dispose();
        }
    }
}
