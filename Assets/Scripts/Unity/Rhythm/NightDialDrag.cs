#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;
namespace Sakuya.Unity.Rhythm
{
    // Sits on the parent of the night cards, so a slide that starts on a card bubbles here and
    // the event system cancels that card's tap. Only the first finger moves the needle.
    public sealed class NightDialDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action<double>? Moved;
        internal Action? Released;
        private int pointer;
        private bool active;
        internal void Cancel() => active=false;
        private void Move(PointerEventData data)
        {
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,data.position,data.pressEventCamera,out var local)) Moved?.Invoke(-local.y);
        }
        public void OnBeginDrag(PointerEventData data)
        {
            if(active) return;
            active=true; pointer=data.pointerId; Move(data);
        }
        public void OnDrag(PointerEventData data) { if(active && data.pointerId==pointer) Move(data); }
        public void OnEndDrag(PointerEventData data)
        {
            if(!active || data.pointerId!=pointer) return;
            active=false; Released?.Invoke();
        }
    }
}
