using System;
using Asteroids.Common;
using Asteroids.Core;
using Zenject;

namespace Asteroids.Analytics
{
    public sealed class RunAnalyticsTracker : IInitializable, IDisposable, ISimulationStep
    {
        private readonly IGameSession _session;
        private readonly IRunAnalyticsSink _sink;
        private readonly IErrorLog _errors;
        private readonly string _levelName;
        private readonly string _worldId;
        private IDisposable _subscription;
        private bool _disposed;
        private bool _active;
        private bool _hasStarted;
        private bool _failed;
        private double _duration;

        public RunAnalyticsTracker(
            IGameSession session,
            IRunAnalyticsSink sink,
            IErrorLog errors,
            string levelName,
            string worldId)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));

            if (string.IsNullOrWhiteSpace(levelName))
                throw new ArgumentException("A level name is required.", nameof(levelName));

            if (string.IsNullOrWhiteSpace(worldId))
                throw new ArgumentException("A world ID is required.", nameof(worldId));

            _levelName = levelName;
            _worldId = worldId;
        }

        public void Initialize()
        {
            if (_disposed || _subscription != null) return;

            _subscription = _session.State.Subscribe(OnStateChanged);
        }

        public void Tick(float deltaTime)
        {
            if (_disposed || !_active || _session.IsPaused) return;

            var hasInvalidDeltaTime = float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f;
            if (hasInvalidDeltaTime) return;

            _duration += deltaTime;
        }

        public void Dispose()
        {
            _disposed = true;
            _active = false;
            _subscription?.Dispose();
            _subscription = null;
        }

        private void OnStateChanged(RunState state)
        {
            if (_disposed || _failed) return;

            try
            {
                if (state.Phase == RunPhase.Playing)
                {
                    if (!_active)
                    {
                        StartRun();
                    }
                }
                else if (_active && state.HasResult)
                {
                    EndRun(state.Result);
                }
            }
            catch (Exception failure)
            {
                DisableTracking(failure);
            }
        }

        private void StartRun()
        {
            _duration = 0;
            _active = true;

            var isReplay = _hasStarted;
            _hasStarted = true;
            _sink.Started(_levelName, _worldId, isReplay);
        }

        private void EndRun(RunResult result)
        {
            _active = false;
            _sink.Ended(_levelName, _worldId, result, _duration);
        }

        private void DisableTracking(Exception failure)
        {
            _failed = true;

            try
            {
                _errors.Report(failure, "Run analytics disabled after a tracking failure.");
            }
            catch
            {
                // Diagnostics must not interrupt gameplay.
            }
        }
    }
}