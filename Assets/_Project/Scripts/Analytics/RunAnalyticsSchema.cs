namespace Asteroids.Analytics
{
    /// <summary>Event names, parameter keys and values shared by run analytics backends.</summary>
    internal static class RunAnalyticsSchema
    {
        public const string LevelStart = "level_start";
        public const string LevelEnd = "level_end";
        public const string LevelName = "level_name";
        public const string WorldId = "world_id";
        public const string StartSource = "start_source";
        public const string Success = "success";
        public const string Outcome = "outcome";
        public const string Score = "score";
        public const string WavesCleared = "waves_cleared";
        public const string DurationSeconds = "duration_seconds";
        public const string Initial = "initial";
        public const string Replay = "replay";
        public const string True = "true";
        public const string False = "false";
        public const string Victory = "victory";
        public const string Defeat = "defeat";
    }
}