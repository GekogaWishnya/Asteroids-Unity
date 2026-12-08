using System;
using System.Threading;
using Asteroids.Core;
using Cysharp.Threading.Tasks;

#if UNITY_ANDROID && !UNITY_EDITOR
using Firebase;
using Firebase.Analytics;
#endif

namespace Asteroids.Analytics
{
    /// <summary>Delivers run snapshots to Firebase on Android.</summary>
    public sealed class FirebaseAnalyticsBackend : IAnalyticsBackend
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private FirebaseApp _app;

        public async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            var status = await FirebaseApp.CheckAndFixDependenciesAsync().AsUniTask();
            await UniTask.SwitchToMainThread(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            if (status != DependencyStatus.Available)
                throw new InvalidOperationException($"Firebase dependencies unavailable: {status}.");

            _app = FirebaseApp.DefaultInstance;
        }

        public void Started(string levelName, string worldId, bool isReplay)
        {
            RequireReady();
            FirebaseAnalytics.LogEvent(RunAnalyticsSchema.LevelStart,
                new Parameter(RunAnalyticsSchema.LevelName, levelName),
                new Parameter(RunAnalyticsSchema.WorldId, worldId),
                new Parameter(RunAnalyticsSchema.StartSource,
                    isReplay ? RunAnalyticsSchema.Replay : RunAnalyticsSchema.Initial));
        }

        public void Ended(string levelName, string worldId, RunResult result, double durationSeconds)
        {
            RequireReady();
            var victory = result.Outcome == RunOutcome.Victory;

            FirebaseAnalytics.LogEvent(RunAnalyticsSchema.LevelEnd,
                new Parameter(RunAnalyticsSchema.LevelName, levelName),
                new Parameter(RunAnalyticsSchema.WorldId, worldId),
                new Parameter(RunAnalyticsSchema.Success, victory ? RunAnalyticsSchema.True : RunAnalyticsSchema.False),
                new Parameter(RunAnalyticsSchema.Outcome,
                    victory ? RunAnalyticsSchema.Victory : RunAnalyticsSchema.Defeat),
                new Parameter(RunAnalyticsSchema.Score, (long)result.Score),
                new Parameter(RunAnalyticsSchema.WavesCleared, (long)result.WavesCleared),
                new Parameter(RunAnalyticsSchema.DurationSeconds, durationSeconds));
        }

        private void RequireReady()
        {
            if (_app == null)
                throw new InvalidOperationException("Firebase Analytics has not initialized.");
        }
#else
        public UniTask InitializeAsync(CancellationToken cancellationToken) =>
            UniTask.FromException(
                new PlatformNotSupportedException("Select LoggingAnalyticsBackend in Editor and desktop players."));

        public void Started(string levelName, string worldId, bool isReplay) =>
            throw new PlatformNotSupportedException();

        public void Ended(string levelName, string worldId, RunResult result, double durationSeconds) =>
            throw new PlatformNotSupportedException();
#endif
    }
}