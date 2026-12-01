using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Asteroids.Data.Json
{
    internal static class JsonConfigurationReader
    {
        internal static T Deserialize<T>(string json, string file)
        {
            try
            {
                using var reader = new JsonTextReader(new StringReader(json));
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
                    {
                        RejectAmbiguousProperties(item);
                    }

                    break;
                }
            }
        }
    }
}