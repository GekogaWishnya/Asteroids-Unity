using System;
using UnityEngine;

namespace Asteroids.Core
{
    public interface ITouchShipInput
    {
        event Action ResetPerformed;

        void SetStick(Vector2 position);
        void SetHeld(WeaponSlot slot, bool held);

        /// <summary>Clears movement and weapon state, then raises <see cref="ResetPerformed"/>.</summary>
        void Reset();
    }
}