using System.Globalization;
using System.Threading;
using Asteroids.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Asteroids.Analytics
{
    public sealed class LoggingAnalyticsBackend : IAnalyticsBackend
    {
        public UniTask InitializeAsync(CancellationToken cancellationToken) => UniTask.CompletedTask;

        public void Started(string levelName, string worldId, bool isReplay) =>
            Debug.Log(
                $"{RunAnalyticsSchema.LevelStart} {RunAnalyticsSchema.LevelName}={levelName} " +
                $"{RunAnalyticsSchema.WorldId}={worldId} " +
                $"{RunAnalyticsSchema.StartSource}={(isReplay ? RunAnalyticsSchema.Replay : RunAnalyticsSchema.Initial)}"
            );

        public void Ended(string levelName, string worldId, RunResult result, double durationSeconds)
        {
            var victory = result.Outcome == RunOutcome.Victory;
            var success = victory ? RunAnalyticsSchema.True : RunAnalyticsSchema.False;
            var outcome = victory ? RunAnalyticsSchema.Victory : RunAnalyticsSchema.Defeat;
            var duration = durationSeconds.ToString(CultureInfo.InvariantCulture);

            var message =
                $"{RunAnalyticsSchema.LevelEnd} {RunAnalyticsSchema.LevelName}={levelName} " +
                $"{RunAnalyticsSchema.WorldId}={worldId} " +
                $"{RunAnalyticsSchema.Success}={success} " +
                $"{RunAnalyticsSchema.Outcome}={outcome} " +
                $"{RunAnalyticsSchema.Score}={result.Score} " +
                $"{RunAnalyticsSchema.WavesCleared}={result.WavesCleared} " +
                $"{RunAnalyticsSchema.DurationSeconds}={duration}";

            Debug.Log(message);
        }
    }
}