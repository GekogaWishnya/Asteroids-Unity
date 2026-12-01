using System;
using Asteroids.Core;
using Zenject;

namespace Asteroids.Analytics
{
    public sealed class RunAnalyticsRegistration : IInitializable, IDisposable
    {
        private readonly ISimulationLoop _loop;
        private readonly RunAnalyticsTracker _tracker;
        private IDisposable _registration;
        private bool _disposed;

        public RunAnalyticsRegistration(ISimulationLoop loop, RunAnalyticsTracker tracker)
        {
            _loop = loop ?? throw new ArgumentNullException(nameof(loop));
            _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
        }

        public void Initialize()
        {
            if (!_disposed && _registration == null)
            {
                _registration = _loop.Register(SimulationPhase.Input, _tracker);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _registration?.Dispose();
            _registration = null;
        }
    }
}