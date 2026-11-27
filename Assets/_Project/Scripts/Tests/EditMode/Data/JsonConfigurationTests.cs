using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Asteroids.Core.IConfigs;
using Asteroids.Data.Json;
using Asteroids.Weapons.Components;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Asteroids.Data.Tests
{
    public sealed class JsonConfigurationTests
    {
        private const string ConfigAssetRoot = "Assets/_Project/Resources/PureScriptableObjects";
        private const string DefaultLevelPath = ConfigAssetRoot + "/Level/DefaultLevel.asset";

        private static string Read(string file) => File.ReadAllText(
            Path.Combine(Application.dataPath, "_Project/Scripts/Tests/EditMode/Data/ConfigurationFixtures",
                file == "Worlds/default.json" ? "world.json" : file));

        private static readonly string[] ProjectileIds = { "DefaultProjectileWeapon" };
        private static readonly string[] LaserIds = { "DefaultLaserWeapon" };

        private static EnemyTypeDefinition[] Catalog => new[]
        {
            AssetDatabase.LoadAssetAtPath<EnemyTypeDefinition>("Assets/_Project/Resources/EnemyDefinitions/AsteroidBig.asset"),
            AssetDatabase.LoadAssetAtPath<EnemyTypeDefinition>("Assets/_Project/Resources/EnemyDefinitions/AsteroidMedium.asset"),
            AssetDatabase.LoadAssetAtPath<EnemyTypeDefinition>("Assets/_Project/Resources/EnemyDefinitions/AsteroidSmall.asset"),
            AssetDatabase.LoadAssetAtPath<EnemyTypeDefinition>("Assets/_Project/Resources/EnemyDefinitions/Ufo.asset")
        };

        private static JsonGameConfiguration Load(string file, Func<string, string> change) =>
            JsonGameConfigurationLoader.Load("default", name => name == file ? change(Read(name)) : Read(name), Catalog, ProjectileIds, LaserIds);

        [Test]
        public void BundledConfigurationMatchesDiscoveredDefinitions()
        {
            var enemies = Resources.LoadAll<EnemyTypeDefinition>("EnemyDefinitions");
            var weapons = Resources.LoadAll<WeaponDefinition>("WeaponDefinitions");
            Assert.DoesNotThrow(() => JsonGameConfigurationLoader.LoadResources("default",
                enemies,
                weapons.OfType<ProjectileWeaponDefinition>().Select(weapon => weapon.name),
                weapons.OfType<LaserWeaponDefinition>().Select(weapon => weapon.name)));
        }

        [Test]
        public void CatalogAcceptsSplitTargetsWithoutAssetLinksAndUnusedDefinitions()
        {
            var assets = new TestAssets();
            try
            {
                var catalog = new EnemyTypeDefinition[]
                {
                    assets.Asteroid("AsteroidBig"), assets.Asteroid("AsteroidMedium"),
                    assets.Asteroid("AsteroidSmall"), assets.Ufo("Ufo"), assets.Asteroid("Unused")
                };
                Assert.DoesNotThrow(() => JsonGameConfigurationLoader.Load("default", Read, catalog, ProjectileIds, LaserIds));
            }
            finally
            {
                assets.DestroyAll();
            }
        }

        [Test]
        public void DesignerEditReachesContractsWithoutChangingAssets()
        {
            const string assetPath = ConfigAssetRoot + "/Player/DefaultShipHealth.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ShipHealthConfig>(assetPath);
            Assert.That(asset, Is.Not.Null, assetPath);
            var original = asset.MaxHealth;
            var configuration = Load("player.json", json => json.Replace("\"MaxHealth\": 3", "\"MaxHealth\": 7"));
            Assert.That(((IShipHealthConfig)configuration.Player).MaxHealth, Is.EqualTo(7));
            Assert.That(asset.MaxHealth, Is.EqualTo(original));
        }

        [Test]
        public void DesignerEditReachesTheTouchDeadZone()
        {
            var configuration = Load("player.json", json => json.Replace("\"StickDeadZone\": 0.15", "\"StickDeadZone\": 0.5"));
            Assert.That(configuration.Player.StickDeadZone, Is.EqualTo(0.5f));
        }

        [TestCase("-0.1")]
        [TestCase("1")]
        [TestCase("\"NaN\"")]
        [TestCase("\"Infinity\"")]
        [TestCase("null")]
        public void InvalidTouchDeadZoneNamesItsSourceAndField(string value)
        {
            var error = Assert.Throws<InvalidOperationException>(() => Load("player.json",
                json => json.Replace("\"StickDeadZone\": 0.15", "\"StickDeadZone\": " + value)));
            Assert.That(error.Message, Does.Contain("player.json"));
            Assert.That(error.Message, Does.Contain("StickDeadZone"));
        }

        [Test]
        public void MissingTouchDeadZoneStopsLoading()
        {
            var error = Assert.Throws<InvalidOperationException>(() => Load("player.json",
                json => json.Replace("  \"StickDeadZone\": 0.15,", "")));
            Assert.That(error.Message, Does.Contain("StickDeadZone"));
            Assert.That(error.Message, Does.Contain("player.json"));
        }

        [TestCase("{ broken")]
        [TestCase("null")]
        [TestCase("{}")]
        public void MalformedOrIncompleteFileNamesItsSource(string json)
        {
            var error = Assert.Throws<InvalidOperationException>(() => Load("player.json", _ => json));
            Assert.That(error.Message, Does.Contain("player.json"));
        }

        [TestCase("\"MaxHealth\": 3", "\"MaxHealth\": 0")]
        [TestCase("\"MaxHealth\": 3", "\"TypoHealth\": 3")]
        [TestCase("\"MaxHealth\": 3", "\"$type\": \"Unexpected\", \"MaxHealth\": 3")]
        [TestCase("\"MaxHealth\": 3", "\"MaxHealth\": 3, \"MaxHealth\": 4")]
        [TestCase("\"MaxHealth\": 3", "\"MaxHealth\": 3, \"maxHealth\": 4")]
        [TestCase("\"Id\": \"DefaultLaserWeapon\"", "\"Id\": \"DefaultLaserWeapon\", \"id\": \"Other\"")]
        [TestCase("\"MaxSpeed\": 16.5", "\"MaxSpeed\": \"NaN\"")]
        public void InvalidPlayerDataStopsLoading(string before, string after)
        {
            Assert.Throws<InvalidOperationException>(() => Load("player.json", json => json.Replace(before, after)));
        }

        [Test]
        public void MissingFileNamesItsSource()
        {
            var error = Assert.Throws<InvalidOperationException>(() => JsonGameConfigurationLoader.Load("default", _ => throw new FileNotFoundException(), Catalog, ProjectileIds, LaserIds));
            Assert.That(error.Message, Does.Contain("player.json"));
        }

        [Test]
        public void MissingEnemyAndUnknownWeaponAreRejected()
        {
            var configuration = JsonGameConfigurationLoader.Load("default", Read, Catalog, ProjectileIds, LaserIds);
            Assert.Throws<InvalidOperationException>(() => JsonGameConfigurationLoader.Load("default", Read, Array.Empty<EnemyTypeDefinition>(), ProjectileIds, LaserIds));
            Assert.Throws<InvalidOperationException>(() => configuration.Player.LaserFor("Unknown"));
        }

        [Test]
        public void EveryConfiguredWeaponMustExistInItsCatalog()
        {
            var error = Assert.Throws<InvalidOperationException>(() =>
                JsonGameConfigurationLoader.Load("default", Read, Catalog, ProjectileIds, Array.Empty<string>()));
            Assert.That(error.Message, Does.Contain("player.json").And.Contain("Laser.Id"));

            error = Assert.Throws<InvalidOperationException>(() =>
                JsonGameConfigurationLoader.Load("default", Read, Catalog,
                    new[] { "DefaultProjectileWeapon", "DefaultProjectileWeapon" }, LaserIds));
            Assert.That(error.Message, Does.Contain("duplicate").And.Contain("Projectile"));
        }

        [Test]
        public void LoadedEnemyListsCannotBeChanged()
        {
            var configuration = JsonGameConfigurationLoader.Load("default", Read, Catalog, ProjectileIds, LaserIds);
            var asteroids = (IList<AsteroidConfiguration>)configuration.Enemies.Asteroids;
            var ufos = (IList<UfoConfiguration>)configuration.Enemies.Ufos;

            Assert.Throws<NotSupportedException>(() => asteroids[0] = null);
            Assert.Throws<NotSupportedException>(() => ufos.Clear());
            Assert.That(configuration.Enemies.Asteroids[0], Is.Not.Null);
        }

        [Test]
        public void LoadingRejectsEnemyAssetsOfTheWrongKind()
        {
            var assets = new TestAssets();
            try
            {
                var catalog = new EnemyTypeDefinition[]
                {
                    assets.Ufo("AsteroidBig"), assets.Asteroid("AsteroidMedium"),
                    assets.Asteroid("AsteroidSmall"), assets.Ufo("Ufo")
                };
                var error = Assert.Throws<InvalidOperationException>(() =>
                    JsonGameConfigurationLoader.Load("default", Read, catalog, ProjectileIds, LaserIds));
                Assert.That(error.Message, Does.Contain("AsteroidBig").And.Contain("enemies.json"));
            }
            finally
            {
                assets.DestroyAll();
            }
        }

        [Test]
        public void DuplicateEnemyAndMissingSplitChildAreRejected()
        {
            Assert.Throws<InvalidOperationException>(() => Load("enemies.json", json => json.Replace("\"Id\": \"Ufo\"", "\"Id\": \"AsteroidBig\"")));
            Assert.Throws<InvalidOperationException>(() => Load("enemies.json", json => json.Replace("\"ChildId\": \"AsteroidSmall\"", "\"ChildId\": \"Missing\"")));
        }

        [Test]
        public void InvalidWorldDimensionsAreRejected()
        {
            Assert.Throws<InvalidOperationException>(() => Load("Worlds/default.json", json => json.Replace("\"ReferenceWidth\": 256", "\"ReferenceWidth\": 3")));
        }

        [Test]
        public void SelectedWorldLoadsItsOwnSettings()
        {
            string ReadWorld(string name) => name switch
            {
                "Worlds/first.json" => Read("Worlds/default.json"),
                "Worlds/second.json" => Read("Worlds/default.json").Replace("\"ReferenceWidth\": 256", "\"ReferenceWidth\": 512"),
                _ => Read(name)
            };

            var first = JsonGameConfigurationLoader.Load("first", ReadWorld, Catalog, ProjectileIds, LaserIds);
            var second = JsonGameConfigurationLoader.Load("second", ReadWorld, Catalog, ProjectileIds, LaserIds);

            Assert.That(first.World.GameplayAreaResolution.x, Is.EqualTo(256));
            Assert.That(second.World.GameplayAreaResolution.x, Is.EqualTo(512));
            Assert.That(first.World.GameplayAreaResolution.x, Is.EqualTo(256));
        }

        [TestCase("")]
        [TestCase("../world")]
        [TestCase("world name")]
        public void InvalidWorldIdIsRejected(string id) =>
            Assert.Throws<ArgumentException>(() => JsonGameConfigurationLoader.Load(id, Read, Catalog, ProjectileIds, LaserIds));

        [Test]
        public void MissingWorldNamesTheSelectedFile()
        {
            var error = Assert.Throws<InvalidOperationException>(() => JsonGameConfigurationLoader.Load("missing", Read, Catalog, ProjectileIds, LaserIds));
            Assert.That(error.Message, Does.Contain("Worlds/missing.json"));
        }

        [Test]
        public void DefaultLevelSelectsItsWorld()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelConfig>(DefaultLevelPath);
            Assert.That(level, Is.Not.Null, DefaultLevelPath);
            Assert.That(level.World, Is.Not.Null);
            Assert.DoesNotThrow(() => JsonGameConfigurationLoader.LoadResources(level.World.WorldId, Catalog, ProjectileIds, LaserIds));
        }

        [Test]
        public void LevelsCanSelectDifferentWorldAssets()
        {
            var assets = new TestAssets();
            LevelConfig level = null;
            try
            {
                var first = assets.Create<WorldConfig>("first");
                var second = assets.Create<WorldConfig>("second");
                var template = AssetDatabase.LoadAssetAtPath<LevelConfig>(DefaultLevelPath);
                Assert.That(template, Is.Not.Null, DefaultLevelPath);
                level = UnityEngine.Object.Instantiate(template);
                var serialized = new SerializedObject(level);
                serialized.FindProperty("world").objectReferenceValue = first;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(level.World, Is.SameAs(first));

                serialized.FindProperty("world").objectReferenceValue = second;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(level.World, Is.SameAs(second));
            }
            finally
            {
                if (level) UnityEngine.Object.DestroyImmediate(level);
                assets.DestroyAll();
            }
        }
    }
}
