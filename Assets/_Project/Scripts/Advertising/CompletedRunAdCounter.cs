using System;
using Asteroids.Core.IConfigs;

namespace Asteroids.Advertising
{
    /// <summary>Counts completed runs for one application lifetime.</summary>
    public sealed class CompletedRunAdCounter
    {
        private readonly bool _enabled;
        private readonly int _interval;
        private int _completed;

        public CompletedRunAdCounter(IAdvertisingConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (config.RunsBetweenInterstitials < 1)
                throw new ArgumentException("RunsBetweenInterstitials must be positive.", nameof(config));
            _enabled = config.Enabled;
            _interval = config.RunsBetweenInterstitials;
        }

        public bool CompleteRun()
        {
            if (!_enabled) return false;

            _completed++;
            if (_completed < _interval) return false;

            _completed = 0;
            return true;
        }
    }
}