using System;
using Asteroids.Core;
using UnityEngine;

namespace Asteroids.Controls
{
    public sealed class TouchShipInput : IShipInputSource, ITouchShipInput, IRestartable
    {
        private readonly float _stickDeadZone;
        private readonly TouchTrigger _primary = new();
        private readonly TouchTrigger _alternate = new();

        /// <exception cref="ArgumentOutOfRangeException">
        /// The dead zone is non-finite, negative, or at least 1.
        /// </exception>
        public TouchShipInput(float stickDeadZone)
        {
            if (!float.IsFinite(stickDeadZone) || stickDeadZone < 0f || stickDeadZone >= 1f)
                throw new ArgumentOutOfRangeException(nameof(stickDeadZone),
                    "Stick dead zone must be finite, at least 0 and less than 1.");

            _stickDeadZone = stickDeadZone;
        }

        public float Turn { get; private set; }
        public float Thrust { get; private set; }
        public RestartOrder Order => RestartOrder.Controls;

        public event Action ResetPerformed;

        /// <summary>
        /// Applies the dead zone to each axis separately and scales the remaining travel to full input.
        /// </summary>
        public void SetStick(Vector2 position)
        {
            Turn = Mathf.Sign(position.x) * ScaleAxis(Mathf.Abs(position.x));
            Thrust = ScaleAxis(position.y);
        }

        private float ScaleAxis(float value) =>
            Mathf.Clamp01((value - _stickDeadZone) / (1f - _stickDeadZone));

        public IFireInput For(WeaponSlot slot) => TriggerFor(slot);

        public void SetHeld(WeaponSlot slot, bool held) => TriggerFor(slot).IsFiring = held;

        public void Reset()
        {
            Turn = 0f;
            Thrust = 0f;
            _primary.IsFiring = false;
            _alternate.IsFiring = false;
            ResetPerformed?.Invoke();
        }

        void IRestartable.Restart() => Reset();

        private TouchTrigger TriggerFor(WeaponSlot slot) => slot switch
        {
            WeaponSlot.Primary => _primary,
            WeaponSlot.Alternate => _alternate,
            _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown weapon slot.")
        };

        private sealed class TouchTrigger : IFireInput
        {
            public bool IsFiring { get; set; }
        }
    }
}