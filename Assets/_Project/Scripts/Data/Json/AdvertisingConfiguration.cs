using System;
using Asteroids.Core.IConfigs;
using Newtonsoft.Json;

namespace Asteroids.Data.Json
{
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class AdvertisingConfiguration : IAdvertisingConfig
    {
        [JsonProperty(Required = Required.Always)]
        public bool Enabled { get; private set; }

        [JsonProperty(Required = Required.Always)]
        [JsonConverter(typeof(IntervalConverter))]
        public int RunsBetweenInterstitials { get; private set; }

        private sealed class IntervalConverter : JsonConverter<int>
        {
            public override int ReadJson(JsonReader reader, Type objectType, int existingValue,
                bool hasExistingValue, JsonSerializer serializer)
            {
                if (reader.TokenType != JsonToken.Integer)
                    throw new JsonSerializationException("RunsBetweenInterstitials must be an integer.");
                return Convert.ToInt32(reader.Value);
            }

            public override void WriteJson(JsonWriter writer, int value, JsonSerializer serializer) => writer.WriteValue(value);
        }
    }
}