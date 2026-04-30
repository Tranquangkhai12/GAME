using UnityEngine;

/// <summary>
/// Centralized runtime loader for UI sprites.
/// In Editor: loads directly from Assets/sources_ui/ via AssetDatabase.
/// In Build: loads from Resources/UI/ (auto-copied by UIAssetIntegrator on build).
/// </summary>
public static class UIAssetLoader
{
    private const string SOURCES_PATH = "Assets/sources_ui/";
    private const string RESOURCES_PATH = "UI/";

    /// <summary>
    /// Load a single sprite by name.
    /// </summary>
    public static Sprite LoadSprite(string name)
    {
        Sprite sprite = null;

        #if UNITY_EDITOR
        // Editor: load directly from sources_ui/
        string assetPath = SOURCES_PATH + name + ".png";
        sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
        {
            // Try without extension normalization
            Debug.LogWarning($"[UIAssetLoader] Sprite not found at: {assetPath}");
        }
        #else
        // Build: load from Resources/UI/
        sprite = Resources.Load<Sprite>(RESOURCES_PATH + name);
        if (sprite == null)
        {
            Debug.LogWarning($"[UIAssetLoader] Sprite not found in Resources: {RESOURCES_PATH}{name}");
        }
        #endif

        return sprite;
    }

    /// <summary>
    /// Load all sub-sprites from a multi-sprite sheet.
    /// </summary>
    public static Sprite[] LoadSpriteSheet(string name)
    {
        #if UNITY_EDITOR
        string assetPath = SOURCES_PATH + name + ".png";
        Object[] allAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(assetPath);
        System.Collections.Generic.List<Sprite> sprites = new System.Collections.Generic.List<Sprite>();
        foreach (var obj in allAssets)
        {
            if (obj is Sprite spr)
                sprites.Add(spr);
        }
        return sprites.ToArray();
        #else
        Sprite[] sprites = Resources.LoadAll<Sprite>(RESOURCES_PATH + name);
        return sprites ?? new Sprite[0];
        #endif
    }

    /// <summary>
    /// Load a specific sub-sprite by index.
    /// </summary>
    public static Sprite LoadSpriteFromSheet(string sheetName, int index)
    {
        Sprite[] sprites = LoadSpriteSheet(sheetName);
        if (sprites.Length == 0 || index < 0 || index >= sprites.Length)
            return null;
        return sprites[index];
    }

    /// <summary>
    /// Try to load sprite, returning true if found.
    /// </summary>
    public static bool TryLoadSprite(string name, out Sprite sprite)
    {
        sprite = LoadSprite(name);
        return sprite != null;
    }

    /// <summary>
    /// Apply a sprite to an Image (Sliced mode). Fallback to solid color.
    /// </summary>
    public static void ApplySprite(UnityEngine.UI.Image image, Sprite sprite, Color fallbackColor)
    {
        if (image == null) return;

        if (sprite != null)
        {
            image.sprite = sprite;
            image.color = Color.white;
            image.type = UnityEngine.UI.Image.Type.Sliced;
        }
        else
        {
            image.color = fallbackColor;
        }
    }

    /// <summary>
    /// Apply sprite with Simple type and preserve aspect.
    /// </summary>
    public static void ApplySpriteSimple(UnityEngine.UI.Image image, Sprite sprite, Color fallbackColor)
    {
        if (image == null) return;

        if (sprite != null)
        {
            image.sprite = sprite;
            image.color = Color.white;
            image.type = UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = true;
        }
        else
        {
            image.color = fallbackColor;
        }
    }
}
