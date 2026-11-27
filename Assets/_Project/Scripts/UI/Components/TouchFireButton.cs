using Asteroids.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Asteroids.UI.Components
{
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class TouchFireButton : TouchPointerControl
    {
        [SerializeField] private Color pressedColor = Color.white;

        private WeaponSlot _slot;
        private Image _image;
        private Color _restColor;

        public void Bind(MobileControlsViewModel viewModel, WeaponSlot slot)
        {
            base.Bind(viewModel);
            _slot = slot;
        }

        private void Awake()
        {
            _image = GetComponent<Image>();
            _restColor = _image.color;
        }

        protected override void Press(PointerEventData eventData)
        {
            _image.color = pressedColor;
            ViewModel.SetHeld(_slot, true);
        }

        protected override void Release()
        {
            _image.color = _restColor;
            ViewModel.SetHeld(_slot, false);
        }
    }
}