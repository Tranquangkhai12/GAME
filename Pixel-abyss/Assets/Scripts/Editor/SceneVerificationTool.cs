using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Linq;

public class SceneVerificationTool : MonoBehaviour
{
    private const string ControlScenePath = "Assets/Scenes/control.unity";

    [MenuItem("Pixel Abyss/Verify control.unity")]
    public static void VerifyControlScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ControlScenePath, OpenSceneMode.Single);

        if (!scene.IsValid())
        {
            Debug.LogError($"Could not open scene at {ControlScenePath}");
            return;
        }

        Debug.Log($"--- VERIFYING SCENE: {scene.name} ---");

        // 1. Tilemaps
        var tilemaps = FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None);
        Debug.Log($"Tilemaps found: {tilemaps.Length} " + (tilemaps.Length > 0 ? "✅" : "❌"));
        foreach(var tm in tilemaps) Debug.Log($"- Tilemap: {tm.name}");

        // 2. Player
        var player = FindFirstObjectByType<PlayerController>();
        Debug.Log($"PlayerController found: {(player != null ? "✅" : "❌")}");
        if (player != null) Debug.Log($"- Player Pos: {player.transform.position}");

        // 3. Enemies
        var enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        Debug.Log($"Enemies found: {enemies.Length} " + (enemies.Length >= 7 ? "✅" : $"⚠️ (Target: 7+)"));

        // 4. Triggers
        var dialogueTriggers = FindObjectsByType<DialogueTrigger>(FindObjectsSortMode.None);
        Debug.Log($"DialogueTriggers found: {dialogueTriggers.Length} " + (dialogueTriggers.Length >= 15 ? "✅" : $"⚠️ (Target: 15+)"));

        var glitchTriggers = FindObjectsByType<WorldGlitchTrigger>(FindObjectsSortMode.None);
        Debug.Log($"WorldGlitchTriggers found: {glitchTriggers.Length} " + (glitchTriggers.Length >= 3 ? "✅" : $"⚠️ (Target: 3)"));

        // 5. Camera
        var cam = FindFirstObjectByType<Camera>();
        var camFollow = FindFirstObjectByType<CameraFollow>(); // Assuming this script exists
        Debug.Log($"Main Camera found: {(cam != null ? "✅" : "❌")}");
        Debug.Log($"CameraFollow script found: {(camFollow != null ? "✅" : "❌")}");

        Debug.Log("--- VERIFICATION COMPLETE ---");
    }

    [MenuItem("Pixel Abyss/Fix Missing Scenes")]
    public static void CreateMissingScenes()
    {
        CreateScene("Credits");
        CreateScene("DeveloperRoom");
    }

    private static void CreateScene(string sceneName)
    {
        string path = $"Assets/Scenes/{sceneName}.unity";
        if (System.IO.File.Exists(path))
        {
            Debug.Log($"Scene {sceneName} already exists at {path}");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, path);
        Debug.Log($"Created scene: {path}");
    }
}
