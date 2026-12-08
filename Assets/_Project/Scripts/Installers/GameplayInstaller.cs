using System;
using Asteroids.Analytics;
using Asteroids.Advertising;
using Asteroids.Collisions;
using Asteroids.Common;
using Asteroids.Controls;
using Asteroids.Core;
using Asteroids.Core.IConfigs;
using Asteroids.Damage;
using Asteroids.Data;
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

namespace Asteroids.Installers
{
    public sealed class GameplayInstaller : MonoInstaller
    {
        private const int BetweenRunAdsExecutionOrder = -11;
        private const int RunAnalyticsTrackerExecutionOrder = -10;
        private const int RunAnalyticsRegistrationExecutionOrder = -9;

        [SerializeField] private ShipHealthConfig shipHealth;
        [SerializeField] private HudConfig hudConfig;
        [SerializeField] private LevelConfig levelConfig;
        [SerializeField] private ShipLoadoutDefinition shipLoadout;
        [SerializeField] private RunEndConfig runEndConfig;

        public override void InstallBindings()
        {
            var preparation = GameplayPreparation.Prepare(
                shipHealth, hudConfig, levelConfig, shipLoadout, runEndConfig, name);
            var configuration = preparation.Configuration;
            var worldConfig = preparation.World;

            SimulationInstaller.Install(Container);
            ControlsInstaller.Install(Container, preparation.ControlMode, configuration.Player.StickDeadZone);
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
            Container.BindExecutionOrder<BetweenRunAds>(BetweenRunAdsExecutionOrder);

            Container.Bind<RunAnalyticsTracker>().AsSingle()
                .WithArguments(levelConfig.name, worldConfig.WorldId);
            Container.Bind<IInitializable>().To<RunAnalyticsTracker>().FromResolve();
            Container.Bind<IDisposable>().To<RunAnalyticsTracker>().FromResolve();
            Container.BindInterfacesTo<RunAnalyticsRegistration>().AsSingle();
            Container.BindExecutionOrder<RunAnalyticsTracker>(RunAnalyticsTrackerExecutionOrder);
            Container.BindExecutionOrder<RunAnalyticsRegistration>(RunAnalyticsRegistrationExecutionOrder);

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

            Container.Bind<IAsteroidConfig>().FromInstance(preparation.Asteroids);
            Container.Bind<IUfoConfig>().FromInstance(preparation.Ufos);

            Container.Bind<EnemyPrefabCatalog>().FromInstance(preparation.EnemyPrefabs);
            Container.Bind<IEnemyViewFactory>().To<PrefabEnemyViewFactory>().AsSingle();

            Container.Bind<IEffectsConfig>().FromInstance(preparation.Effects);
            Container.Bind<IEffectFactory>().To<PrefabEffectFactory>().AsSingle();
        }
    }
}