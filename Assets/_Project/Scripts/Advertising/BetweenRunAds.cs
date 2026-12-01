using System;
using System.Threading;
using Asteroids.Common;
using Asteroids.Core;
using Cysharp.Threading.Tasks;
using Zenject;

namespace Asteroids.Advertising
{
    /// <summary>Observes this scene's runs and consumes each eligible Replay opportunity once.</summary>
    public sealed class BetweenRunAds : IBetweenRunAds, IInitializable, IDisposable
    {
        private readonly IGameSession _session;
        private readonly CompletedRunAdCounter _counter;
        private readonly IInterstitialAds _ads;
        private readonly IErrorLog _errors;
        private IDisposable _subscription;
        private bool _playing;
        private bool _eligible;
        private bool _disposed;

        public BetweenRunAds(
            IGameSession session,
            CompletedRunAdCounter counter,
            IInterstitialAds ads,
            IErrorLog errors)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _counter = counter ?? throw new ArgumentNullException(nameof(counter));
            _ads = ads ?? throw new ArgumentNullException(nameof(ads));
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));
        }

        public void Initialize()
        {
            if (_disposed || _subscription != null) return;
            _subscription = _session.State.Subscribe(OnStateChanged);
        }

        public void Dispose()
        {
            _disposed = true;
            _eligible = false;
            _subscription?.Dispose();
            _subscription = null;
        }

        public async UniTask BeforeReplayAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_disposed || !_eligible) return;
            _eligible = false;
            try
            {
                await _ads.ShowIfReadyAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception failure)
            {
                Report(failure);
            }
        }

        private void OnStateChanged(RunState state)
        {
            if (_disposed) return;
            if (state.Phase == RunPhase.Playing)
            {
                if (_playing) return;
                _playing = true;
                _eligible = false;
                try
                {
                    _ads.Preload();
                }
                catch (Exception failure)
                {
                    Report(failure);
                }
            }
            else if (_playing)
            {
                _playing = false;
                _eligible = _counter.CompleteRun();
            }
        }

        private void Report(Exception failure)
        {
            try
            {
                _errors.Report(failure, "Between-run advertising failed; Replay remains available.");
            }
            catch
            {
                // Must not interrupt Replay.
            }
        }
    }
}