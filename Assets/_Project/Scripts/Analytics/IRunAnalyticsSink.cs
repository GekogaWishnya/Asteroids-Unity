using Asteroids.Core;

namespace Asteroids.Analytics
{
    public interface IRunAnalyticsSink
    {
        void Started(string levelName, string worldId, bool isReplay);
        void Ended(string levelName, string worldId, RunResult result, double durationSeconds);
    }
}