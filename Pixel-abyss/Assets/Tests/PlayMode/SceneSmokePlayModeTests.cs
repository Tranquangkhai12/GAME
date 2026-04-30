using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Tests
{
    public class SceneSmokePlayModeTests
    {
        private const string MainMenuScene = "MainMenu";
        private const string SettingsScene = "Settings";
        private const string CreditsScene = "Credits";
        private const string DeveloperRoomScene = "DeveloperRoom";
        private const string ControlScene = "control";

        [UnityTest]
        public IEnumerator MainMenuScene_LoadsController_AndHidesGameplayHud()
        {
            yield return LoadSceneAndSettle(MainMenuScene);

            Component mainMenuController = FindComponent("MainMenuController");
            Assert.NotNull(mainMenuController, "MainMenuController was not found after loading MainMenu.");

            Component gameHud = FindComponent("GameHUD");
            if (gameHud != null)
            {
                Canvas[] canvases = gameHud.GetComponentsInChildren<Canvas>(true);
                Assert.IsTrue(canvases.All(canvas => !canvas.enabled), "Gameplay HUD canvases should be disabled in MainMenu.");
            }
        }

        [UnityTest]
        public IEnumerator SettingsScene_BootstrapsRuntimeUi_AndReturnsToMainMenu()
        {
            yield return LoadSceneAndSettle(SettingsScene);

            Component settingsUi = FindComponent("SettingsUI");
            Assert.NotNull(settingsUi, "SettingsUI was not created in the dedicated Settings scene.");
            Assert.NotNull(UnityEngine.Object.FindFirstObjectByType<EventSystem>(), "Settings scene should create an EventSystem.");

            GameObject settingsPanel = GetFieldValue<GameObject>(settingsUi, "settingsPanel");
            Assert.NotNull(settingsPanel, "SettingsUI.settingsPanel is null.");
            Assert.IsTrue(settingsPanel.activeSelf, "Settings panel should be visible in the dedicated Settings scene.");

            InvokeInstanceMethod(settingsUi, "Hide");
            yield return WaitForScene(MainMenuScene);
        }

        [UnityTest]
        public IEnumerator CreditsScene_UsesCreditsController_AndReturnsToMainMenu()
        {
            yield return LoadSceneAndSettle(CreditsScene);

            Component creditsController = FindComponent("CreditsController");
            Assert.NotNull(creditsController, "CreditsController was not found after loading Credits.");

            string mainMenuTarget = GetFieldValue<string>(creditsController, "mainMenuScene");
            Assert.AreEqual(MainMenuScene, mainMenuTarget, "CreditsController should return to MainMenu.");

            InvokeInstanceMethod(creditsController, "ReturnToMenu");
            yield return WaitForScene(MainMenuScene);
        }

        [UnityTest]
        public IEnumerator DeveloperRoomScene_BootstrapsUi_UnlocksSecret_AndReturnsToMainMenu()
        {
            yield return LoadSceneAndSettle(DeveloperRoomScene);

            Component bootstrap = FindComponent("DeveloperRoomSceneBootstrap");
            Assert.NotNull(bootstrap, "DeveloperRoomSceneBootstrap was not created in DeveloperRoom.");
            Assert.NotNull(UnityEngine.Object.FindFirstObjectByType<EventSystem>(), "DeveloperRoom should create an EventSystem.");

            InvokeInstanceMethod(bootstrap, "RevealSecret");
            Assert.IsTrue(IsAchievementUnlocked("developer_secret"), "developer_secret should be unlocked after revealing the secret.");

            InvokeInstanceMethod(bootstrap, "ReturnToMainMenu");
            yield return WaitForScene(MainMenuScene);
        }

        [UnityTest]
        public IEnumerator ControlScene_LoadsCoreGameplaySystems_AndHasProgressionTrigger()
        {
            yield return LoadSceneAndSettle(ControlScene);

            Assert.NotNull(FindComponent("PlayerController"), "PlayerController was not found in control.");
            Assert.NotNull(FindComponent("GameHUD"), "GameHUD was not found in control.");
            Assert.NotNull(FindComponent("PauseMenuUI"), "PauseMenuUI was not found in control.");
            Assert.NotNull(FindComponent("MusicController"), "MusicController was not found in control.");
            Assert.NotNull(FindComponent("LevelTransitionTrigger"), "LevelTransitionTrigger was not found in control.");
        }

        private static IEnumerator LoadSceneAndSettle(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            for (int i = 0; i < 10; i++)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                {
                    yield break;
                }

                yield return null;
            }

            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name, $"Expected active scene '{sceneName}'.");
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

        private static T GetFieldValue<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field, $"Field '{fieldName}' was not found on '{target.GetType().Name}'.");
            return (T)field.GetValue(target);
        }

        private static void InvokeInstanceMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(method, $"Method '{methodName}' was not found on '{target.GetType().Name}'.");
            method.Invoke(target, null);
        }

        private static bool IsAchievementUnlocked(string achievementId)
        {
            Type achievementSystemType = FindType("AchievementSystem");
            Assert.NotNull(achievementSystemType, "Unable to resolve AchievementSystem.");

            MethodInfo isUnlocked = achievementSystemType.GetMethod("IsUnlocked", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(isUnlocked, "AchievementSystem.IsUnlocked was not found.");

            return (bool)isUnlocked.Invoke(null, new object[] { achievementId });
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
