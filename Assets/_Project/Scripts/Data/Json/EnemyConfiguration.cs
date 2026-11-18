using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class EnemyConfiguration
    {
        [JsonProperty("Asteroids", Required = Required.Always)]
        private AsteroidConfiguration[] AsteroidEntries
        {
            set => Asteroids = value == null ? null : Array.AsReadOnly(value);
        }

        [JsonProperty("Ufos", Required = Required.Always)]
        private UfoConfiguration[] UfoEntries
        {
            set => Ufos = value == null ? null : Array.AsReadOnly(value);
        }

        public IReadOnlyList<AsteroidConfiguration> Asteroids { get; private set; }
        public IReadOnlyList<UfoConfiguration> Ufos { get; private set; }
    }
}