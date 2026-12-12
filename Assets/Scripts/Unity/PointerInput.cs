#nullable enable
using Sakuya.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace Sakuya.Unity
{
    // EnhancedTouch は同じ描画フレーム内の down/move/up も順に届ける。
    public sealed class PointerInput : System.IDisposable
    {
        private readonly ViewSpace space;
        private readonly GestureRecognizer gestures;
        private Finger? finger;
        private bool mouseDown;
        private readonly InputAction mouseButton = new InputAction(type: InputActionType.Button, binding: "<Mouse>/leftButton");
        private readonly InputAction mousePosition = new InputAction(type: InputActionType.PassThrough, binding: "<Mouse>/position");
        public bool Suspended { get; set; }
        public PointerInput(ViewSpace space, GestureRecognizer gestures)
        {
            this.space = space; this.gestures = gestures;
            EnhancedTouchSupport.Enable();
            Touch.onFingerDown += Down; Touch.onFingerMove += Move; Touch.onFingerUp += Up;
            mouseButton.started += MouseDown; mouseButton.canceled += MouseUp; mousePosition.performed += MouseMove;
            mouseButton.Enable(); mousePosition.Enable();
        }
        private PointerSample Sample(Vector2 position, int id)
        {
            Point point = space.ScreenToVirtual(position) ?? default;
            return new PointerSample(Time.realtimeSinceStartupAsDouble, point.X, point.Y, id);
        }
        private void Down(Finger value)
        {
            if (Suspended || finger != null || mouseDown || !space.Contains(value.currentTouch.screenPosition)) return;
            finger = value; gestures.Press(Sample(value.currentTouch.screenPosition, value.index));
        }
        private void Move(Finger value)
        { if (finger == value) gestures.Move(Sample(value.currentTouch.screenPosition, value.index)); }
        private void Up(Finger value)
        {
            if (finger != value) return;
            if (value.currentTouch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) gestures.Cancel(value.index);
            else gestures.Release(Sample(value.currentTouch.screenPosition, value.index));
            finger = null;
        }
        private void MouseDown(InputAction.CallbackContext context)
        {
            if (Suspended || finger != null || mouseDown || Mouse.current == null) return;
            Vector2 p = Mouse.current.position.ReadValue();
            if (!space.Contains(p)) return;
            mouseDown = true; gestures.Press(Sample(p, Config.One));
        }
        private void MouseMove(InputAction.CallbackContext context)
        { if (mouseDown) gestures.Move(Sample(context.ReadValue<Vector2>(), Config.One)); }
        private void MouseUp(InputAction.CallbackContext context)
        {
            if (!mouseDown) return;
            if (Mouse.current != null) gestures.Release(Sample(Mouse.current.position.ReadValue(), Config.One));
            else gestures.Cancel(Config.One);
            mouseDown = false;
        }
        public void Reset() { finger = null; mouseDown = false; gestures.Reset(); }
        public void Dispose()
        {
            Reset(); Touch.onFingerDown -= Down; Touch.onFingerMove -= Move; Touch.onFingerUp -= Up;
            mouseButton.Dispose(); mousePosition.Dispose(); EnhancedTouchSupport.Disable();
        }
    }
}
