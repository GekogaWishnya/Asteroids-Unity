using UnityEngine;
using UnityEngine.EventSystems;

namespace Asteroids.UI.Components
{
    /// <summary>Tracks the finger pressing a touch control so another finger cannot take it over.</summary>
    public abstract class TouchPointerControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private int? _pointerId;

        public void Bind(MobileControlsViewModel viewModel) => ViewModel = viewModel;

        protected MobileControlsViewModel ViewModel { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId.HasValue || ViewModel?.IsVisible.Value != true ||
                eventData.pointerId < 0 || eventData.button != PointerEventData.InputButton.Left)
                return;

            _pointerId = eventData.pointerId;
            Press(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (Owns(eventData)) ResetPointer();
        }

        /// <summary>Forgets the tracked finger and calls <see cref="Release"/>.</summary>
        public void ResetPointer()
        {
            if (!_pointerId.HasValue) return;

            _pointerId = null;
            Release();
        }

        protected bool Owns(PointerEventData eventData) => _pointerId == eventData.pointerId;

        protected virtual void OnDisable() => ResetPointer();

        protected abstract void Press(PointerEventData eventData);
        protected abstract void Release();
    }
}