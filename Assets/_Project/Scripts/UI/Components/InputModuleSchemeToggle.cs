using System;
using System.Threading;
using Asteroids.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace Asteroids.UI.Components
{
    /// <summary>
    /// Enables desktop menu navigation and accepts touches in menus and during gameplay.
    /// Attach this component to the same GameObject as the <see cref="EventSystem"/> and its input module.
    /// A scheme change stops touch routing, then reconfigures the module at the next
    /// <see cref="PlayerLoopTiming.PreLateUpdate"/> after the current EventSystem dispatch.
    /// </summary>
    [AddComponentMenu("Asteroids/UI/Input Module Scheme Toggle")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EventSystem))]
    public sealed class InputModuleSchemeToggle : MonoBehaviour
    {
        [Tooltip("The module to switch. Defaults to the input module on this GameObject")]
        [SerializeField] private StandaloneInputModule module;

        private IInputSchemes _schemes;
        private EventSystem _eventSystem;
        private MobileTouchInput _touchInput;
        private bool _useTouch;
        private InputScheme? _appliedScheme;
        private IDisposable _subscription;
        private CancellationTokenSource _whileEnabled;

        [Inject]
        private void Construct(IInputSchemes schemes, ControlMode controlMode)
        {
            _schemes = schemes ?? throw new ArgumentNullException(nameof(schemes));
            _useTouch = controlMode == ControlMode.Touch;
            if (isActiveAndEnabled) Listen();
        }

        private void Awake()
        {
            if (!module) module = GetComponent<StandaloneInputModule>();
            _eventSystem = GetComponent<EventSystem>();
            if (!module || module.gameObject != gameObject)
                throw new InvalidOperationException(
                    $"{nameof(InputModuleSchemeToggle)} on '{name}' needs an input module on its GameObject.");

            Apply();
        }

        private void OnEnable() => Listen();

        private void OnDisable()
        {
            _subscription?.Dispose();
            _subscription = null;

            _whileEnabled?.Cancel();
            _whileEnabled?.Dispose();
            _whileEnabled = null;

            _appliedScheme = null;
            if (_touchInput) _touchInput.ResetRouting(false);
        }

        private void Listen()
        {
            if (_schemes == null || _subscription != null) return;

            _whileEnabled = new CancellationTokenSource();
            _subscription = _schemes.Active.Subscribe(OnSchemeChanged);
        }

        private void OnSchemeChanged(InputScheme _)
        {
            if (_touchInput) _touchInput.ResetRouting(false);
            ApplyLaterAsync(_whileEnabled.Token).Forget();
        }

        private async UniTaskVoid ApplyLaterAsync(CancellationToken cancellation)
        {
            if (await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, cancellation,
                    cancelImmediately: true).SuppressCancellationThrow())
                return;

            Apply();
        }

        private void Apply()
        {
            if (_schemes == null || !_eventSystem) return;

            var scheme = _schemes.Active.Value;
            var showingUi = scheme == InputScheme.UI;
            var shouldListen = showingUi || (_useTouch && scheme == InputScheme.Gameplay);

            if (_useTouch)
            {
                if (!_touchInput) _touchInput = MobileTouchInput.AttachTo(module);

                if (_appliedScheme != scheme)
                {
                    if (_appliedScheme.HasValue && !showingUi && _eventSystem.currentInputModule == module)
                        module.DeactivateModule();

                    _appliedScheme = scheme;
                }

                _touchInput.ResetRouting(shouldListen);
            }

            _eventSystem.sendNavigationEvents = showingUi && !_useTouch;
            if (module.enabled != shouldListen) module.enabled = shouldListen;
        }
    }
}