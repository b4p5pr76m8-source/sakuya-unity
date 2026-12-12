#nullable enable
using Sakuya.Game;
using Sakuya.Presentation;
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class TimeStopFx : System.IDisposable
    {
        public static TimeStopFx? Active { get; private set; }
        public Camera CompositeCamera { get; }
        public bool Visible => radius > 0 || stopped;
        public float FrameOpacity { get; private set; }
        private readonly FrozenDust dust;
        private bool stopped;
        private float radius, fromRadius, targetRadius, transitionTime = TimeStopSettings.RippleSeconds;
        private float frameFade, frameFrom, frameTarget, frameTime = TimeStopSettings.FrameFadeSeconds, lastGauge;
        private readonly float maximumRadius;
        private readonly Vector2 center = new Vector2((float)(Config.Layout.Clock.X / Config.VirtualWidth),
            (float)(1 - Config.Layout.Clock.Y / Config.VirtualHeight));
        private float Aspect => (float)(Config.VirtualWidth / Config.VirtualHeight);
        public TimeStopFx(Transform parent, RoomCameraRig rig, ViewSpace space, Shader dustShader)
        {
            CompositeCamera = rig.OverlayCamera;
            maximumRadius = new Vector2(Aspect, 1).magnitude + TimeStopSettings.RippleWidth;
            dust = new FrozenDust(parent, space, dustShader);
            Active = this;
        }
        public void Observe(GameState state)
        {
            bool next = state.Screen == Sakuya.Game.Screen.Play && state.Mode == TimeMode.Stopped;
            if (next == stopped) return;
            stopped = next; fromRadius = radius; targetRadius = next ? maximumRadius : 0; transitionTime = 0;
            frameFrom = frameFade; frameTarget = next ? 1 : 0; frameTime = 0;
        }
        public void Render(GameState state, float dt, double now)
        {
            Observe(state);
            Shader.SetGlobalFloat("_WorldStopped",stopped?1:0);
            transitionTime = stopped
                ? (float)Acting.StopRippleProgress(state,TimeStopSettings.RippleSeconds)*TimeStopSettings.RippleSeconds
                : Mathf.Min(TimeStopSettings.RippleSeconds, transitionTime + dt);
            radius = Mathf.Lerp(fromRadius, targetRadius, transitionTime / TimeStopSettings.RippleSeconds);
            frameTime = Mathf.Min(TimeStopSettings.FrameFadeSeconds, frameTime + dt);
            frameFade = Mathf.Lerp(frameFrom, frameTarget, frameTime / TimeStopSettings.FrameFadeSeconds);
            if (stopped) lastGauge = Mathf.Clamp01((float)(state.Gauge / Config.GaugeMax));
            FrameOpacity = frameFade * lastGauge * TimeStopSettings.FrameAlpha;
            float pulse = Mathf.Lerp(TimeStopSettings.OutlineMinAlpha, TimeStopSettings.OutlineMaxAlpha,
                (1 + Mathf.Sin((float)(now * System.Math.PI * 2 / TimeStopSettings.OutlinePeriod))) / 2);
            Shader.SetGlobalFloat("_StopOutlineAlpha", stopped ? pulse : 0);
            Shader.SetGlobalFloat("_StopOutlinePixels", TimeStopSettings.OutlinePixels);
            dust.Render(stopped, center, radius, Aspect);
        }
        public void SetMaterial(Material material)
        {
            material.SetVector("_StopCircle", new Vector4(center.x, center.y, radius, TimeStopSettings.RippleWidth));
            material.SetColor("_StopColor", TimeStopSettings.Silver);
            material.SetVector("_StopSilver",new Vector4(TimeStopSettings.SilverHighlightLow,TimeStopSettings.SilverHighlightHigh,TimeStopSettings.SilverHighlightMix,0));
            material.SetVector("_StopParams", new Vector4(TimeStopSettings.Exposure, TimeStopSettings.Lift,
                TimeStopSettings.Distortion, TimeStopSettings.RimBrightness));
            material.SetVector("_StopEdge", new Vector4(TimeStopSettings.RimWidth,
                radius > 0 && transitionTime < TimeStopSettings.RippleSeconds ? 1 : 0, Aspect, 0));
        }
        public void Dispose()
        {
            dust.Dispose();
            if (Active == this) { Shader.SetGlobalFloat("_WorldStopped",0); Active = null; Shader.SetGlobalFloat("_StopOutlineAlpha", 0); }
        }
    }
}
