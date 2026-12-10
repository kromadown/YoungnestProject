using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MainMenu
{
    // Reports a sideways finger (or mouse) drag on this object, e.g. to swipe between chapter cards.
    // Distances are in screen pixels; the listener converts them to canvas units.
    public class SwipeArea : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public event Action<float> Dragged;
        public event Action<float> Released;

        private float _startX;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _startX = eventData.position.x;
        }

        public void OnDrag(PointerEventData eventData)
        {
            Dragged?.Invoke(eventData.position.x - _startX);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Released?.Invoke(eventData.position.x - _startX);
        }
    }
}
