#nullable enable
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Sakuya.Unity.Rhythm
{
    // Only input changes the ring; it never reveals the metronome's phase.
    internal sealed class CalibrationView
    {
        private readonly RectTransform root;
        private readonly RhythmText text;
        private readonly TextMeshProUGUI prompt;
        private readonly UnityEngine.UI.Button retry, back;
        private readonly CalibrationRing ring;
        private double flashUntil;
        public CalibrationView(Transform parent, RhythmUiFactory ui, RhythmText text, Action again, Action leave)
        {
            this.text = text;
            root = RhythmVisualUi.Layer(parent,"Calibration");
            var dim = ui.Image(root,"Dim",new Rect(Vector2.zero,RhythmUnityConfig.ScreenSize),RhythmUnityConfig.Dim); dim.raycastTarget = true;
            var panel = ui.Panel(root,"Panel",RhythmUnityConfig.CalibrationPanel);
            ui.Text(panel,"Title",RhythmUnityConfig.CalibrationHeading,text.Get("calibrationTitle"),RhythmUnityConfig.HeadingSize);
            prompt = ui.Text(panel,"Prompt",RhythmUnityConfig.CalibrationPrompt,"",RhythmUnityConfig.ValueSize);
            ring = RhythmUiFactory.Rect(panel,"Ring",RhythmUnityConfig.CalibrationRing).gameObject.AddComponent<CalibrationRing>();
            ring.raycastTarget = false;
            retry = ui.Button(panel,"Retry",RhythmUnityConfig.CalibrationRetry,text.Get("retry"),again,MenuSound.None);
            back = ui.Button(panel,"Back",RhythmUnityConfig.CalibrationBack,text.Get("calibrationBack"),leave,MenuSound.None);
            Hide();
        }
        public void Begin()
        {
            root.gameObject.SetActive(true); root.SetAsLastSibling(); flashUntil = double.NegativeInfinity;
            retry.transform.parent.gameObject.SetActive(false); back.transform.parent.gameObject.SetActive(true);
            ring.gameObject.SetActive(true); Present(double.NegativeInfinity,Sakuya.Rhythm.CalibrationMath.Estimate(Array.Empty<double>()));
        }
        public void Flash(double now) { flashUntil = now + RhythmUnityConfig.CalibrationFlashSeconds; }
        public bool IsBackInput(double x, double y)
        {
            Rect bounds = RhythmUnityConfig.CalibrationBack;
            bounds.position += RhythmUnityConfig.CalibrationPanel.position;
            return bounds.Contains(new Vector2((float)x,(float)y));
        }
        public void Present(double time, Sakuya.Rhythm.CalibrationResult result)
        {
            prompt.text = result.IsWaitingForFirstTap ? text.Get("calibrationReady") :
                string.Format(text.Get("calibrationTap"),result.RemainingTaps);
            ring.color = time < flashUntil ? RhythmUnityConfig.Gold : RhythmUnityConfig.Ink;
        }
        public void Result(Sakuya.Rhythm.CalibrationResult result)
        {
            ring.gameObject.SetActive(false);
            prompt.text = string.Format(text.Get("calibrationSuccess"),result.OffsetMs);
            retry.transform.parent.gameObject.SetActive(true); back.transform.parent.gameObject.SetActive(true);
        }
        public void Hide() => root.gameObject.SetActive(false);
    }

}
