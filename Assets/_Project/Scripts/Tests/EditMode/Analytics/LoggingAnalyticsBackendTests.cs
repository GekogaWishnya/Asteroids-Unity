using System;
using System.Collections.Generic;
using Asteroids.Core;
using NUnit.Framework;
using UnityEngine;

namespace Asteroids.Analytics.Tests
{
    public sealed class LoggingAnalyticsBackendTests
    {
        [Test]
        public void Logging_UsesExpectedSchemaForBothSourcesAndOutcomes()
        {
            var previous = Debug.unityLogger.logHandler;
            var log = new Capture();
            try
            {
                Debug.unityLogger.logHandler = log;
                var backend = new LoggingAnalyticsBackend();
                backend.Started("Level1", "space", false);
                backend.Started("Level1", "space", true);
                backend.Ended("Level1", "space", new RunResult(RunOutcome.Victory, 125, 2, 3), 0.06);
                backend.Ended("Level1", "space", new RunResult(RunOutcome.Defeat, 10, 0, 3), 0.02);
                Assert.That(log.Messages, Is.EqualTo(new[]
                {
                    "level_start level_name=Level1 world_id=space start_source=initial",
                    "level_start level_name=Level1 world_id=space start_source=replay",
                    "level_end level_name=Level1 world_id=space success=true outcome=victory score=125 waves_cleared=2 duration_seconds=0.06",
                    "level_end level_name=Level1 world_id=space success=false outcome=defeat score=10 waves_cleared=0 duration_seconds=0.02"
                }));
            }
            finally
            {
                Debug.unityLogger.logHandler = previous;
            }
        }

        private sealed class Capture : ILogHandler
        {
            public readonly List<string> Messages = new();

            public void LogFormat(LogType logType, UnityEngine.Object context, string format, params object[] args) =>
                Messages.Add(string.Format(format, args));
            public void LogException(Exception exception, UnityEngine.Object context) => throw exception;
        }
    }
}
