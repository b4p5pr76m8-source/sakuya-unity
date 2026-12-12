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
        private float elapsed, intensity;
        public Light Candle => candle;
        public void Configure(Light value, Transform[] visibleFlames, float offset)
        { candle = value; flames = visibleFlames; phase = offset; }
        private void Awake()
        {
            origin = candle.transform.localPosition; intensity = candle.intensity;
            flameOrigins = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) flameOrigins[i] = flames[i].localPosition;
        }
        public void Advance(float realDeltaTime, float timeScale)
        {
            if (timeScale <= 0 || realDeltaTime <= 0) return;
            elapsed += realDeltaTime * timeScale;
            float t = elapsed * RoomSettings.FlickerSpeed + phase;
            float wave = Mathf.Sin(t) * Mathf.Cos(t * .5f);
            candle.intensity = intensity * (1 + wave * RoomSettings.FlickerAmount);
            Vector3 shift = new Vector3(Mathf.Sin(t), Mathf.Cos(t), 0) * RoomSettings.FlickerMotion;
            candle.transform.localPosition = origin + shift;
            for (int i = 0; i < flames.Length; i++) flames[i].localPosition = flameOrigins[i] + shift;
        }
    }
}
