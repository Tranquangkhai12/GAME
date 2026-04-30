using UnityEngine;
using TMPro;

/// <summary>
/// Utility to globally update all TextMeshPro components to a target font.
/// Can be used at runtime (via script) or in the editor.
/// </summary>
public class GlobalFontUpdater : MonoBehaviour
{
    [Header("Settings")]
    public TMP_FontAsset targetFont;
    public bool updateOnStart = true;

    private void Start()
    {
        if (updateOnStart && targetFont != null)
        {
            ApplyToAllActive(targetFont);
        }
    }

    /// <summary>
    /// Finds all TMP_Text components in the current scene and updates their font.
    /// </summary>
    public static void ApplyToAllActive(TMP_FontAsset font)
    {
        if (font == null) return;

        TMP_Text[] allText = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var text in allText)
        {
            text.font = font;
        }
        
        Debug.Log($"[GlobalFontUpdater] Applied font '{font.name}' to {allText.Length} components.");
    }
}
