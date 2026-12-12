#nullable enable
using System;
using Sakuya.Game;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Sakuya.Unity
{
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private RoomCameraRig cameraRig = null!;
        [SerializeField] private Shader illustrationShader = null!;
        [SerializeField] private Texture2D[] textures = Array.Empty<Texture2D>();
        private readonly GestureRecognizer gestures = new GestureRecognizer();
        private PointerInput? pointer;
        private RoomView? room;
        private double accumulator;
        private bool paused, unfocused, skipFrame = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int debugTapCount;
#endif
        public GameState State { get; private set; } = null!;
        public ViewSpace? Space { get; private set; }
        public void Configure(RoomCameraRig rig, Shader shader, Texture2D[] art)
        { cameraRig = rig; illustrationShader = shader; textures = art; }
        private void Awake()
        {
            Application.targetFrameRate = UnityConfig.TargetFrameRate;
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            State = GameState.CreateState(unchecked((uint)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            Space = new ViewSpace(cameraRig.RoomCamera);
            pointer = new PointerInput(Space, gestures);
            room = new RoomView(transform, Space, illustrationShader, textures);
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
                State = Screens.UpdateScreens(State,input,Config.FixedStep,now);
                room!.Observe(previous,State,Config.FixedStep);
                if (previous.Screen != State.Screen || (previous.Mode == TimeMode.Stopped && previous.StopElapsed < Config.CutinTime && State.StopElapsed >= Config.CutinTime))
                    ResetPointer();
                accumulator -= Config.FixedStep; steps++;
            }
            if (steps == Config.MaxStepsPerFrame) accumulator = Config.Zero;
            room!.Render(State);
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
            accumulator = Config.Zero; skipFrame = true; ResetPointer();
            if (pointer != null) pointer.Suspended = paused || unfocused;
            if (State != null) { State = State.Clone(); State.Wind = null; State.WindPressMode = null; }
        }
        private void OnApplicationPause(bool value) { paused = value; VisibilityChanged(); }
        private void OnApplicationFocus(bool value) { unfocused = !value; VisibilityChanged(); }
        private void OnDisable() { if (pointer != null) { pointer.Suspended = true; VisibilityChanged(); pointer.Suspended = true; } }
        private void OnEnable() { if (pointer != null) { VisibilityChanged(); pointer.Suspended = paused || unfocused; } }
        private void OnDestroy() { pointer?.Dispose(); room?.Dispose(); }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void OnGUI()
        {
            if (State == null || Space == null) return;
            Matrix4x4 old = GUI.matrix;
            Rect r = Space.Camera.pixelRect;
            GUI.matrix = Matrix4x4.TRS(new Vector3(r.x,UnityEngine.Screen.height-r.yMax,Config.Zero),Quaternion.identity,
                new Vector3(r.width/(float)Config.VirtualWidth,r.height/(float)Config.VirtualHeight,Config.One));
            var style = new GUIStyle(GUI.skin.label) { fontSize = UnityConfig.DebugFontSize };
            GUI.Label(new Rect(UnityConfig.DebugLeft,UnityConfig.DebugTop,UnityConfig.DebugWidth,UnityConfig.DebugHeight),
                $"{State.Screen}  time {State.WorldTime:F2}  score {State.Score:F0}\nmood {State.Mood:F0}  gauge {State.Gauge:F1}  {State.Mode}",style);
            // 表示のみ。OnGUI は入力を処理せず、Config の実際のボタン判定へ渡す。
            if (State.Screen == Sakuya.Game.Screen.Title)
                GUI.Box(RoomView.Rect(Config.ScreenButtons.Start.X,Config.ScreenButtons.Start.Y,Config.ScreenButtons.Start.Width,Config.ScreenButtons.Start.Height),"START");
            if (State.Screen == Sakuya.Game.Screen.Result)
            {
                GUI.Box(RoomView.Rect(Config.ScreenButtons.Retry.X,Config.ScreenButtons.Retry.Y,Config.ScreenButtons.Retry.Width,Config.ScreenButtons.Retry.Height),"RETRY");
                GUI.Box(RoomView.Rect(Config.ScreenButtons.Title.X,Config.ScreenButtons.Title.Y,Config.ScreenButtons.Title.Width,Config.ScreenButtons.Title.Height),"TITLE");
            }
            GUI.matrix = old;
        }
#endif
    }
}
