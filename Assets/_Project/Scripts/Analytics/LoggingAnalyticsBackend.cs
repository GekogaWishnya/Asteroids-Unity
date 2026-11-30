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
                $"level_start level_name={levelName} " +
                $"world_id={worldId} " +
                $"start_source={(isReplay ? "replay" : "initial")}"
            );

        public void Ended(string levelName, string worldId, RunResult result, double durationSeconds)
        {
            var victory = result.Outcome == RunOutcome.Victory;
            var success = victory ? "true" : "false";
            var outcome = victory ? "victory" : "defeat";
            var duration = durationSeconds.ToString(CultureInfo.InvariantCulture);

            var message =
                $"level_end level_name={levelName} " +
                $"world_id={worldId} " +
                $"success={success} " +
                $"outcome={outcome} " +
                $"score={result.Score} " +
                $"waves_cleared={result.WavesCleared} " +
                $"duration_seconds={duration}";

            Debug.Log(message);
        }
    }
}