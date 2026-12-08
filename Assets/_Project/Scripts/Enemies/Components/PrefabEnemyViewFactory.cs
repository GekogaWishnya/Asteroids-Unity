using System;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Pooling.Components;
using UnityEngine;
using Zenject;

namespace Asteroids.Enemies.Components
{
    /// <summary>
    /// Makes enemy objects from prefabs through the container, so their components are injected.
    /// New objects are placed under an inactive root and are not awake until they are shown.
    /// The prefab must have a component implementing <see cref="IEntityProvider"/>.
    /// </summary>
    public sealed class PrefabEnemyViewFactory : IEnemyViewFactory
    {
        private readonly IInstantiator _instantiator;
        private readonly EnemyPrefabCatalog _prefabs;
        private readonly PoolRoots _roots = new("Enemy pool (idle)", "Enemies");

        public PrefabEnemyViewFactory(IInstantiator instantiator, EnemyPrefabCatalog prefabs)
        {
            _instantiator = instantiator ?? throw new ArgumentNullException(nameof(instantiator));
            _prefabs = prefabs ?? throw new ArgumentNullException(nameof(prefabs));
        }

        public IPooledView Create(EnemyTypeId type)
        {
            var prefab = _prefabs.Get(type);
            _roots.EnsureCreated();

            var instance = _instantiator.InstantiatePrefab(prefab, _roots.Idle);
            if (instance.TryGetComponent<IEntityProvider>(out var provider))
                return new PooledObjectView(instance.transform, provider.Entity, _roots.Idle, _roots.Active);

            UnityEngine.Object.Destroy(instance);
            throw new InvalidOperationException(
                $"The prefab of enemy type '{type}' needs a component implementing " +
                $"{nameof(IEntityProvider)} (add EntityComponent).");
        }
    }
}