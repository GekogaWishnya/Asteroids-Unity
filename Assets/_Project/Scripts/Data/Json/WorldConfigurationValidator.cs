using System.Collections.Generic;
using Asteroids.Core.IConfigs;

namespace Asteroids.Data.Json
{
    internal static class WorldConfigurationValidator
    {
        public static void ValidateWorld(WorldConfiguration world, string worldFile)
        {
            var problems = new List<string>();

            if (world.ReferenceWidth < 2 || world.ReferenceWidth % 2 != 0)
                problems.Add("ReferenceWidth must be an even integer at least 2.");
            if (world.ReferenceHeight < 2 || world.ReferenceHeight % 2 != 0)
                problems.Add("ReferenceHeight must be an even integer at least 2.");
            if (world.PixelsPerUnit <= 0)
                problems.Add("PixelsPerUnit must be positive.");

            problems.AddRange(SpawnEntryConfigValidator.Validate(world));
            ConfigValidation.ThrowIfInvalid(worldFile, problems);
        }
    }
}