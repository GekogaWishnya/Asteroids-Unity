using Asteroids.Data;
using Asteroids.Weapons.Components;
using UnityEditor;
using UnityEngine;

namespace Asteroids.Editor
{
    /// <summary>Shows asset defaults as read-only and directs configuration editing to JSON.</summary>
    public abstract class JsonConfigurationInspector : UnityEditor.Editor
    {
        protected abstract string ConfigurationFile { get; }

        public override void OnInspectorGUI()
        {
            var path = $"Assets/_Project/Resources/GameConfiguration/{ConfigurationFile}.json";
            EditorGUILayout.HelpBox(
                $"Gameplay configuration comes from {ConfigurationFile}.json. " +
                $"Disabled fields are legacy asset defaults, " +
                "not the values loaded from JSON. Edit the JSON file, save it and reload the gameplay scene. " +
                "Prefab and visual settings below remain editable.", MessageType.Info);

            var multipleWorlds = target is WorldConfig && targets.Length > 1;
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            using (new EditorGUI.DisabledScope(!json || multipleWorlds))
            {
                if (GUILayout.Button($"Select {ConfigurationFile}.json"))
                {
                    Selection.activeObject = json;
                    EditorGUIUtility.PingObject(json);
                }

                if (GUILayout.Button($"Open {ConfigurationFile}.json"))
                    AssetDatabase.OpenAsset(json);
            }

            if (!json && !multipleWorlds)
                EditorGUILayout.HelpBox($"Required configuration file is missing: {path}", MessageType.Error);

            if (target is AsteroidTypeDefinition)
                EditorGUILayout.HelpBox(
                    "Splitting is configured by ChildId and ChildCount in enemies.json. " +
                    "The legacy Child Type field is only used by standalone asset-based composition.",
                    MessageType.Info);
            if (target is ShipHealthConfig)
                EditorGUILayout.HelpBox(
                    "Gameplay protection keeps no collision layers. The disabled Kept Layers default" +
                    " below is only used by standalone asset-based composition.", MessageType.Info);

            serializedObject.Update();
            var property = serializedObject.GetIterator();

            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                using (new EditorGUI.DisabledScope(!IsAssetSetting(property.propertyPath)))
                    EditorGUILayout.PropertyField(property, includeChildren: true);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static bool IsAssetSetting(string path) => path is
            "prefab" or "effects" or "worldId" or "backgroundColor" or "projectilePrefab" or "beamPrefab";
    }

    [CustomEditor(typeof(ShipMovementConfig)), CanEditMultipleObjects]
    public sealed class ShipMovementConfigInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "player";
    }

    [CustomEditor(typeof(ShipHealthConfig)), CanEditMultipleObjects]
    public sealed class ShipHealthConfigInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "player";
    }

    [CustomEditor(typeof(WorldConfig)), CanEditMultipleObjects]
    public sealed class WorldConfigInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "Worlds/" + ((WorldConfig)target).WorldId;
    }

    [CustomEditor(typeof(AsteroidTypeDefinition)), CanEditMultipleObjects]
    public sealed class AsteroidTypeInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "enemies";
    }

    [CustomEditor(typeof(UfoTypeDefinition)), CanEditMultipleObjects]
    public sealed class UfoTypeInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "enemies";
    }

    [CustomEditor(typeof(ProjectileWeaponDefinition)), CanEditMultipleObjects]
    public sealed class ProjectileWeaponInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "player";
    }

    [CustomEditor(typeof(LaserWeaponDefinition)), CanEditMultipleObjects]
    public sealed class LaserWeaponInspector : JsonConfigurationInspector
    {
        protected override string ConfigurationFile => "player";
    }
}