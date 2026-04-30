using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class MainMenuLayoutFixer : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Fix Main Menu Layout")]
    public static void FixLayout()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No Canvas found in MainMenu scene.");
            return;
        }

        // 1. Find Buttons (recursive)
        var allButtons = canvas.GetComponentsInChildren<Button>(true);
        
        Button playButton = allButtons.FirstOrDefault(b => IsNameMatch(b.name, "Start", "Play"));
        Button quitButton = allButtons.FirstOrDefault(b => IsNameMatch(b.name, "Quit", "Exit"));

        if (playButton != null) MoveRectToRight(playButton.GetComponent<RectTransform>(), 50);
        else Debug.LogWarning("Could not find Play/Start button.");

        if (quitButton != null) MoveRectToRight(quitButton.GetComponent<RectTransform>(), -50);
        else Debug.LogWarning("Could not find Quit/Exit button.");

        // 2. Remove Old Title Text
        RemoveTitleText(canvas);

        EditorUtility.SetDirty(canvas.gameObject);
        EditorSceneManager.SaveScene(scene);
    }

    private static bool IsNameMatch(string name, params string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    private static void MoveRectToRight(RectTransform rect, float offsetY)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Move UI Element");
        
        // Set Anchors to Middle Right
        rect.anchorMin = new Vector2(1, 0.5f);
        rect.anchorMax = new Vector2(1, 0.5f);
        rect.pivot = new Vector2(1, 0.5f);
        
        // Set Position (Offset from right edge)
        // x = -200 means 200 units from the right
        rect.anchoredPosition = new Vector2(-200, offsetY);
        
        Debug.Log($"Moved {rect.name} to the right.");
    }

    private static void RemoveTitleText(Canvas canvas)
    {
        // Search text content for "pixel abyss"
        var tmpTexts = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach(var t in tmpTexts)
        {
            if (t.text.ToLower().Contains("pixel abyss"))
            {
                Undo.DestroyObjectImmediate(t.gameObject);
                Debug.Log($"Removed Title object: {t.name}");
                return; // Remove only one title
            }
        }
        
        // Fallback: Legacy Text
        var legacyTexts = canvas.GetComponentsInChildren<Text>(true);
        foreach(var t in legacyTexts)
        {
            if (t.text.ToLower().Contains("pixel abyss"))
            {
                Undo.DestroyObjectImmediate(t.gameObject);
                Debug.Log($"Removed Title object: {t.name}");
                return; 
            }
        }

        Debug.LogWarning("Could not find 'Pixel Abyss' title text to remove.");
    }
}
