using System;
using Asteroids.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace Asteroids.UI.Components
{
    /// <summary>
    /// Shows its panel while <see cref="RunEndViewModel.IsVisible"/>, wires the buttons to the view model,
    /// and selects Replay each time the panel appears, so Submit and gamepad navigation work without a mouse.
    /// Put it on an object that stays active, with the panel as a child.
    /// </summary>
    [AddComponentMenu("Asteroids/UI/Run End Screen")]
    [DisallowMultipleComponent]
    public sealed class RunEndScreen : MonoBehaviour
    {
        [Tooltip("The content shown when the run has ended. Must not be this GameObject")]
        [SerializeField] private GameObject panel;

        [Tooltip("Starts a new run. Selected on desktop when the panel appears")]
        [SerializeField] private Button replayButton;

        [Tooltip("Returns to the title screen")]
        [SerializeField] private Button mainMenuButton;

        private RunEndViewModel _viewModel;
        private bool _useTouch;
        private IDisposable _subscription;
        private IDisposable _busySubscription;

        [Inject]
        private void Construct(RunEndViewModel viewModel, ControlMode controlMode)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _useTouch = controlMode == ControlMode.Touch;
            if (isActiveAndEnabled)
            {
                Bind();
            }
        }

        private void Bind()
        {
            ThrowIfMisconfigured();

            Unbind();
            if (_useTouch)
            {
                replayButton.navigation = new Navigation { mode = Navigation.Mode.None };
                mainMenuButton.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            replayButton.onClick.AddListener(_viewModel.Replay);
            mainMenuButton.onClick.AddListener(_viewModel.ReturnToMainMenu);
            _subscription = _viewModel.IsVisible.Subscribe(Show);
            _busySubscription = _viewModel.IsBusy.Subscribe(SetBusy);
        }

        private void ThrowIfMisconfigured()
        {
            if (!panel)
                throw new InvalidOperationException($"{nameof(RunEndScreen)} on '{name}' has no panel assigned.");
            if (panel == gameObject)
                throw new InvalidOperationException(
                    $"{nameof(RunEndScreen)} on '{name}': the panel must be a child. Hiding this object would stop the screen.");
            if (!replayButton)
                throw new InvalidOperationException(
                    $"{nameof(RunEndScreen)} on '{name}' has no Replay button assigned.");
            if (!mainMenuButton)
                throw new InvalidOperationException(
                    $"{nameof(RunEndScreen)} on '{name}' has no Main Menu button assigned.");
        }

        private void OnEnable()
        {
            if (_viewModel != null)
            {
                Bind();
            }
        }

        private void OnDisable() => Unbind();

        private void Unbind()
        {
            _subscription?.Dispose();
            _subscription = null;
            _busySubscription?.Dispose();
            _busySubscription = null;
            if (_viewModel == null) return;
            if (replayButton)
            {
                replayButton.onClick.RemoveListener(_viewModel.Replay);
            }
            if (mainMenuButton)
            {
                mainMenuButton.onClick.RemoveListener(_viewModel.ReturnToMainMenu);
            }
        }

        private void Show(bool visible)
        {
            panel.SetActive(visible);
            if (!visible || _useTouch) return;

            var eventSystem = EventSystem.current;
            if (eventSystem)
            {
                eventSystem.SetSelectedGameObject(replayButton.gameObject);
            }
        }

        private void SetBusy(bool busy)
        {
            replayButton.interactable = !busy;
            mainMenuButton.interactable = !busy;
        }
    }
}