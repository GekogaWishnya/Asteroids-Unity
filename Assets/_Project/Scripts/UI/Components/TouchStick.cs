using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Asteroids.UI.Components
{
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class TouchStick : TouchPointerControl, IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] private RectTransform handle;

        private void Awake()
        {
            if (!handle || handle.parent != transform)
                throw new InvalidOperationException($"{nameof(TouchStick)} on '{name}' needs a child handle.");
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            if (Owns(eventData)) Move(eventData);
        }

        protected override void Press(PointerEventData eventData) => Move(eventData);

        protected override void Release()
        {
            handle.anchoredPosition = Vector2.zero;
            ViewModel.SetStick(Vector2.zero);
        }

        private void Move(PointerEventData eventData)
        {
            var basis = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    basis, eventData.position, eventData.pressEventCamera, out var point))
                return;

            var bounds = basis.rect;
            var neutral = bounds.min + Vector2.Scale(bounds.size, handle.anchorMin);
            var travel = new Vector2(bounds.width * 0.5f, bounds.yMax - neutral.y) - handle.rect.size * 0.5f;
            if (travel.x <= 0f || travel.y <= 0f) return;

            var offset = point - neutral;
            var stick = new Vector2(
                Mathf.Clamp(offset.x / travel.x, -1f, 1f),
                Mathf.Clamp01(offset.y / travel.y));
            handle.anchoredPosition = Vector2.Scale(stick, travel);
            ViewModel.SetStick(stick);
        }
    }
}