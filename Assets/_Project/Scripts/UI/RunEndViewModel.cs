using System;
using System.Globalization;
using System.Threading;
using Asteroids.Advertising;
using Asteroids.Common;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Cysharp.Threading.Tasks;

namespace Asteroids.UI
{
    public sealed class RunEndViewModel : IDisposable
    {
        private readonly IGameSession _session;
        private readonly IRunEndScreenConfig _config;
        private readonly IMenuNavigation _navigation;
        private readonly IBetweenRunAds _ads;
        private readonly IApplicationActivity _activity;
        private readonly IErrorLog _errors;
        private readonly ObservableValue<bool> _isVisible = new(false);
        private readonly ObservableValue<bool> _isBusy = new(false);
        private readonly ObservableValue<string> _title = new(string.Empty);
        private readonly ObservableValue<string> _scoreText = new(string.Empty);
        private readonly ObservableValue<string> _wavesText = new(string.Empty);
        private readonly IDisposable _subscription;
        private readonly CancellationTokenSource _lifetime = new();
        private bool _leaving;
        private bool _disposed;

        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        /// <exception cref="InvalidOperationException">The config is invalid.</exception>
        public RunEndViewModel(
            IGameSession session,
            IRunEndScreenConfig config,
            IMenuNavigation navigation,
            IBetweenRunAds ads,
            IApplicationActivity activity,
            IErrorLog errors)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
            _ads = ads ?? throw new ArgumentNullException(nameof(ads));
            _activity = activity ?? throw new ArgumentNullException(nameof(activity));
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));
            ConfigValidation.ThrowIfInvalid(
                "The run end screen config",
                RunEndScreenConfigValidator.Validate(config)
            );

            _subscription = session.State.Subscribe(OnStateChanged);
        }

        public IObservableValue<bool> IsVisible => _isVisible;
        public IObservableValue<bool> IsBusy => _isBusy;
        public IObservableValue<string> Title => _title;
        public IObservableValue<string> ScoreText => _scoreText;
        public IObservableValue<string> WavesText => _wavesText;

        /// <summary>Starts a new run while the results are visible and no menu transition is pending.</summary>
        public void Replay()
        {
            if (_disposed || !_isVisible.Value || _leaving || _isBusy.Value) return;
            _isBusy.Value = true;
            ReplayAsync(_lifetime.Token).Forget();
        }

        public void ReturnToMainMenu()
        {
            if (_disposed || !_isVisible.Value || _leaving || _isBusy.Value) return;
            _leaving = _navigation.TryOpenMainMenu();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _subscription.Dispose();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private async UniTask ReplayAsync(CancellationToken cancellationToken)
        {
            try
            {
                try
                {
                    await _ads.BeforeReplayAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception failure)
                {
                    Report(failure, "Advertising failed before Replay.");
                }

                await _activity.WaitUntilActiveAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (!_disposed && _session.State.Value.Phase == RunPhase.Ended)
                {
                    _session.Restart();
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception failure)
            {
                Report(failure, "Replay failed.");
            }
            finally
            {
                if (!_disposed)
                {
                    _isBusy.Value = false;
                }
            }
        }

        private void Report(Exception failure, string context)
        {
            try
            {
                _errors.Report(failure, context);
            }
            catch
            {
                // Diagnostics must not interrupt the results screen.
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (state.Phase != RunPhase.Ended)
            {
                _isVisible.Value = false;
                return;
            }

            var result = state.Result;
            _title.Value = result.Outcome == RunOutcome.Victory ? _config.VictoryTitle : _config.DefeatTitle;
            _scoreText.Value = string.Format(CultureInfo.InvariantCulture, _config.ScoreFormat, result.Score);
            _wavesText.Value = string.Format(CultureInfo.InvariantCulture, _config.WavesFormat,
                result.WavesCleared, result.WaveCount);
            _isVisible.Value = true;
        }
    }
}
