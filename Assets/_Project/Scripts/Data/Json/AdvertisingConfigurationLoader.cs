using System;
using Asteroids.Core.IConfigs;
using UnityEngine;

namespace Asteroids.Data.Json
{
    public static class AdvertisingConfigurationLoader
    {
        public static IAdvertisingConfig Load(string json)
        {
            var config = JsonConfigurationReader.Deserialize<AdvertisingConfiguration>(json, "advertising.json");
            if (config.RunsBetweenInterstitials < 1)
                throw new InvalidOperationException("Cannot load 'advertising.json': RunsBetweenInterstitials must be positive.");
            return config;
        }

        public static IAdvertisingConfig LoadResources()
        {
            var asset = Resources.Load<TextAsset>("GameConfiguration/advertising");
            if (!asset)
                throw new InvalidOperationException("Required configuration 'advertising.json' is missing from Resources/GameConfiguration.");
            return Load(asset.text);
        }
    }
}