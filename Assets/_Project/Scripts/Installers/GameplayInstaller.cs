using System;
using System.Collections.Generic;
using System.Linq;
using Asteroids.Analytics;
using Asteroids.Advertising;
using Asteroids.Collisions;
using Asteroids.Common;
using Asteroids.Controls;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Damage;
using Asteroids.Data;
using Asteroids.Data.Json;
using Asteroids.VFX;
using Asteroids.VFX.Components;
using Asteroids.Enemies;
using Asteroids.Enemies.Components;
using Asteroids.Physics;
using Asteroids.Player;
using Asteroids.Scoring;
using Asteroids.Session;
using Asteroids.Simulation;
using Asteroids.UI;
using Asteroids.Waves;
using Asteroids.Weapons;
using Asteroids.Weapons.Components;
using Asteroids.World;
using UnityEngine;
using Zenject;
using SimulatedApplication = UnityEngine.Device.Application;

namespace Asteroids.Installers
{
    public sealed class GameplayInstaller : MonoInstaller
    {
        [SerializeField] private ShipHealthConfig shipHealth;
        [SerializeField] private HudConfig hudConfig;
        [SerializeField] private LevelConfig levelConfig;
        [SerializeField] private ShipLoadoutDefinition shipLoadout;
        [SerializeField] private RunEndConfig runEndConfig;

        public override void InstallBindings()
        {
            Require(shipHealth, nameof(shipHealth));
            Require(hudConfig, nameof(hudConfig));
            Require(levelConfig, nameof(levelConfig));
            Require(runEndConfig, nameof(runEndConfig));
            Require(levelConfig.World, nameof(levelConfig.World));

            var worldConfig = levelConfig.World;
            var enemyCatalog = Resources.LoadAll<EnemyTypeDefinition>("EnemyDefinitions");
            var weapons = Resources.LoadAll<WeaponDefinition>("WeaponDefinitions");
            var configuration = JsonGameConfigurationLoader.LoadResources(
                worldConfig.WorldId, enemyCatalog,
                weapons.OfType<ProjectileWeaponDefinition>().Select(weapon => weapon.name),
                weapons.OfType<LaserWeaponDefinition>().Select(weapon => weapon.name));
            ValidateLoadout(configuration.Player, weapons);

            var enemyTypes = SelectConfiguredEnemies(configuration.Enemies, enemyCatalog);
            ValidateWaveEnemies(enemyTypes);

            var controlMode = SimulatedApplication.isMobilePlatform ? ControlMode.Touch : ControlMode.Desktop;

            SimulationInstaller.Install(Container);
            ControlsInstaller.Install(Container, controlMode, configuration.Player.StickDeadZone);
            CollisionInstaller.Install(Container);
            DamageInstaller.Install(Container);
            WorldInstaller.Install(Container);
            PlayerInstaller.Install(Container);
            ScoringInstaller.Install(Container);
            UIInstaller.Install(Container);
            EnemiesInstaller.Install(Container);
            WavesInstaller.Install(Container);
            WeaponsInstaller.Install(Container);
            SessionInstaller.Install(Container);
            EffectsInstaller.Install(Container);

            Container.BindInterfacesAndSelfTo<BetweenRunAds>().AsSingle();
            Container.BindExecutionOrder<BetweenRunAds>(-11);

            Container.Bind<RunAnalyticsTracker>().AsSingle()
                .WithArguments(levelConfig.name, worldConfig.WorldId);
            Container.Bind<IInitializable>().To<RunAnalyticsTracker>().FromResolve();
            Container.Bind<IDisposable>().To<RunAnalyticsTracker>().FromResolve();
            Container.BindInterfacesTo<RunAnalyticsRegistration>().AsSingle();
            Container.BindExecutionOrder<RunAnalyticsTracker>(-10);
            Container.BindExecutionOrder<RunAnalyticsRegistration>(-9);

            Container.Bind<PoseViewSync>().AsSingle();
            Container.Bind<IPoseViewRegistry>().To<PoseViewSync>().FromResolve();
            FrameScheduleInstaller.Install(Container);

            Container.Bind<ISimulationTime>().To<UnityTimeSource>().AsSingle();
            Container.Bind<IShipMovementConfig>().FromInstance(configuration.Player);
            Container.Bind<IShipHealthConfig>().FromInstance(configuration.Player);
            Container.Bind<IShipRamConfig>().FromInstance(configuration.Player);
            Container.Bind<IInvulnerabilityConfig>().FromInstance(configuration.Player);
            Container.Bind<IWaveProtectionConfig>().FromInstance(configuration.Player);
            Container.Bind<IControlLossConfig>().FromInstance(configuration.Player);
            Container.Bind<IWorldLayout>().FromInstance(configuration.World);
            Container.Bind<IWorldAppearance>().FromInstance(worldConfig);
            Container.Bind<ISpawnEntryConfig>().FromInstance(configuration.World);
            Container.Bind<IHudLayout>().FromInstance(hudConfig);
            Container.Bind<IScoreHudConfig>().FromInstance(hudConfig);
            Container.Bind<IHealthHudConfig>().FromInstance(hudConfig);
            Container.Bind<ILaserHudConfig>().FromInstance(hudConfig);
            Container.Bind<ITelemetryHudConfig>().FromInstance(hudConfig);
            Container.Bind<ILevelConfig>().FromInstance(levelConfig);
            Container.Bind<IRunEndConfig>().FromInstance(runEndConfig);
            Container.Bind<IRunEndScreenConfig>().FromInstance(runEndConfig);

            Container.Bind<IRandom>().FromInstance(new SystemRandom());
            Container.Bind<IWeaponConfiguration>().FromInstance(configuration.Player);
            ShipLoadoutInstaller.Install(Container, shipLoadout);

            Container.Bind<IAsteroidConfig>()
                .FromInstance(new AsteroidConfig(configuration.Enemies.Asteroids));
            Container.Bind<IUfoConfig>().FromInstance(new UfoConfig(configuration.Enemies.Ufos));

            var enemyPrefabs = enemyTypes.Select(type =>
                new KeyValuePair<EnemyTypeId, GameObject>(type.Id, type.Prefab));
            Container.Bind<EnemyPrefabCatalog>().FromInstance(new EnemyPrefabCatalog(enemyPrefabs));
            Container.Bind<IEnemyViewFactory>().To<PrefabEnemyViewFactory>().AsSingle();

            Container.Bind<IEffectsConfig>().FromInstance(new EffectsConfig(shipHealth.Effects, enemyTypes));
            Container.Bind<IEffectFactory>().To<PrefabEffectFactory>().AsSingle();
        }

