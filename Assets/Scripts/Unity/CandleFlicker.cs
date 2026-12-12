#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class CandleFlicker : MonoBehaviour, ITimeScaled
    {
        [SerializeField] private Light candle = null!;
        [SerializeField] private Transform[] flames = System.Array.Empty<Transform>();
        [SerializeField] private float phase;
        private Vector3 origin;
        private Vector3[] flameOrigins = System.Array.Empty<Vector3>();
        private Renderer[] flameRenderers = System.Array.Empty<Renderer>();
        private MaterialPropertyBlock[] originalBlocks = System.Array.Empty<MaterialPropertyBlock>();
        private MaterialPropertyBlock frozenBlock = null!;
        private float elapsed, intensity, frozenIntensity;
        private Color originalLightColor;
        private bool stopped;
        public Light Candle => candle;
        public void Configure(Light value, Transform[] visibleFlames, float offset)
        { candle = value; flames = visibleFlames; phase = offset; }
        private void Awake()
        {
            frozenBlock = new MaterialPropertyBlock();
            origin = candle.transform.localPosition; intensity = candle.intensity;
            originalLightColor = candle.color;
            flameOrigins = new Vector3[flames.Length];
            flameRenderers = new Renderer[flames.Length];
            originalBlocks = new MaterialPropertyBlock[flames.Length];
            for (int i = 0; i < flames.Length; i++)
            {
                flameOrigins[i] = flames[i].localPosition;
                flameRenderers[i] = flames[i].GetComponent<Renderer>();
                originalBlocks[i] = new MaterialPropertyBlock();
                flameRenderers[i].GetPropertyBlock(originalBlocks[i]);
            }
        }
        public void SetStopped(bool value)
        {
            if (stopped == value) return;
            stopped = value;
            if (value)
            {
                frozenIntensity = candle.intensity;
                candle.color = TimeStopSettings.FrozenFlame;
                candle.intensity = frozenIntensity * TimeStopSettings.FrozenIntensity;
            }
            else { candle.color = originalLightColor; candle.intensity = frozenIntensity; }
            for (int i = 0; i < flameRenderers.Length; i++)
            {
                if (value)
                {
                    flameRenderers[i].GetPropertyBlock(originalBlocks[i]);
                    flameRenderers[i].GetPropertyBlock(frozenBlock);
                    frozenBlock.SetColor("_BaseColor", TimeStopSettings.FrozenFlame);
                    frozenBlock.SetColor("_EmissionColor", TimeStopSettings.FrozenFlame * TimeStopSettings.FrozenEmission);
                    flameRenderers[i].SetPropertyBlock(frozenBlock);
                }
                else flameRenderers[i].SetPropertyBlock(originalBlocks[i]);
            }
        }
        public void Advance(float realDeltaTime, float timeScale)
        {
            if (stopped || timeScale <= 0 || realDeltaTime <= 0) return;
            elapsed += realDeltaTime * timeScale;
            float t = elapsed * RoomSettings.FlickerSpeed + phase;
            float wave = Mathf.Sin(t) * Mathf.Cos(t * .5f);
            candle.intensity = intensity * (1 + wave * RoomSettings.FlickerAmount);
            Vector3 shift = new Vector3(Mathf.Sin(t), Mathf.Cos(t), 0) * RoomSettings.FlickerMotion;
            candle.transform.localPosition = origin + shift;
            for (int i = 0; i < flames.Length; i++) flames[i].localPosition = flameOrigins[i] + shift;
        }
        private void OnDisable() { if (stopped) SetStopped(false); }
    }
}
