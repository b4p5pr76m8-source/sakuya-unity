#nullable enable
using Sakuya.Game;
using UnityEngine;
using UnityEngine.Rendering;
namespace Sakuya.Unity
{
    // 一度だけ粒を配置し、simulationSpeed=0 のまま描画する。乱数はゲーム状態に触れない固定配置。
    internal sealed class FrozenDust : System.IDisposable
    {
        private readonly GameObject root;
        private readonly Material material;
        private readonly ParticleSystem particles;
        public FrozenDust(Transform parent, ViewSpace space, Shader shader)
        {
            root = new GameObject("Frozen room dust"); root.transform.SetParent(parent, false);
            root.layer = 0;
            particles = root.AddComponent<ParticleSystem>(); particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main; main.playOnAwake = false; main.loop = false;
            main.maxParticles = TimeStopSettings.DustCount; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.simulationSpeed = 0; main.useUnscaledTime = true;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            particles.useAutoRandomSeed = false; particles.randomSeed = TimeStopSettings.DustSeed;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.sortingOrder = UnityConfig.IllustrationOrder(UnityConfig.WarningDepth, false);
            material = new Material(shader); renderer.sharedMaterial = material;
            // 低偏差の格子で再現可能な配置。SeededRandom/GameState の列を消費しない。
            var points = new ParticleSystem.Particle[TimeStopSettings.DustCount];
            for (int i = 0; i < points.Length; i++)
            {
                float x = Mathf.Repeat((i + (float)Config.Half) * TimeStopSettings.DustStepX, 1);
                float y = Mathf.Repeat((i + (float)Config.Half) * TimeStopSettings.DustStepY, 1);
                float z = Mathf.Repeat((i + (float)Config.Half) * TimeStopSettings.DustStepZ, 1);
                points[i] = new ParticleSystem.Particle {
                    position = space.ToWorld(x * Config.VirtualWidth, Mathf.Lerp(TimeStopSettings.DustTop,TimeStopSettings.DustBottom,y) * Config.VirtualHeight,
                        Mathf.Lerp(TimeStopSettings.DustNear, TimeStopSettings.DustFar, z)),
                    startSize = Mathf.Lerp(TimeStopSettings.DustMinSize, TimeStopSettings.DustMaxSize, z),
                    startColor = new Color(1, 1, 1, TimeStopSettings.DustAlpha),
                    startLifetime = TimeStopSettings.DustLifetime, remainingLifetime = TimeStopSettings.DustLifetime
                };
            }
            particles.SetParticles(points, points.Length); particles.Play(); particles.Pause(); root.SetActive(false);
        }
        public void Render(bool stopped, Vector2 center, float radius, float aspect)
        {
            root.SetActive(stopped);
            material.SetVector("_StopDustCircle", new Vector4(center.x, center.y, radius, aspect));
            material.SetColor("_DustColor", TimeStopSettings.Silver);
            material.SetVector("_Twinkle",new Vector4(TimeStopSettings.DustTwinkleHz,TimeStopSettings.DustTwinkleDepth,0,0));
        }
        public void Dispose() { Object.Destroy(root); Object.Destroy(material); }
    }
}
