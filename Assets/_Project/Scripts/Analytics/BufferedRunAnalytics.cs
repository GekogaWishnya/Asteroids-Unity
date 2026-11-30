using System;
using System.Collections.Generic;
using System.Threading;
using Asteroids.Common;
using Asteroids.Core;
using Cysharp.Threading.Tasks;
using Zenject;

namespace Asteroids.Analytics
{
    /// <summary>Buffers early run snapshots and isolates initialization and delivery failures.</summary>
    public sealed class BufferedRunAnalytics : IRunAnalyticsSink, IInitializable, IDisposable
    {
        public const int Capacity = 64;

        private readonly IAnalyticsBackend _backend;
        private readonly IErrorLog _errors;
        private readonly Queue<PendingEvent> _pending = new(Capacity);
        private readonly CancellationTokenSource _cancellation = new();

        private bool _initialized;
        private bool _ready;
        private bool _disabled;
        private bool _disposed;
        private bool _overflowReported;
        private bool _invalidReported;

        public BufferedRunAnalytics(IAnalyticsBackend backend, IErrorLog errors)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _errors = errors ?? throw new ArgumentNullException(nameof(errors));
        }

        public void Initialize()
        {
            if (_initialized || _disposed || _disabled) return;

            _initialized = true;
            InitializeBackendAsync().Forget();
        }

        public void Started(string levelName, string worldId, bool isReplay)
        {
            Receive(new PendingEvent(levelName, worldId, isReplay));
        }

        public void Ended(
            string levelName,
            string worldId,
            RunResult result,
            double durationSeconds)
        {
            Receive(new PendingEvent(levelName, worldId, result, durationSeconds));
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            _pending.Clear();
            _cancellation.Cancel();
            _cancellation.Dispose();
        }

        private async UniTask InitializeBackendAsync()
        {
            try
            {
                await _backend.InitializeAsync(_cancellation.Token);
                if (_disposed || _disabled) return;

                _ready = true;
                FlushPendingEvents();
            }
            catch (Exception failure)
            {
                if (_disposed) return;

                Disable(
                    failure,
                    "Firebase Analytics initialization failed; " +
                    "check SDK dependencies and google-services.json.");
            }
        }

        private void FlushPendingEvents()
        {
            while (_pending.Count > 0 && !_disabled && !_disposed)
            {
                Send(_pending.Dequeue());
            }
        }

        private void Receive(PendingEvent value)
        {
            if (_disposed || _disabled) return;

            if (!value.IsValid())
            {
                ReportInvalidPayload();
                return;
            }

            if (_ready)
            {
                Send(value);
                return;
            }

            Buffer(value);
        }

        private void Buffer(PendingEvent value)
        {
            if (_pending.Count < Capacity)
            {
                _pending.Enqueue(value);
                return;
            }

            if (_overflowReported) return;

            _overflowReported = true;

            var failure = new InvalidOperationException(
                $"The {Capacity}-event analytics queue is full; newest events are discarded.");

            Report(failure, "Analytics initialization is still pending.");
        }

        private void Send(PendingEvent value)
        {
            try
            {
                if (value.IsEnd)
                {
                    _backend.Ended(
                        value.LevelName,
                        value.WorldId,
                        value.Result,
                        value.Duration);
                }
                else
                {
                    _backend.Started(value.LevelName, value.WorldId, value.Replay);
                }
            }
            catch (Exception failure)
            {
                Disable(failure, "Analytics disabled after a delivery failure.");
            }
        }

        private void Disable(Exception failure, string context)
        {
            _disabled = true;
            _pending.Clear();
            Report(failure, context);
        }

        private void ReportInvalidPayload()
        {
            if (_invalidReported) return;

            _invalidReported = true;

            var failure = new ArgumentException(
                "Run analytics requires level/world identities, " +
                "a valid outcome and finite nonnegative duration.");

            Report(
                failure,
                "Invalid analytics payload rejected; further invalid payload diagnostics suppressed.");
        }

        private void Report(Exception failure, string context)
        {
            try
            {
                _errors.Report(failure, context);
            }
            catch
            {
                // Must not interrupt gameplay.
            }
        }

        private readonly struct PendingEvent
        {
            public readonly string LevelName;
            public readonly string WorldId;
            public readonly bool IsEnd;
            public readonly bool Replay;
            public readonly RunResult Result;
            public readonly double Duration;

            public PendingEvent(string levelName, string worldId, bool replay)
            {
                LevelName = levelName;
                WorldId = worldId;
                Replay = replay;
                IsEnd = false;
                Result = default;
                Duration = 0;
            }

            public PendingEvent(
                string levelName,
                string worldId,
                RunResult result,
                double duration)
            {
                LevelName = levelName;
                WorldId = worldId;
                Replay = false;
                IsEnd = true;
                Result = result;
                Duration = duration;
            }

            public bool IsValid()
            {
                var hasMissingIdentity = string.IsNullOrWhiteSpace(LevelName) ||
                                         string.IsNullOrWhiteSpace(WorldId);

                if (hasMissingIdentity) return false;
                if (!IsEnd) return true;

                var hasValidDuration = !double.IsNaN(Duration) &&
                                       !double.IsInfinity(Duration) &&
                                       Duration >= 0;

                var hasValidOutcome = Result.Outcome is RunOutcome.Victory or RunOutcome.Defeat;

                return hasValidDuration && hasValidOutcome;
            }
        }
    }
}