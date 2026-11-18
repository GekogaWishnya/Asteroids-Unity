using System;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Weapons.Projectiles;
using Zenject;

namespace Asteroids.Weapons.Components
{
    public sealed class ProjectileWeaponFactory : WeaponFactory<ProjectileWeaponDefinition>
    {
        private readonly ISimulationLoop _loop;
        private readonly IWeaponConfiguration _weaponConfiguration;
        private readonly IWrapRegistry _wrap;
        private readonly IDamageRegistry _damageRegistry;
        private readonly IProjectileRegistry _projectiles;
        private readonly IInstantiator _instantiator;

        /// <param name="weaponConfiguration">Startup weapon configuration. Null uses the definition values.</param>
        /// <exception cref="ArgumentNullException">A required service is null.</exception>
        public ProjectileWeaponFactory(
            ISimulationLoop loop,
            IWrapRegistry wrap,
            IDamageRegistry damageRegistry,
            IProjectileRegistry projectiles,
            IInstantiator instantiator,
            [InjectOptional] IWeaponConfiguration weaponConfiguration = null)
        {
            _weaponConfiguration = weaponConfiguration;
            _loop = loop ?? throw new ArgumentNullException(nameof(loop));
            _wrap = wrap ?? throw new ArgumentNullException(nameof(wrap));
            _damageRegistry = damageRegistry ?? throw new ArgumentNullException(nameof(damageRegistry));
            _projectiles = projectiles ?? throw new ArgumentNullException(nameof(projectiles));
            _instantiator = instantiator ?? throw new ArgumentNullException(nameof(instantiator));
        }

        protected override IWeapon Create(ProjectileWeaponDefinition definition)
        {
            var config = _weaponConfiguration?.ProjectileFor(definition.name) ?? definition;
            ConfigValidation.ThrowIfInvalid("Projectile configuration",
                ProjectileWeaponConfigValidator.Validate(config));

            if (!definition.ProjectilePrefab)
                throw new InvalidOperationException($"Projectile weapon '{definition.name}' has no projectile prefab.");

            var views = new PrefabProjectileViewFactory(_instantiator, definition);
            var pool = new ProjectilePool(config, views, _loop, _wrap, _damageRegistry, _projectiles);

            pool.Prewarm();
            return new ProjectileWeapon(config, _loop, pool);
        }
    }
}