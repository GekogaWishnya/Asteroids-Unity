using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Asteroids.Data.Json
{
    /// <summary>Loads configuration and validates its values and asset identities before returning it.</summary>
    public static class JsonGameConfigurationLoader
    {
        /// <param name="worldId">The selected world's filename, without extension.</param>
        /// <param name="read">Reads a JSON file by its path relative to GameConfiguration.</param>
        /// <param name="enemyDefinitions">The available enemy assets.</param>
        /// <param name="projectileIds">Names of the available projectile weapon assets.</param>
        /// <param name="laserIds">Names of the available laser weapon assets.</param>
        /// <exception cref="ArgumentNullException">The reader or a catalog is null.</exception>
        /// <exception cref="ArgumentException">The world ID is invalid.</exception>
        /// <exception cref="InvalidOperationException">A file, its configuration or an asset catalog is invalid.</exception>
        public static JsonGameConfiguration Load(
            string worldId, Func<string, string> read, IEnumerable<EnemyTypeDefinition> enemyDefinitions,
            IEnumerable<string> projectileIds, IEnumerable<string> laserIds)
        {
            if (read == null) throw new ArgumentNullException(nameof(read));
            if (enemyDefinitions == null) throw new ArgumentNullException(nameof(enemyDefinitions));
            if (projectileIds == null) throw new ArgumentNullException(nameof(projectileIds));
            if (laserIds == null) throw new ArgumentNullException(nameof(laserIds));
            ValidateWorldId(worldId);

            var worldFile = $"Worlds/{worldId}.json";
            var player = Read<PlayerConfiguration>(read, "player.json");
            var enemies = Read<EnemyConfiguration>(read, "enemies.json");
            var world = Read<WorldConfiguration>(read, worldFile);

            PlayerConfigurationValidator.ValidatePlayer(player);
            PlayerConfigurationValidator.ValidateWeaponCatalog(player, projectileIds, laserIds);
            EnemyConfigurationValidator.ValidateEnemies(enemies);
            WorldConfigurationValidator.ValidateWorld(world, worldFile);
            EnemyConfigurationValidator.ValidateCatalog(enemies, enemyDefinitions);
            return new JsonGameConfiguration(player, enemies, world);
        }

        public static JsonGameConfiguration LoadResources(
            string worldId, IEnumerable<EnemyTypeDefinition> enemyDefinitions,
            IEnumerable<string> projectileIds, IEnumerable<string> laserIds) =>
            Load(worldId, ReadResource, enemyDefinitions, projectileIds, laserIds);

        private static void ValidateWorldId(string worldId)
        {
            if (string.IsNullOrEmpty(worldId) || worldId.Any(c => !IsWorldIdCharacter(c)))
                throw new ArgumentException(
                    "World ID must contain only letters, digits, hyphens or underscores.", nameof(worldId));
        }

        private static bool IsWorldIdCharacter(char c) =>
            c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_';

        private static string ReadResource(string file)
        {
            var resourcePath = file[..^".json".Length];

            var asset = Resources.Load<TextAsset>("GameConfiguration/" + resourcePath);
            if (!asset)
                throw new InvalidOperationException(
                    $"Required configuration file '{file}' is missing from Resources/GameConfiguration.");

            return asset.text;
        }

        private static T Read<T>(Func<string, string> read, string file)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(read(file)));
                var token = JToken.Load(reader, new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                });

                if (reader.Read())
                    throw new JsonSerializationException("Unexpected content after the root object.");

                RejectAmbiguousProperties(token);
                var result = token.ToObject<T>(JsonSerializer.Create(new JsonSerializerSettings
                {
                    MissingMemberHandling = MissingMemberHandling.Error,
                    MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
                    TypeNameHandling = TypeNameHandling.None
                }));

                return result ?? throw new JsonSerializationException("The root object must not be null.");
            }
            catch (Exception error)
            {
                throw new InvalidOperationException($"Cannot load '{file}': {error.Message}", error);
            }
        }

        private static void RejectAmbiguousProperties(JToken token)
        {
            switch (token)
            {
                case JObject obj:
                {
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var property in obj.Properties())
                    {
                        if (!names.Add(property.Name))
                            throw new JsonSerializationException(
                                $"Duplicate property at '{property.Path}' (names are case-insensitive).");
                        RejectAmbiguousProperties(property.Value);
                    }

                    break;
                }
                case JArray array:
                {
                    foreach (var item in array)
                        RejectAmbiguousProperties(item);

                    break;
                }
            }
        }
    }
}