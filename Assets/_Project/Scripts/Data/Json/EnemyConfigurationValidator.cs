using System;
using System.Collections.Generic;
using System.Linq;
using Asteroids.Core.IConfigs;

namespace Asteroids.Data.Json
{
    internal static class EnemyConfigurationValidator
    {
        public static void ValidateEnemies(EnemyConfiguration enemies)
        {
            var problems = new List<string>();
            foreach (var type in enemies.Asteroids)
            {
                if (type == null || string.IsNullOrWhiteSpace(type.Id))
                    problems.Add("Asteroids contains a missing entry or empty Id.");
                if (type != null && type.ChildId.Length > 0 && string.IsNullOrWhiteSpace(type.ChildId))
                    problems.Add($"Asteroids '{type.Id}': ChildId must be empty or a valid identity.");
            }

            foreach (var type in enemies.Ufos)
            {
                if (type == null || string.IsNullOrWhiteSpace(type.Id))
                    problems.Add("Ufos contains a missing entry or empty Id.");
            }

            ConfigValidation.ThrowIfInvalid("enemies.json", problems);
            problems.AddRange(AsteroidConfigValidator.Validate(new AsteroidConfig(enemies.Asteroids)));
            problems.AddRange(UfoConfigValidator.Validate(new UfoConfig(enemies.Ufos)));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in enemies.Asteroids
                         .Select(t => t.Id)
                         .Concat(enemies.Ufos.Select(t => t.Id)))
            {
                if (!ids.Add(id))
                    problems.Add($"Id '{id}' occurs more than once.");
            }

            ConfigValidation.ThrowIfInvalid("enemies.json", problems);
        }

        public static void ValidateCatalog(EnemyConfiguration enemies, IEnumerable<EnemyTypeDefinition> definitions)
        {
            var expected = new Dictionary<string, EnemyTypeDefinition>(StringComparer.Ordinal);
            var problems = new List<string>();

            foreach (var definition in definitions)
            {
                if (!definition || !definition.Id.IsValid)
                {
                    problems.Add("The enemy catalog contains a missing or unnamed asset.");
                    continue;
                }

                if (!expected.TryAdd(definition.Id.Value, definition))
                    problems.Add($"The enemy catalog contains more than one asset named '{definition.Id}'.");
            }

            foreach (var type in enemies.Asteroids)
            {
                if (!expected.TryGetValue(type.Id, out var asset)
                    || asset is not AsteroidTypeDefinition)
                    problems.Add($"Asteroids Id '{type.Id}' has no matching asteroid asset in the catalog.");
            }

            foreach (var type in enemies.Ufos)
            {
                if (!expected.TryGetValue(type.Id, out var asset) || asset is not UfoTypeDefinition)
                    problems.Add($"Ufos Id '{type.Id}' has no matching UFO asset in the catalog.");
            }

            ConfigValidation.ThrowIfInvalid("enemies.json", problems);
        }
    }
}