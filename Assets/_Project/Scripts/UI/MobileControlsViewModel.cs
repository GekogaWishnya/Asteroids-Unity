using System;
using Asteroids.Common;
using Asteroids.Core;
using UnityEngine;
using Zenject;

namespace Asteroids.UI
{
    public sealed class MobileControlsViewModel : IDisposable
    {
        private readonly ITouchShipInput _input;
        private readonly ObservableValue<bool> _isVisible = new(false);
        private readonly IDisposable _subscription;

        /// <exception cref="ArgumentNullException"><paramref name="schemes"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="controlMode"/> is not defined.</exception>
        /// <exception cref="InvalidOperationException">
        /// Touch mode has no touch input, or desktop mode has one.
        /// </exception>
        public MobileControlsViewModel(
            IInputSchemes schemes, ControlMode controlMode, [InjectOptional] ITouchShipInput input)
        {
            if (schemes == null) throw new ArgumentNullException(nameof(schemes));
            if (!Enum.IsDefined(typeof(ControlMode), controlMode))
                throw new ArgumentOutOfRangeException(nameof(controlMode), controlMode, "Unknown control mode.");

            var usesTouch = controlMode == ControlMode.Touch;
            if (usesTouch != (input != null))
                throw new InvalidOperationException(
                    $"{nameof(ControlMode)}.{controlMode} and the {nameof(ITouchShipInput)} binding disagree.");

            _input = input;
            if (!usesTouch) return;

            _input.ResetPerformed += OnInputReset;
            _subscription = schemes.Active.Subscribe(OnSchemeChanged);
        }

        public IObservableValue<bool> IsVisible => _isVisible;

        public event Action InputReset;

        public void SetStick(Vector2 position)
        {
            if (IsVisible.Value) _input.SetStick(position);
        }

        public void SetHeld(WeaponSlot slot, bool held)
        {
            if (IsVisible.Value) _input.SetHeld(slot, held);
        }

        public void ResetInput() => _input?.Reset();

        public void Dispose()
        {
            _subscription?.Dispose();
            if (_input != null) _input.ResetPerformed -= OnInputReset;
        }

        private void OnSchemeChanged(InputScheme scheme)
        {
            var visible = scheme == InputScheme.Gameplay;
            if (!visible) ResetInput();
            _isVisible.Value = visible;
        }

        private void OnInputReset() => InputReset?.Invoke();
    }
}