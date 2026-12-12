#nullable enable
using System;
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
namespace Sakuya.Unity
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private RoomCameraRig cameraRig = null!;
        [SerializeField] private Shader illustrationShader = null!;
        [SerializeField] private Texture2D[] textures = Array.Empty<Texture2D>();
        [SerializeField] private TMP_FontAsset headingFont = null!;
        [SerializeField] private TMP_FontAsset bodyFont = null!;
        [SerializeField] private Shader dustShader = null!;
        [SerializeField] private AudioClip? stopTick;
        private SoundPlayer? sound;
        private TimeStopFx? timeStop;
        private GameUi? ui;
        private readonly GestureRecognizer gestures = new GestureRecognizer();
        private PointerInput? pointer;
        private RoomView? room;
        private readonly Effects effects=new Effects();
        private StrokeView? stroke;
        private DashView? dash;
        private FeedbackFx? feedback;
        private RoomLighting? roomLighting;
        private double accumulator;
        private bool paused, unfocused, skipFrame = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int debugTapCount;
#endif
        public GameState State { get; private set; } = null!;
        public ViewSpace? Space { get; private set; }
        public void Configure(RoomCameraRig rig, Shader shader, Texture2D[] art, TMP_FontAsset heading, TMP_FontAsset body)
        { cameraRig = rig; illustrationShader = shader; textures = art; headingFont = heading; bodyFont = body; }
        public void ConfigureAudio(AudioClip? clip) { stopTick=clip; }
        public void ConfigureTimeStop(Shader shader) { dustShader = shader; }
        private void Awake()
        {
            QualitySettings.vSyncCount = PlayerSettingsConfig.VSyncCount;
            Application.targetFrameRate = UnityConfig.TargetFrameRate;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            sound = new SoundPlayer(transform,stopTick);
            State = GameState.CreateState(unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            Space = new ViewSpace(cameraRig.RoomCamera);
            if (dustShader != null) timeStop = new TimeStopFx(transform, cameraRig, Space, dustShader);
            else Debug.LogError("Tools/Sakuya/Setup Scene を実行して時間停止の描画を設定してください。", this);
            roomLighting = FindAnyObjectByType<RoomLighting>();
            pointer = new PointerInput(Space, gestures);
            room = new RoomView(transform, Space, illustrationShader, textures, effects);
            stroke=new StrokeView(transform,Space,illustrationShader);
            dash=new DashView(transform,Space,illustrationShader,textures);
            feedback=new FeedbackFx(transform,Space,illustrationShader);
            if (headingFont == null || bodyFont == null)
                Debug.LogError("Tools/Sakuya/Setup Scene を実行して UI フォントを設定してください。", this);
            else ui = new GameUi(transform, cameraRig.OverlayCamera, textures, headingFont, bodyFont,effects);
            ui?.Render(State, Time.realtimeSinceStartupAsDouble);
        }
        private void Update()
        {
            cameraRig.Refresh();
            if (paused || unfocused) return;
            double now = Time.realtimeSinceStartupAsDouble;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (State.Screen == Sakuya.Game.Screen.Play && Keyboard.current != null)
            {
                if (Keyboard.current.dKey.wasPressedThisFrame) State = Dish.SpawnDish(State,Config.DebugDish.Count);
                if (Keyboard.current.sKey.wasPressedThisFrame) State = Sun.SpawnSun(State);
            }
#endif
            if (skipFrame) skipFrame = false; else accumulator += Time.unscaledDeltaTime;
            int steps = Config.Zero;
            while (accumulator >= Config.FixedStep && steps < Config.MaxStepsPerFrame)
            {
                GestureFrame input = gestures.Read(now);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (State.Screen == Sakuya.Game.Screen.Play)
                    foreach (Point tap in input.Taps)
                    {
                        if (tap.X >= Config.Zero && tap.Y >= Config.Zero && tap.X <= Config.DebugDish.Width && tap.Y <= Config.DebugDish.Height)
                        {
                            debugTapCount++;
                            if (debugTapCount == Config.DebugDish.Taps) { State = Dish.SpawnDish(State,Config.DebugDish.Count); debugTapCount = Config.Zero; }
                        }
                        else debugTapCount = Config.Zero;
                    }
#endif
                GameState previous = State;
                // Screens.UpdateScreens が Play のときだけ Simulation.Step を呼ぶ。
                if (ui?.Performance != null && State.Screen == Sakuya.Game.Screen.Play)
                {
                    // Same Play branch as Screens.UpdateScreens; measure only Simulation.Step.
                    long started = System.Diagnostics.Stopwatch.GetTimestamp();
                    State = Simulation.Step(State, input, Config.FixedStep);
                    ui.Performance.AddStepTicks(System.Diagnostics.Stopwatch.GetTimestamp() - started);
                    if (State.Screen == Sakuya.Game.Screen.Result)
                    {
                        State = State.Clone(); State.ResultShownAt = now;
                    }
                }
                else State = Screens.UpdateScreens(State,input,Config.FixedStep,now);
                timeStop?.Observe(State);
                sound?.Observe(previous,State,Config.FixedStep);
                effects.Observe(previous,State,input,Config.FixedStep);
                roomLighting?.Advance((float)Config.FixedStep, State.Screen == Sakuya.Game.Screen.Play ? (float)TimeControl.TimeScale(State.Mode) : 0);

                if (previous.Screen != State.Screen || (previous.Mode == TimeMode.Stopped && previous.StopElapsed < Config.CutinTime && State.StopElapsed >= Config.CutinTime))
                    ResetPointer();
                accumulator -= Config.FixedStep; steps++;
            }
            if (steps == Config.MaxStepsPerFrame) accumulator = Config.Zero;
            cameraRig.Render(State);
            timeStop?.Render(State, Time.unscaledDeltaTime, now);
            // 動きは停止直後から止め、色だけは帯が抜け始めてから凍らせる。
            roomLighting?.SetStopped(State.Screen == Sakuya.Game.Screen.Play && State.Mode == TimeMode.Stopped && State.StopElapsed >= Config.Cutin.ExitTime);
            room!.Render(State,now);
            feedback?.Render(State,effects,now);
            stroke?.Render(State,now);
            dash?.Render(State,effects);
            ui?.Render(State,now);
            sound?.Render(State,Time.unscaledDeltaTime);
            ui?.Performance?.EndFrame(now);
        }
        private void ResetPointer()
        {
            pointer?.Reset();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            debugTapCount = Config.Zero;
#endif
        }
        private void VisibilityChanged()
        {
            ui?.Performance?.Reset();
            sound?.Suspend(paused || unfocused || !isActiveAndEnabled);
            accumulator = Config.Zero; skipFrame = true; ResetPointer();
            if (pointer != null) pointer.Suspended = paused || unfocused;
            if (State != null) { State = State.Clone(); State.Wind = null; State.WindPressMode = null; }
        }
        private void OnApplicationPause(bool value) { paused = value; VisibilityChanged(); }
        private void OnApplicationFocus(bool value) { unfocused = !value; VisibilityChanged(); }
        private void OnDisable() { if (pointer != null) { pointer.Suspended = true; VisibilityChanged(); pointer.Suspended = true; } }
        private void OnEnable() { if (pointer != null) { VisibilityChanged(); pointer.Suspended = paused || unfocused; } }
        private void OnDestroy() { sound?.Dispose(); pointer?.Dispose(); room?.Dispose(); ui?.Dispose(); timeStop?.Dispose(); stroke?.Dispose(); dash?.Dispose(); feedback?.Dispose(); }
    }
}
