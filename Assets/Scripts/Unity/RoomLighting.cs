#nullable enable
using UnityEngine;
namespace Sakuya.Unity
{
    public sealed class RoomLighting : MonoBehaviour, ITimeScaled
    {
        private CandleFlicker[] candles = System.Array.Empty<CandleFlicker>();
        private readonly Vector4[] positions = new Vector4[RoomSettings.LightCount];
        private readonly Vector4[] colors = new Vector4[RoomSettings.LightCount];
        private void Awake() { candles = GetComponentsInChildren<CandleFlicker>(); Publish(); }
        public void Advance(float realDeltaTime, float timeScale)
        {
            foreach (var candle in candles) candle.Advance(realDeltaTime, timeScale);
            Publish();
        }
        public void SetStopped(bool stopped)
        {
            foreach (var candle in candles) candle.SetStopped(stopped);
            Publish();
        }
        private void Publish()
        {
            int count = Mathf.Min(candles.Length, RoomSettings.LightCount);
            for (int i = 0; i < count; i++)
            {
                Light light = candles[i].Candle;
                Vector3 p = light.transform.position;
                positions[i] = new Vector4(p.x,p.y,p.z,light.range);
                Color c = light.color.linear * light.intensity;
                colors[i] = new Vector4(c.r,c.g,c.b,0);
            }
            Shader.SetGlobalInt("_RoomLightCount", count);
            Shader.SetGlobalVectorArray("_RoomLightPositions", positions);
            Shader.SetGlobalVectorArray("_RoomLightColors", colors);
            Shader.SetGlobalFloat("_RoomLightStrength", RoomSettings.IllustrationLightStrength);
            Shader.SetGlobalFloat("_RoomLightCap", RoomSettings.IllustrationLightCap);
        }
        private void OnDisable() { Shader.SetGlobalInt("_RoomLightCount",0); }
    }
}
