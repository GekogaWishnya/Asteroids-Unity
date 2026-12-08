using Asteroids.Core;
using Zenject;

namespace Asteroids.Enemies
{
    /// <summary>
    /// Binds <see cref="IEnemySpawnerRegistry"/> and the spawners of every kind of enemy.
    /// Requires the host installer to bind <see cref="Asteroids.Core.IConfigs.IAsteroidConfig"/>,
    /// <see cref="Asteroids.Core.IConfigs.IUfoConfig"/>, <see cref="IPlayerTarget"/>,
    /// <see cref="IEnemyViewFactory"/>, <see cref="Asteroids.Common.IRandom"/>,
    /// <see cref="ISimulationLoop"/>, <see cref="IDamageRegistry"/>, <see cref="IScoreSink"/>,
    /// <see cref="Asteroids.Physics.IWorldBounds"/> and <see cref="IKineticBodyRegistry"/> to be bound
    /// by the simulation, collision, damage, scoring, player and world installers and <see cref="SignalBus"/>
    /// to be installed. Declares <see cref="EnemyDamaged"/> and <see cref="EnemyDied"/>.
    /// </summary>
    public sealed class EnemiesInstaller : Installer<EnemiesInstaller>
    {
        public override void InstallBindings()
        {
            Container.DeclareSignal<EnemyDamaged>().OptionalSubscriber();
            Container.DeclareSignal<EnemyDied>().OptionalSubscriber();
            Container.Bind<IEnemyEventSink>().To<SignalBusEnemyEventSink>().AsSingle();

            Container.Bind<AsteroidSpawnerBuilder>().AsSingle();

            Container.Bind<UfoSpawnerBuilder>().AsSingle();

            Container.Bind<IEnemySpawner>()
                .FromMethodMultiple(context => context.Container.Resolve<AsteroidSpawnerBuilder>().Spawners)
                .AsCached();

            Container.Bind<IEnemySpawner>()
                .FromMethodMultiple(context => context.Container.Resolve<UfoSpawnerBuilder>().Spawners)
                .AsCached();

            Container.Bind<IEnemySpawnerRegistry>().To<EnemySpawnerRegistry>().AsSingle();

            Container.Bind<IRestartable>().To<DespawnEnemiesOnRestart>().AsSingle();
        }
    }
}