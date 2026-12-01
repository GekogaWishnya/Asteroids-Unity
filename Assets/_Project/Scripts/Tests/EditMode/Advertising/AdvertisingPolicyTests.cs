using System;
using System.Threading;
using Asteroids.Common;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Data.Json;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace Asteroids.Advertising.Tests
{
    public sealed class AdvertisingPolicyTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void CompleteRun_OnlyEveryNthCompletionIsEligible(int interval)
        {
            var counter = new CompletedRunAdCounter(new Config { RunsBetweenInterstitials = interval });
            for (var index = 1; index <= 10000; index++)
            {
                Assert.That(counter.CompleteRun(), Is.EqualTo(index % interval == 0));
            }
        }

        [Test]
        public void CompleteRun_WhenDisabledNeverOffersAnAd()
        {
            var counter = new CompletedRunAdCounter(new Config { Enabled = false });
            for (var index = 0; index < 10; index++)
            {
                Assert.That(counter.CompleteRun(), Is.False);
            }
        }

        [Test]
        public void Configuration_LoadsShippedPolicy()
        {
            var config = AdvertisingConfigurationLoader.LoadResources();
            Assert.That(config.Enabled, Is.True);
            Assert.That(config.RunsBetweenInterstitials, Is.EqualTo(2));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Configuration_AcceptsPositiveIntervalsAndExplicitDisable(int interval)
        {
            var config = AdvertisingConfigurationLoader.Load("{\"Enabled\":false,\"RunsBetweenInterstitials\":" + interval + "}");
            Assert.That(config.Enabled, Is.False);
            Assert.That(config.RunsBetweenInterstitials, Is.EqualTo(interval));
        }

        [TestCase("{}")]
        [TestCase("null")]
        [TestCase("{\"Enabled\":true}")]
        [TestCase("{\"Enabled\":null,\"RunsBetweenInterstitials\":2}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":0}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":-1}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":1.5}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":null}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":2,\"Other\":1}")]
        [TestCase("{\"Enabled\":true,\"Enabled\":false,\"RunsBetweenInterstitials\":2}")]
        [TestCase("{\"Enabled\":true,\"enabled\":false,\"RunsBetweenInterstitials\":2}")]
        [TestCase("{\"Enabled\":true,\"RunsBetweenInterstitials\":2} {}")]
        public void Configuration_RejectsInvalidInputWithFilename(string json)
        {
            var failure = Assert.Throws<InvalidOperationException>(() => AdvertisingConfigurationLoader.Load(json));
            Assert.That(failure.Message, Does.Contain("advertising.json"));
        }

        [Test]
        public void Observer_CountsBothTerminalPhasesOnceAndConsumesReplayOnce()
        {
            var session = new Session();
            var backend = new Backend();
            using var observer = new BetweenRunAds(
                session,
                new CompletedRunAdCounter(new Config()),
                backend,
                new Errors());
            observer.Initialize();
            observer.Initialize();
            session.Finish(RunOutcome.Victory);
            observer.BeforeReplayAsync(default).GetAwaiter().GetResult();
            Assert.That(backend.Shows, Is.Zero);
            session.Restart();
            session.Finish(RunOutcome.Defeat);
            observer.BeforeReplayAsync(default).GetAwaiter().GetResult();
            observer.BeforeReplayAsync(default).GetAwaiter().GetResult();
            Assert.That(backend.Shows, Is.EqualTo(1));
            Assert.That(backend.Preloads, Is.EqualTo(2));
        }

        [Test]
        public void MenuReentry_RetainsCounterAndRemovesOldCallbacks()
        {
            var counter = new CompletedRunAdCounter(new Config());
            var first = new Session();
            var backend = new Backend();
            using (var old = new BetweenRunAds(first, counter, backend, new Errors()))
            {
                old.Initialize();
                first.Finish(RunOutcome.Victory);
            }
            first.Restart();
            first.Finish(RunOutcome.Defeat);
            var second = new Session();
            using var next = new BetweenRunAds(second, counter, backend, new Errors());
            next.Initialize();
            second.Finish(RunOutcome.Defeat);
            next.BeforeReplayAsync(default).GetAwaiter().GetResult();
            Assert.That(backend.Shows, Is.EqualTo(1));
        }

        [Test]
        public void InitialTerminalSnapshotAndAbandonment_DoNotCount()
        {
            var counter = new CompletedRunAdCounter(new Config());
            var session = new Session();
            session.Finish(RunOutcome.Defeat);
            using (var old = new BetweenRunAds(session, counter, new Backend(), new Errors()))
            {
                old.Initialize();
            }
            using (var abandoned = new BetweenRunAds(new Session(), counter, new Backend(), new Errors()))
            {
                abandoned.Initialize();
            }
            Assert.That(counter.CompleteRun(), Is.False);
        }

        [Test]
        public void BackendAndDiagnosticFailures_AreContainedButCancellationPropagates()
        {
            var session = new Session();
            var backend = new Backend { Throw = true };
            using var observer = new BetweenRunAds(
                session,
                new CompletedRunAdCounter(new Config { RunsBetweenInterstitials = 1 }),
                backend,
                new Errors { Throw = true });
            observer.Initialize();
            session.Finish(RunOutcome.Defeat);
            Assert.DoesNotThrow(() => observer.BeforeReplayAsync(default).GetAwaiter().GetResult());
            using var cancel = new CancellationTokenSource();
            cancel.Cancel();
            Assert.Throws<OperationCanceledException>(() => observer.BeforeReplayAsync(cancel.Token).GetAwaiter().GetResult());
        }

        internal sealed class Config : IAdvertisingConfig
        {
            public bool Enabled { get; set; } = true;
            public int RunsBetweenInterstitials { get; set; } = 2;
        }

        internal sealed class Session : IGameSession
        {
            public readonly ObservableValue<RunState> Value = new(RunState.Playing);
            public int Restarts;
            public bool IsPaused => false;
            public IObservableValue<RunState> State => Value;
            public void Pause() { }
            public void Resume() { }
            public void Restart()
            {
                Restarts++;
                Value.Value = RunState.Playing;
            }
            public void Finish(RunOutcome outcome)
            {
                var result = new RunResult(outcome, 10, 1, 2);
                Value.Value = RunState.Ending(result);
                Value.Value = RunState.Ended(result);
            }
        }

        internal sealed class Backend : IInterstitialAds
        {
            public int Preloads;
            public int Shows;
            public bool Throw;
            public void Preload() => Preloads++;
            public UniTask ShowIfReadyAsync(CancellationToken cancellationToken)
            {
                Shows++;
                if (Throw) throw new InvalidOperationException("show failed");
                return UniTask.CompletedTask;
            }
        }

        internal sealed class Errors : IErrorLog
        {
            public int Count;
            public bool Throw;
            public void Report(Exception failure, string context)
            {
                Count++;
                if (Throw) throw new InvalidOperationException("log failed");
            }
        }
    }
}