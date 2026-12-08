using System;
using Asteroids.Core;
using Asteroids.Pooling.Components;
using Asteroids.Weapons.Projectiles;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace Asteroids.Weapons.Components
{
    /// <summary>
    /// Makes the projectile objects of one weapon from its prefab through the container so their components
    /// are injected. New objects are placed under an inactive root and are not awake until they are shown.
    /// The prefab is read from the definition on every call, so a changed prefab applies to every object made
    /// after the change.
    /// </summary>
    public sealed class PrefabProjectileViewFactory : IProjectileViewFactory
    {
        private readonly IInstantiator _instantiator;
        private readonly ProjectileWeaponDefinition _definition;
        private readonly PoolRoots _roots;

        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        public PrefabProjectileViewFactory(IInstantiator instantiator, ProjectileWeaponDefinition definition)
        {
            _instantiator = instantiator ?? throw new ArgumentNullException(nameof(instantiator));
            _definition = definition ? definition : throw new ArgumentNullException(nameof(definition));
            _roots = new PoolRoots(
                $"Projectile pool of {_definition.name} (idle)",
                $"Projectiles of {_definition.name}");
        }

        /// <exception cref="InvalidOperationException">
        /// The definition has no prefab or the prefab has no component implementing <see cref="IEntityProvider"/>.
        /// </exception>
        public IPooledView Create()
        {
            var prefab = _definition.ProjectilePrefab;
            if (!prefab)
                throw new InvalidOperationException(
                    $"Projectile weapon '{_definition.name}' has no projectile prefab.");

            _roots.EnsureCreated();

            var instance = _instantiator.InstantiatePrefab(prefab, _roots.Idle);
            if (instance.TryGetComponent<IEntityProvider>(out var provider))
                return new PooledObjectView(instance.transform, provider.Entity, _roots.Idle, _roots.Active);

            Object.Destroy(instance);
            throw new InvalidOperationException(
                $"The projectile prefab '{prefab.name}' of weapon '{_definition.name}' needs a component " +
                $"implementing {nameof(IEntityProvider)} (add EntityComponent).");
        }
    }
}