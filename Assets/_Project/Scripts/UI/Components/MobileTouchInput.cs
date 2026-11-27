using System;
using Asteroids.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Asteroids.UI.Components
{
    /// <summary>
    /// Samples direct touches once per frame for the EventSystem. Ignores everything outside the active input mode.
    /// </summary>
    public sealed class MobileTouchInput : BaseInput
    {
        private readonly TouchRoutingState _routing = new();
        private int _sampledFrame = -1;
        private bool _hasFocus;
        private bool _paused;

        public override bool mousePresent => false;

        public override int touchCount
        {
            get
            {
                Sample();
                return _routing.Count;
            }
        }

        public override Touch GetTouch(int index)
        {
            Sample();
            return _routing.GetTouch(index);
        }

        /// <summary>
        /// Reuses or adds the touch adapter beside <paramref name="module"/> and installs it as the module's input.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="module"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The module has no colocated <see cref="EventSystem"/>.</exception>
        public static MobileTouchInput AttachTo(StandaloneInputModule module)
        {
            if (!module) throw new ArgumentNullException(nameof(module));
            if (!module.TryGetComponent<EventSystem>(out _))
                throw new InvalidOperationException(
                    $"{nameof(StandaloneInputModule)} on '{module.name}' needs an {nameof(EventSystem)} on its GameObject.");

            var touchInput = module.GetComponent<MobileTouchInput>();
            if (!touchInput) touchInput = module.gameObject.AddComponent<MobileTouchInput>();
            module.inputOverride = touchInput;
            return touchInput;
        }

        /// <summary>Discards the current touch list.</summary>
        public void ResetRouting(bool stayEnabled)
        {
            _routing.Reset(stayEnabled);
            _sampledFrame = Time.frameCount;
        }

        protected override void Awake()
        {
            base.Awake();
            _hasFocus = Application.isFocused;
        }

        protected override void OnDisable()
        {
            ResetRouting(false);
            base.OnDisable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (_hasFocus == focused) return;

            _hasFocus = focused;
            if (!focused) InterruptTouches();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_paused == paused) return;

            _paused = paused;
            if (paused) InterruptTouches();
        }

        private void InterruptTouches()
        {
            _routing.Interrupt();
            _sampledFrame = Time.frameCount;
        }

        private void Sample()
        {
            if (_sampledFrame == Time.frameCount) return;

            _sampledFrame = Time.frameCount;
            if (!_hasFocus || _paused || !isActiveAndEnabled || !_routing.BeginFrame()) return;

            var count = Input.touchCount;
            for (var i = 0; i < count; i++)
                _routing.Route(Input.GetTouch(i));

            _routing.CompleteFrame();
        }
    }
}