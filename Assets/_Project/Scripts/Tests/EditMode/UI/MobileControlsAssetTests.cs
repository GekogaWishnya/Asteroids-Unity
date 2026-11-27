using System.Linq;
using Asteroids.UI.Components;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Asteroids.UI.Tests
{
    [TestFixture]
    public sealed class MobileControlsAssetTests
    {
        private const string GameplayScene = "Assets/_Project/Scenes/GameplayScene.unity";
        private const string MainMenuScene = "Assets/_Project/Scenes/MainMenuScene.unity";
        private const string MobileControlsPrefab = "Assets/_Project/Prefabs/UI/MobileControlsCanvas.prefab";
        private const string MenuButtonPrefab = "Assets/_Project/Prefabs/UI/MenuButton.prefab";
        private const string RunEndPrefab = "Assets/_Project/Prefabs/UI/RunEndCanvas.prefab";

        [Test]
        public void MainMenuButtons_UseTheSharedPrefabAndKeepTheirActions()
        {
            WithScene(MainMenuScene, scene =>
            {
                var screen = ComponentsIn<MainMenuScreen>(scene).Single();
                var buttons = screen.GetComponentsInChildren<Button>(true);
                Assert.That(buttons, Has.Length.EqualTo(2));
                AssertMenuButton(buttons.Single(button => button.name == "Play"), "PLAY");
                AssertMenuButton(buttons.Single(button => button.name == "Quit"), "QUIT");

                foreach (var button in buttons)
                {
                    Assert.That(button.onClick.GetPersistentEventCount(), Is.EqualTo(1));
                    Assert.That(button.onClick.GetPersistentTarget(0), Is.SameAs(screen));
                    Assert.That(button.onClick.GetPersistentMethodName(0), Is.EqualTo(button.name));
                }

                var eventSystem = ComponentsIn<EventSystem>(scene).Single();
                Assert.That(eventSystem.firstSelectedGameObject.name, Is.EqualTo("Play"));
            });
        }

        [Test]
        public void RunEndButtons_UseTheSharedPrefabAndKeepTheirScreenReferences()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RunEndPrefab);
            Assert.That(prefab, Is.Not.Null);
            var screen = prefab.GetComponent<RunEndScreen>();
            Assert.That(screen, Is.Not.Null);
            var replay = Reference(screen, "replayButton") as Button;
            var mainMenu = Reference(screen, "mainMenuButton") as Button;
            AssertMenuButton(replay, "REPLAY");
            AssertMenuButton(mainMenu, "MAIN MENU");
            Assert.That(prefab.GetComponentsInChildren<Button>(true), Has.Length.EqualTo(2));
            Assert.That(replay.onClick.GetPersistentEventCount(), Is.Zero);
            Assert.That(mainMenu.onClick.GetPersistentEventCount(), Is.Zero);
        }

        [Test]
        public void MobileControlsPrefab_HasEveryRequiredReference()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MobileControlsPrefab);
            Assert.That(prefab, Is.Not.Null);

            var hud = prefab.GetComponent<MobileControlsHud>();
            Assert.That(hud, Is.Not.Null);
            AssertReference(hud, "safeArea");
            AssertReference(hud, "stick");
            AssertReference(hud, "primaryFire");
            AssertReference(hud, "alternateFire");
            Assert.That(prefab.GetComponent<Canvas>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Not.Null);
        }

        [Test]
        public void GameplayScene_ContainsTheMobileHudAndConfiguredInputModule()
        {
            WithScene(GameplayScene, scene =>
            {
                Assert.That(ComponentsIn<MobileControlsHud>(scene), Has.Length.EqualTo(1));
                var toggle = ComponentsIn<InputModuleSchemeToggle>(scene).Single();
                var module = Reference(toggle, "module") as StandaloneInputModule;
                Assert.That(module, Is.Not.Null);
                Assert.That(module.GetComponent<EventSystem>(), Is.Not.Null);
            });
        }

        [Test]
        public void MainMenuScene_ProvidesItsColocatedInputModule()
        {
            WithScene(MainMenuScene, scene =>
            {
                var screen = ComponentsIn<MainMenuScreen>(scene).Single();
                var module = Reference(screen, "inputModule") as StandaloneInputModule;
                Assert.That(module, Is.Not.Null);
                Assert.That(module.GetComponent<EventSystem>(), Is.Not.Null);
            });
        }

        private static T[] ComponentsIn<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .ToArray();

        private static void AssertReference(Object target, string property) =>
            Assert.That(Reference(target, property), Is.Not.Null, $"'{property}' is not assigned.");

        private static void AssertMenuButton(Button button, string label)
        {
            Assert.That(button, Is.Not.Null);
            var source = PrefabUtility.GetCorrespondingObjectFromSource(button);
            Assert.That(source, Is.Not.Null, $"'{button.name}' is not a prefab instance.");
            Assert.That(AssetDatabase.GetAssetPath(source), Is.EqualTo(MenuButtonPrefab));
            Assert.That(button.GetComponentInChildren<TMP_Text>().text, Is.EqualTo(label));
            Assert.That(button.targetGraphic, Is.SameAs(button.GetComponent<Image>()));
            Assert.That(button.colors, Is.EqualTo(source.colors));
            Assert.That(button.GetComponent<Image>().sprite, Is.SameAs(source.GetComponent<Image>().sprite));
        }

        private static Object Reference(Object target, string property) =>
            new SerializedObject(target).FindProperty(property).objectReferenceValue;

        private static void WithScene(string path, System.Action<Scene> assertion)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            try
            {
                assertion(scene);
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }
    }
}
