using System;
using UnityEngine;

namespace Asteroids.Pooling.Components
{
    /// <summary>
    /// Creates and holds the inactive parent for idle pooled objects and the active parent for live ones.
    /// </summary>
    public sealed class PoolRoots
    {
        private readonly string _idleName;
        private readonly string _activeName;

        /// <exception cref="ArgumentException">
        /// <paramref name="idleName"/> or <paramref name="activeName"/> is empty.
        /// </exception>
        public PoolRoots(string idleName, string activeName)
        {
            if (string.IsNullOrWhiteSpace(idleName))
                throw new ArgumentException("Idle root name must not be empty.", nameof(idleName));

            if (string.IsNullOrWhiteSpace(activeName))
                throw new ArgumentException("Active root name must not be empty.", nameof(activeName));

            _idleName = idleName;
            _activeName = activeName;
        }

        public Transform Idle { get; private set; }
        public Transform Active { get; private set; }

        public void EnsureCreated()
        {
            if (!Idle)
            {
                var idle = new GameObject(_idleName);
                idle.SetActive(false);
                Idle = idle.transform;
            }

            if (!Active)
            {
                Active = new GameObject(_activeName).transform;
            }
        }
    }
}