using System.Collections.Generic;
using UnityEngine;

namespace Asteroids.UI
{
    /// <summary>Filters touches for UI controls and cancels touches that disappear.</summary>
    public sealed class TouchRoutingState
    {
        private readonly List<Touch> _touchesToDispatch = new();
        private readonly List<Touch> _pendingCancellations = new();
        private Dictionary<int, Touch> _previousTouches = new();
        private Dictionary<int, Touch> _currentTouches = new();

        public bool IsEnabled { get; private set; }
        public int Count => _touchesToDispatch.Count;

        public Touch GetTouch(int index) => _touchesToDispatch[index];

        /// <summary>Clears all touches. When enabled, accepts only new presses.</summary>
        public void Reset(bool enabled)
        {
            IsEnabled = enabled;
            _pendingCancellations.Clear();
            ClearTouches();
        }

        /// <summary>Cancels tracked touches on the next sample.</summary>
        public void Interrupt()
        {
            foreach (var touch in _previousTouches.Values)
                QueueCancellation(touch);

            ClearTouches();
        }

        /// <summary>Starts a new sample. Returns false while routing is disabled.</summary>
        public bool BeginFrame()
        {
            _touchesToDispatch.Clear();
            return IsEnabled;
        }

        /// <summary>Routes one physical touch from the current sample.</summary>
        public void Route(Touch touch)
        {
            if (!IsEnabled || touch.type == TouchType.Indirect) return;

            var wasTracked = _previousTouches.Remove(touch.fingerId, out var previousTouch);
            if (touch.phase == TouchPhase.Began)
            {
                if (wasTracked) QueueCancellation(previousTouch);
            }
            else if (!wasTracked)
            {
                return;
            }

            _touchesToDispatch.Add(touch);
            if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                _currentTouches.Add(touch.fingerId, touch);
        }

        /// <summary>Finishes the sample, sending cancellations before other touch events.</summary>
        public void CompleteFrame()
        {
            if (!IsEnabled) return;

            foreach (var touch in _previousTouches.Values)
                QueueCancellation(touch);

            _touchesToDispatch.InsertRange(0, _pendingCancellations);
            _pendingCancellations.Clear();

            (_previousTouches, _currentTouches) = (_currentTouches, _previousTouches);
            _currentTouches.Clear();
        }

        private void QueueCancellation(Touch touch)
        {
            touch.phase = TouchPhase.Canceled;
            _pendingCancellations.Add(touch);
        }

        private void ClearTouches()
        {
            _previousTouches.Clear();
            _currentTouches.Clear();
            _touchesToDispatch.Clear();
        }
    }
}