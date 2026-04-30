using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class UIDebuggerTool : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Debug UI Issues")]
    public static void CheckUI()
    {
        Debug.Log("--- STARTING UI DIAGNOSIS ---");
        
        var graphics = FindObjectsByType<Graphic>(FindObjectsSortMode.None);
        bool foundIssue = false;

        foreach (var g in graphics)
        {
            // 1. Check Rect Size
            RectTransform rt = g.rectTransform;
            if (rt.rect.width > 5000 || rt.rect.height > 5000)
            {
                Debug.LogWarning($"⚠️ [Large Rect] {GetPath(g.transform)} Size: {rt.rect.size}");
            }

            // 2. Check Tiled Images (Common cause of vertex explosion)
            if (g is Image img)
            {
                if (img.type == Image.Type.Tiled)
                {
                    Debug.LogWarning($"⚠️ [Tiled Image] {GetPath(g.transform)} - Verify Sprite size vs Rect size!");
                    foundIssue = true;
                    // Auto-fix proposal: Switch to Sliced or Simple?
                }
                
                if (img.type == Image.Type.Sliced && img.sprite != null) // Check for 0-border sliced
                {
                     // Sliced is usually safe, but check just in case
                }
            }

            // 3. Check TextMeshPro
            if (g is TextMeshProUGUI tmp)
            {
               if (tmp.text.Length > 1000)
               {
                   Debug.LogWarning($"⚠️ [Huge Text] {GetPath(g.transform)} Length: {tmp.text.Length}");
                   foundIssue = true;
               }
            }
        }

        if (!foundIssue)
        {
            Debug.Log("✅ No obvious UI configuration issues found (Tiled images or Huge text).");
            Debug.Log("If the error persists, try Re-importing the 'Assets/TextMesh Pro' folder to fix the Shader errors.");
        }
        else
        {
            Debug.LogError("❌ Found potential issues! Check the Console warnings above.");
        }
    }

    private static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    [MenuItem("Pixel Abyss/Fix TextMeshPro Shaders")]
    public static void FixShaders()
    {
        string path = "Assets/TextMesh Pro";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ImportRecursive);
        Debug.Log("Re-importing TextMesh Pro folder...");
    }
}
