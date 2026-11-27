using System;
using System.Collections.Generic;
using System.Linq;
using Asteroids.Core.IConfigs;

namespace Asteroids.Data.Json
{
    internal static class PlayerConfigurationValidator
    {
        public static void ValidatePlayer(PlayerConfiguration player)
        {
            var problems = new List<string>();
            Positive("MaxHealth", player.MaxHealth, problems);
            Positive("RamDamage", player.RamDamage, problems);
            Positive("MaxSpeed", player.MaxSpeed, problems);
            NonNegative("Thrust", player.Thrust, problems);
            NonNegative("TurnSpeed", player.TurnSpeed, problems);
            NonNegative("LinearDamping", player.LinearDamping, problems);
            NonNegative("MinKnockbackSpeed", player.MinKnockbackSpeed, problems);
            NonNegative("InvulnerabilitySeconds", player.InvulnerabilitySeconds, problems);
            NonNegative("ControlLossSeconds", player.ControlLossSeconds, problems);
            NonNegative("WaveStartProtectionSeconds", player.WaveStartProtectionSeconds, problems);

            if (!float.IsFinite(player.StickDeadZone) || player.StickDeadZone < 0f || player.StickDeadZone >= 1f)
                problems.Add("StickDeadZone must be finite, at least 0 and less than 1.");

            if (string.IsNullOrWhiteSpace(player.Projectile.Id))
                problems.Add("Projectile.Id must not be empty.");

            if (string.IsNullOrWhiteSpace(player.Laser.Id))
                problems.Add("Laser.Id must not be empty.");

            problems.AddRange(ProjectileWeaponConfigValidator.Validate(player.Projectile)
                .Select(p => "Projectile: " + p));
            problems.AddRange(LaserWeaponConfigValidator.Validate(player.Laser).Select(p => "Laser: " + p));
            ConfigValidation.ThrowIfInvalid("player.json", problems);
        }

        public static void ValidateWeaponCatalog(
            PlayerConfiguration player, IEnumerable<string> projectileIds, IEnumerable<string> laserIds)
        {
            var problems = new List<string>();
            ValidateWeaponIds("Projectile", player.Projectile.Id, projectileIds, problems);
            ValidateWeaponIds("Laser", player.Laser.Id, laserIds, problems);
            if (string.Equals(player.Projectile.Id, player.Laser.Id, StringComparison.Ordinal))
                problems.Add($"Weapon Id '{player.Projectile.Id}' occurs more than once.");
            ConfigValidation.ThrowIfInvalid("player.json", problems);
        }

        private static void ValidateWeaponIds(
            string kind, string configuredId, IEnumerable<string> ids, List<string> problems)
        {
            var catalog = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                    problems.Add($"{kind} catalog contains a missing or unnamed asset.");
                else if (!catalog.Add(id))
                    problems.Add($"{kind} catalog contains duplicate Id '{id}'.");
            }

            if (!catalog.Contains(configuredId))
                problems.Add($"{kind}.Id '{configuredId}' has no matching {kind} asset in the catalog.");
        }

        private static void Positive(string field, float value, List<string> problems)
        {
            if (!float.IsFinite(value) || value <= 0)
                problems.Add($"{field} must be finite and positive.");
        }

        private static void NonNegative(string field, float value, List<string> problems)
        {
            if (!float.IsFinite(value) || value < 0)
                problems.Add($"{field} must be finite and nonnegative.");
        }
    }
}
