#nullable enable
using System;
using System.Collections.Generic;
using Sakuya.Rhythm;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace Sakuya.Unity.Rhythm
{
    public sealed class PointerSource : IDisposable
    {
        private readonly bool previousEventMerging;
        private readonly RhythmScreenSpace space;
        private readonly SongClock clock;
        private readonly Func<float,float,bool>? blocksInput;
        private readonly List<PointerEvent> pending = new List<PointerEvent>();
        private readonly Dictionary<int,Vector2> held = new Dictionary<int,Vector2>();
        private readonly InputAction mouse = new InputAction(type:InputActionType.Button,binding:"<Mouse>/leftButton");
        private readonly InputAction mousePosition = new InputAction(type:InputActionType.PassThrough,binding:"<Mouse>/position");
        private readonly InputAction z = new InputAction(type:InputActionType.Button,binding:"<Keyboard>/z");
        private readonly InputAction x = new InputAction(type:InputActionType.Button,binding:"<Keyboard>/x");
        public PointerSource(RhythmScreenSpace space, SongClock clock, Func<float,float,bool>? blocksInput = null)
        {
            this.space = space; this.clock = clock; this.blocksInput = blocksInput;
            // Otherwise Unity can merge multiple mouse/touch moves before callbacks see them.
            previousEventMerging = InputSystem.settings.disableRedundantEventsMerging;
            InputSystem.settings.disableRedundantEventsMerging = true;
            Bind(mouse,RhythmUnityConfig.MouseId); Bind(z,RhythmUnityConfig.ZId); Bind(x,RhythmUnityConfig.XId);
            mousePosition.performed += c =>
            {
                var position=c.ReadValue<Vector2>();
                foreach(int id in new[] { RhythmUnityConfig.MouseId,RhythmUnityConfig.ZId,RhythmUnityConfig.XId })
                    if(held.TryGetValue(id,out var previous) && previous != position) Add(id,PointerPhase.Move,position,c.time);
            };
            mousePosition.Enable();
            EnhancedTouchSupport.Enable(); Touch.onFingerDown += Down; Touch.onFingerUp += Up; Touch.onFingerMove += Move;
        }
        private void Bind(InputAction action, int id)
        {
            action.started += c => MouseEvent(c,id,PointerPhase.Down);
            action.canceled += c => MouseEvent(c,id,PointerPhase.Up); action.Enable();
        }
        private void MouseEvent(InputAction.CallbackContext context, int id, PointerPhase phase)
        { if (Mouse.current != null) Add(id,phase,Mouse.current.position.ReadValue(),context.time); }
        private void Down(Finger finger) => Add(finger.index,PointerPhase.Down,finger.currentTouch.screenPosition,finger.currentTouch.time);
        private void Move(Finger finger) => Add(finger.index,PointerPhase.Move,finger.currentTouch.screenPosition,finger.currentTouch.time);
        private void Up(Finger finger) => Add(finger.index,PointerPhase.Up,finger.currentTouch.screenPosition,finger.currentTouch.time);
        private void Add(int id, PointerPhase phase, Vector2 position, double eventTime)
        {
            if (clock.IsPaused) return;
            Vector2 logical = space.ToLogical(position);
            // Check the logical bounds directly: InputAction callbacks precede UI raycasts.
            if (phase == PointerPhase.Down && blocksInput != null && blocksInput(logical.x,logical.y)) return;
            if (phase == PointerPhase.Down) held[id] = position;
            else
            {
                if (!held.ContainsKey(id)) return;
                if (phase == PointerPhase.Up) held.Remove(id);
                else if (held[id] == position) return;
                else held[id] = position;
            }
            double now = clock.Sample();
            pending.Add(new PointerEvent(id,phase,logical.x,logical.y,
                SongTimeMath.InputTime(now,Time.realtimeSinceStartupAsDouble,eventTime)));
        }
        public IReadOnlyList<PointerEvent> Take()
        { var result = pending.ToArray(); pending.Clear(); return result; }
        public void Reset() { pending.Clear(); held.Clear(); }
        // OS focus loss may swallow releases. End those holds at the frozen song time on resume.
        public void Resume()
        {
            pending.Clear();
            foreach (var pair in held)
            {
                Vector2 p = space.ToLogical(pair.Value);
                pending.Add(new PointerEvent(pair.Key,PointerPhase.Up,p.x,p.y,clock.Current));
            }
            held.Clear();
        }
        public void Dispose()
        {
            Touch.onFingerDown -= Down; Touch.onFingerUp -= Up; Touch.onFingerMove -= Move;
            InputSystem.settings.disableRedundantEventsMerging = previousEventMerging;
            mousePosition.Dispose(); mouse.Dispose(); z.Dispose(); x.Dispose(); EnhancedTouchSupport.Disable(); Reset();
        }
    }
}
