using System;
using System.Collections.Generic;
using System.Linq;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Data;
using Asteroids.Data.Json;
using Asteroids.Enemies.Components;
using Asteroids.Weapons.Components;
using UnityEngine;
using SimulatedApplication = UnityEngine.Device.Application;

namespace Asteroids.Installers
{
    /// <summary>Loads and validates the configuration needed to compose a gameplay scene.</summary>
    internal sealed class GameplayPreparation
    {
        private GameplayPreparation(JsonGameConfiguration configuration, WorldConfig world, ControlMode controlMode,
            IAsteroidConfig asteroids, IUfoConfig ufos, EnemyPrefabCatalog enemyPrefabs, IEffectsConfig effects)
        {
            Configuration = configuration;
            World = world;
            ControlMode = controlMode;
            Asteroids = asteroids;
            Ufos = ufos;
            EnemyPrefabs = enemyPrefabs;
            Effects = effects;
        }

        public JsonGameConfiguration Configuration { get; }
        public WorldConfig World { get; }
        public ControlMode ControlMode { get; }
        public IAsteroidConfig Asteroids { get; }
        public IUfoConfig Ufos { get; }
        public EnemyPrefabCatalog EnemyPrefabs { get; }
        public IEffectsConfig Effects { get; }

        /// <exception cref="InvalidOperationException">
        /// Required scene references or configuration are invalid.
        /// </exception>
        public static GameplayPreparation Prepare(ShipHealthConfig shipHealth, HudConfig hudConfig,
            LevelConfig levelConfig, ShipLoadoutDefinition shipLoadout, RunEndConfig runEndConfig,
            string installerName)
        {
            Require(shipHealth, nameof(shipHealth), installerName);
            Require(hudConfig, nameof(hudConfig), installerName);
            Require(levelConfig, nameof(levelConfig), installerName);
            Require(runEndConfig, nameof(runEndConfig), installerName);
            Require(levelConfig.World, nameof(levelConfig.World), installerName);

            var worldConfig = levelConfig.World;
            var enemyCatalog = Resources.LoadAll<EnemyTypeDefinition>("EnemyDefinitions");
            var weapons = Resources.LoadAll<WeaponDefinition>("WeaponDefinitions");
            var configuration = JsonGameConfigurationLoader.LoadResources(
                worldConfig.WorldId, enemyCatalog,
                weapons.OfType<ProjectileWeaponDefinition>().Select(weapon => weapon.name),
                weapons.OfType<LaserWeaponDefinition>().Select(weapon => weapon.name));
            ValidateLoadout(shipLoadout, configuration.Player, weapons);

            var enemyTypes = SelectConfiguredEnemies(configuration.Enemies, enemyCatalog);
            ValidateWaveEnemies(levelConfig, enemyTypes);

            var controlMode = SimulatedApplication.isMobilePlatform ? ControlMode.Touch : ControlMode.Desktop;
            var asteroids = new AsteroidConfig(configuration.Enemies.Asteroids);
            var ufos = new UfoConfig(configuration.Enemies.Ufos);
            var enemyPrefabs = new EnemyPrefabCatalog(
                enemyTypes.Select(type => new KeyValuePair<EnemyTypeId, GameObject>(type.Id, type.Prefab)));
            var effects = new EffectsConfig(shipHealth.Effects, enemyTypes);

            return new GameplayPreparation(
                configuration, worldConfig, controlMode, asteroids, ufos, enemyPrefabs, effects);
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

        private static void ValidateWaveEnemies(LevelConfig levelConfig, EnemyTypeDefinition[] enemyTypes)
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

        private static void ValidateLoadout(ShipLoadoutDefinition shipLoadout,
            PlayerConfiguration configuration, WeaponDefinition[] weapons)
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
                default:
                    throw new InvalidOperationException(
                        $"Loadout weapon '{weapon.name}' has unsupported type '{weapon.GetType().Name}'.");
            }
        }

        /// <exception cref="InvalidOperationException">The field is not assigned.</exception>
        private static void Require(UnityEngine.Object value, string field, string installerName)
        {
            if (!value)
                throw new InvalidOperationException(
                    $"{nameof(GameplayInstaller)} on '{installerName}': '{field}' is not assigned.");
        }
    }
}