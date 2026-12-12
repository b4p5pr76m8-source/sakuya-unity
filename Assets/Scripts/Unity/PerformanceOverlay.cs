#nullable enable
using System;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace Sakuya.Unity
{
    // One completed real-time window; no per-step strings or allocations.
    internal sealed class PerformanceOverlay
    {
        public static bool ShouldCreate => Application.isEditor
            ? UnityConfig.ShowPerformanceInEditor : UnityEngine.Debug.isDebugBuild;

        private readonly TextMeshProUGUI label;
        private double lastFrame, elapsed, longestFrame, logicTotal, logicMax;
        private int frames;
        private long frameLogicTicks;

        public PerformanceOverlay(UiFactory ui, Transform parent)
        {
            var bounds = UnityConfig.PerformanceRect;
            var root = ui.Group(parent, "Performance", bounds);
            ui.Image(root, "Backing", new Rect(Vector2.zero, bounds.size), color: UnityConfig.PerformanceBackground);
            label = ui.Text(root, "Timings", "FPS / Step: collecting...", 0, 0,
                UnityConfig.PerformanceFontSize, width: bounds.width, align: TextAlignmentOptions.TopLeft);
            UiFactory.Place(label.rectTransform, new Rect(Vector2.zero, bounds.size));
            Reset();
        }

        public void AddStepTicks(long ticks) { frameLogicTicks += ticks; }

        public void Reset()
        {
            lastFrame = double.NaN;
            elapsed = longestFrame = logicTotal = logicMax = 0;
            frames = 0; frameLogicTicks = 0;
        }

        public void EndFrame(double now)
        {
            double delta = now - lastFrame;
            lastFrame = now;
            double logic = frameLogicTicks * UnityConfig.MillisecondsPerSecond / Stopwatch.Frequency;
            frameLogicTicks = 0;
            if (double.IsNaN(delta) || delta <= 0) return;
            elapsed += delta; frames++;
            longestFrame = Math.Max(longestFrame, delta);
            logicTotal += logic; logicMax = Math.Max(logicMax, logic);
            if (elapsed < UnityConfig.PerformanceWindowSeconds) return;
            label.text = string.Format(CultureInfo.InvariantCulture,
                "FPS avg {0:F1} min {1:F1}\nStep ms/frame avg {2:F2} max {3:F2}",
                frames / elapsed, 1 / longestFrame, logicTotal / frames, logicMax);
            elapsed = longestFrame = logicTotal = logicMax = 0;
            frames = 0;
        }
    }
}