        private static EnemyTypeDefinition[] SelectConfiguredEnemies(EnemyConfiguration configuration,
            EnemyTypeDefinition[] enemyCatalog)
        {
            var configuredIds = new HashSet<EnemyTypeId>(
                configuration.Asteroids.Select(type => type.Type)
                    .Concat(configuration.Ufos.Select(type => type.Type)));
            return enemyCatalog
                .Where(type => configuredIds.Contains(type.Id)).ToArray();
        }

        private void ValidateWaveEnemies(EnemyTypeDefinition[] enemyTypes)
        {
            var configured = new HashSet<EnemyTypeDefinition>(enemyTypes);
            foreach (var type in levelConfig.ReferencedTypes)
            {
                if (type && !configured.Contains(type))
                    throw new InvalidOperationException(
                        $"Level '{levelConfig.name}' references enemy '{type.name}' without a matching configured " +
                        $"asset in Resources/EnemyDefinitions and enemies.json.");
            }
        }

        private void ValidateLoadout(PlayerConfiguration configuration, WeaponDefinition[] weapons)
        {
            if (!shipLoadout) return;

            ValidateWeapon(shipLoadout.Primary, configuration, weapons);
            ValidateWeapon(shipLoadout.Alternate, configuration, weapons);
        }

        private static void ValidateWeapon(
            WeaponDefinition weapon, PlayerConfiguration configuration, WeaponDefinition[] weapons)
        {
            if (!weapon) return;

            if (!weapons.Contains(weapon))
                throw new InvalidOperationException(
                    $"Loadout weapon '{weapon.name}' must be in Resources/WeaponDefinitions.");

            switch (weapon)
            {
                case ProjectileWeaponDefinition projectile:
                {
                    configuration.ProjectileFor(weapon.name);
                    if (!projectile.ProjectilePrefab)
                        throw new InvalidOperationException(
                            $"Loadout projectile '{weapon.name}' is missing {nameof(projectile.ProjectilePrefab)}.");
                    break;
                }
                case LaserWeaponDefinition laser:
                {
                    configuration.LaserFor(weapon.name);
                    if (!laser.BeamPrefab)
                        throw new InvalidOperationException(
                            $"Loadout laser '{weapon.name}' is missing {nameof(laser.BeamPrefab)}.");
                    break;
                }
            }
        }

        /// <exception cref="InvalidOperationException">The field is not assigned.</exception>
        private void Require(UnityEngine.Object value, string field)
        {
            if (!value)
                throw new InvalidOperationException(
                    $"{nameof(GameplayInstaller)} on '{name}': '{field}' is not assigned.");
        }
    }
}