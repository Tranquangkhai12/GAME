using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tests
{
    public class SceneAuditEditModeTests
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string CreditsScenePath = "Assets/Scenes/Credits.unity";
        private const string ControlScenePath = "Assets/Scenes/control.unity";
        private static readonly string[] SequentialLevelScenePaths =
        {
            "Assets/Scenes/Level_01_Forest.unity",
            "Assets/Scenes/Level_02_Cave.unity",
            "Assets/Scenes/Level_03_Ruins.unity",
            "Assets/Scenes/Level_04_Tower.unity",
            "Assets/Scenes/Level_05_Void.unity",
            "Assets/Scenes/Level_06_Memory.unity",
            "Assets/Scenes/Level_07_Glitch.unity",
            "Assets/Scenes/Level_08_Abyss.unity",
            "Assets/Scenes/Level_09_Final.unity"
        };

        [Test]
        public void MainMenuScene_HasControllerAndButtonReferences()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath);

            Component controller = FindComponent("MainMenuController");
            Assert.NotNull(controller, "MainMenuController is missing from MainMenu.unity.");

            SerializedObject serializedController = new SerializedObject(controller);
            AssertSerializedReference(serializedController, "playButton");
            AssertSerializedReference(serializedController, "settingsButton");
            AssertSerializedReference(serializedController, "creditsButton");
            AssertSerializedReference(serializedController, "quitButton");
        }

        [Test]
        public void CreditsScene_HasCreditsController()
        {
            EditorSceneManager.OpenScene(CreditsScenePath);

            Component controller = FindComponent("CreditsController");
            Assert.NotNull(controller, "CreditsController is missing from Credits.unity.");
        }

        [Test]
        public void ControlScene_HasPlayerControllerAndLevelTransitionTrigger()
        {
            EditorSceneManager.OpenScene(ControlScenePath);

            Component playerController = FindComponent("PlayerController");
            Assert.NotNull(playerController, "PlayerController is missing from control.unity.");

            Component levelTransition = FindComponent("LevelTransitionTrigger");
            Assert.NotNull(levelTransition, "control.unity does not contain a LevelTransitionTrigger.");
        }

        [Test]
        public void SequentialGameplayScenes_HaveProgressionHooks()
        {
            for (int i = 0; i < SequentialLevelScenePaths.Length; i++)
            {
                string scenePath = SequentialLevelScenePaths[i];
                EditorSceneManager.OpenScene(scenePath);

                if (i < SequentialLevelScenePaths.Length - 1)
                {
                    Assert.NotNull(
                        FindComponent("LevelTransitionTrigger"),
                        $"{scenePath} is missing a LevelTransitionTrigger.");
                    Assert.NotNull(
                        FindComponent("Collectible"),
                        $"{scenePath} is missing the forced awareness progression collectible.");
                }
                else
                {
                    Assert.NotNull(
                        FindComponent("FinalChoiceTrigger"),
                        $"{scenePath} is missing a FinalChoiceTrigger.");
                }
            }
        }

        private static void AssertSerializedReference(SerializedObject serializedObject, string propertyName)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            Assert.NotNull(property, $"Missing serialized property '{propertyName}'.");
            Assert.NotNull(property.objectReferenceValue, $"Serialized field '{propertyName}' is not assigned.");
        }

        private static Component FindComponent(string typeName)
        {
            Type type = FindType(typeName);
            Assert.NotNull(type, $"Unable to resolve type '{typeName}'.");
            return UnityEngine.Object.FindFirstObjectByType(type) as Component;
        }

        private static Type FindType(string typeName)
        {
            return AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(GetTypesSafely)
                .FirstOrDefault(type => type.Name == typeName || type.FullName == typeName);
        }

        private static Type[] GetTypesSafely(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(type => type != null).ToArray();
            }
        }
    }
}
