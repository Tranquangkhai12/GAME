using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class CleanupMenuButtons : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Cleanup Old Menu Buttons")]
    public static void Cleanup()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas!"); return; }

        // List all buttons for debugging
        var allButtons = canvas.GetComponentsInChildren<Button>(true);
        Debug.Log($"Found {allButtons.Length} buttons total:");
        foreach (var b in allButtons)
        {
            string label = "";
            var tmp = b.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) label = tmp.text;
            Debug.Log($"  - '{b.name}' (Label: '{label}') Parent: '{b.transform.parent?.name}'");
        }

        // Remove buttons NOT inside ButtonContainer (old duplicates)
        int removed = 0;
        foreach (var btn in allButtons)
        {
            bool inContainer = false;
            Transform t = btn.transform;
            while (t.parent != null)
            {
                if (t.parent.name == "ButtonContainer") { inContainer = true; break; }
                t = t.parent;
            }

            if (!inContainer)
            {
                Debug.Log($"  REMOVING old button: '{btn.name}'");
                Undo.DestroyObjectImmediate(btn.gameObject);
                removed++;
            }
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log($"✅ Removed {removed} old button(s). Only ButtonContainer buttons remain.");
    }
}
