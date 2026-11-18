using Asteroids.Core.IConfigs;
using Newtonsoft.Json;
using UnityEngine;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class WorldConfiguration : IWorldLayout, ISpawnEntryConfig
    {
        [JsonProperty(Required = Required.Always)]
        public int ReferenceWidth { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int ReferenceHeight { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public int PixelsPerUnit { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float SpawnMargin { get; private set; }

        [JsonProperty(Required = Required.Always)]
        public float MaxEnteringSeconds { get; private set; }

        public Vector2Int GameplayAreaResolution => new(ReferenceWidth, ReferenceHeight);
    }
}