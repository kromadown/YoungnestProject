using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniGames
{
    [RequireComponent(typeof(RectTransform))]
    public class DraggablePaper : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private bool isInvoice;
        [SerializeField] private Outline highlight;

        private RectTransform _rect;
        private RectTransform _area;
        private Canvas _canvas;
        private Vector2 _dragStart;
        private bool _locked;

        public event Action<DraggablePaper, PointerEventData> Dropped;

        public bool IsInvoice => isInvoice;
        public bool Locked
        {
            get => _locked;
            set
            {
                _locked = value;
                if (_locked) SetHighlight(false);
            }
        }
        public RectTransform Rect => _rect;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _area = _rect.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            _canvas = canvas != null ? canvas.rootCanvas : null;
            SetHighlight(false);
        }

        private void OnDisable()
        {
            SetHighlight(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Locked) return;

            _rect.SetAsLastSibling();
            SetHighlight(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            SetHighlight(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Locked) return;

            _dragStart = _rect.anchoredPosition;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Locked) return;

            float scale = _canvas != null ? _canvas.scaleFactor : 1f;
            _rect.anchoredPosition += eventData.delta / scale;
            ClampToArea();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (Locked) return;

            Dropped?.Invoke(this, eventData);
        }

        public void ReturnToDragStart()
        {
            _rect.anchoredPosition = _dragStart;
        }

        private void SetHighlight(bool on)
        {
            if (highlight != null) highlight.enabled = on;
        }

        private void ClampToArea()
        {
            if (_area == null) return;

            var half = _area.rect.size * 0.5f;
            var position = _rect.anchoredPosition;
            position.x = Mathf.Clamp(position.x, -half.x, half.x);
            position.y = Mathf.Clamp(position.y, -half.y, half.y);
            _rect.anchoredPosition = position;
        }
    }
}
