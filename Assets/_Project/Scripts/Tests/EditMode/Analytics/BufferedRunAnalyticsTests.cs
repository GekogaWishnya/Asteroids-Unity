using System;
using System.Collections.Generic;
using System.Threading;
using Asteroids.Core;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace Asteroids.Analytics.Tests
{
    public sealed class BufferedRunAnalyticsTests
    {
        [Test]
        public void PendingInitialization_PreservesPayloadsAndOrderAcrossReplay()
        {
            var backend = new Backend();
            using var sink = new BufferedRunAnalytics(backend, new RunAnalyticsTrackerTests.Errors());
            sink.Started("first", "space", false);
            sink.Initialize();
            sink.Initialize();
            sink.Ended("first", "space", new RunResult(RunOutcome.Victory, 125, 2, 3), 0.06);
            sink.Started("second", "world2", true);
            Assert.That(backend.Events, Is.Empty);
            backend.Ready.TrySetResult();
            Assert.That(backend.Initializations, Is.EqualTo(1));
            Assert.That(
                backend.Events,
                Is.EqualTo(new[] { "first/space/False", "Victory/125/2/0.06", "second/world2/True" }));
        }

        [Test]
        public void Capacity64_DropsNewestAndReportsOnce()
        {
            var backend = new Backend();
            var errors = new RunAnalyticsTrackerTests.Errors();
            using var sink = new BufferedRunAnalytics(backend, errors);
            sink.Initialize();
            for (int i = 0; i < 66; i++)
            {
                sink.Started("level" + i, "world", false);
            }
            backend.Ready.TrySetResult();
            Assert.That(backend.Events.Count, Is.EqualTo(64));
            Assert.That(backend.Events[63], Is.EqualTo("level63/world/False"));
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void InitializationFailure_DiscardsQueueAndDisables()
        {
            var backend = new Backend();
            var errors = new RunAnalyticsTrackerTests.Errors();
            using var sink = new BufferedRunAnalytics(backend, errors);
            sink.Initialize();
            sink.Started("level", "world", false);
            backend.Ready.TrySetException(new Exception("dependencies unavailable"));
            sink.Started("level", "world", true);
            sink.Initialize();
            Assert.That(backend.Events, Is.Empty);
            Assert.That(backend.Initializations, Is.EqualTo(1));
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void DisposeBeforeCompletion_DoesNotFlushOrReinitialize()
        {
            var backend = new Backend();
            var errors = new RunAnalyticsTrackerTests.Errors();
            var sink = new BufferedRunAnalytics(backend, errors);
            sink.Initialize();
            sink.Started("level", "world", false);
            sink.Dispose();
            sink.Dispose();
            backend.Ready.TrySetResult();
            sink.Started("level", "world", true);
            sink.Initialize();
            Assert.That(backend.Token.IsCancellationRequested, Is.True);
            Assert.That(backend.Events, Is.Empty);
            Assert.That(errors.Count, Is.Zero);
        }

        [Test]
        public void SendFailureAndThrowingErrorLog_DoNotEscapeOrRepeat()
        {
            var backend = new Backend { Throws = true };
            var errors = new RunAnalyticsTrackerTests.Errors { Throws = true };
            using var sink = new BufferedRunAnalytics(backend, errors);
            sink.Initialize();
            backend.Ready.TrySetResult();
            Assert.DoesNotThrow(() => sink.Started("level", "world", false));
            sink.Started("level", "world", true);
            Assert.That(backend.Sends, Is.EqualTo(1));
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void InvalidPayloads_AreRejectedWithoutDisablingValidEvents()
        {
            var backend = new Backend();
            var errors = new RunAnalyticsTrackerTests.Errors();
            using var sink = new BufferedRunAnalytics(backend, errors);
            sink.Initialize();
            backend.Ready.TrySetResult();
            sink.Started(" ", "world", false);
            sink.Started("level", "", false);
            foreach (var seconds in new[] { double.NaN, double.PositiveInfinity, -1d })
            {
                sink.Ended("level", "world", default, seconds);
            }
            sink.Started("valid", "world", false);
            Assert.That(backend.Events, Is.EqualTo(new[] { "valid/world/False" }));
            Assert.That(errors.Count, Is.EqualTo(1));
        }

        internal sealed class Backend : IAnalyticsBackend
        {
            public readonly UniTaskCompletionSource Ready = new();
            public readonly List<string> Events = new();
            public double LastDuration;
            public int Initializations;
            public int Sends;
            public bool Throws;
            public CancellationToken Token;

            public UniTask InitializeAsync(CancellationToken cancellationToken)
            {
                Initializations++;
                Token = cancellationToken;
                return Ready.Task;
            }

            public void Started(string levelName, string worldId, bool isReplay)
            {
                Send();
                Events.Add($"{levelName}/{worldId}/{isReplay}");
            }

            public void Ended(string levelName, string worldId, RunResult result, double durationSeconds)
            {
                Send();
                LastDuration = durationSeconds;
                Events.Add(FormattableString.Invariant(
                    $"{result.Outcome}/{result.Score}/{result.WavesCleared}/{durationSeconds}"));
            }

            private void Send()
            {
                Sends++;
                if (Throws)
                    throw new Exception("upload failure");
            }
        }
    }
}
