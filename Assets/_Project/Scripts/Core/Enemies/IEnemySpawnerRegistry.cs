using Asteroids.Core.IConfigs;

namespace Asteroids.Core
{
    public interface IEnemySpawnerRegistry
    {
        /// <summary>
        /// Enemies that were spawned and have not been destroyed or removed yet. Split children are included.
        /// </summary>
        int AliveCount { get; }

        /// <summary>Is a spawner for <paramref name="type"/> registered.</summary>
        bool CanSpawn(EnemyTypeId type);

        /// <exception cref="System.InvalidOperationException">No spawner is registered for <paramref name="type"/>.</exception>
        void Spawn(EnemyTypeId type);

        /// <summary>Takes every enemy out of play without triggering death events.</summary>
        void DespawnAll();
    }
}