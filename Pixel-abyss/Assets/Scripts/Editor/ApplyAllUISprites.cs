#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Apply ALL UI sprites from sources_ui/ to the MainMenu scene.
/// Handles: Play, Settings, Quit buttons + Background.
/// Menu: Pixel Abyss > Apply All UI Sprites
/// </summary>
public class ApplyAllUISprites : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Apply All UI Sprites")]
    public static void Apply()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[ApplyAllUISprites] No Canvas found in MainMenu scene!");
            return;
        }

        int applied = 0;

        // 1. Background
        applied += ApplyBackground(canvas);

        // 2. Buttons
        applied += ApplyButtonSprite(canvas, "play", "Assets/sources_ui/PLAYBUT.png", "PLAYBUT");
        applied += ApplyButtonSprite(canvas, "setting", "Assets/sources_ui/settingbut.png", "settingbut");
        applied += ApplyButtonSprite(canvas, "quit", "Assets/sources_ui/quitbut.png", "quitbut");

        // Credit button already handled by ApplyCreditButtonUI, but do it again for consistency
        applied += ApplyButtonSprite(canvas, "credit", "Assets/sources_ui/creditbut (1).png", "creditbut (1)");

        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[ApplyAllUISprites] Done! Applied {applied} UI changes to MainMenu.");

        EditorUtility.DisplayDialog("Apply All UI Sprites",
            $"Successfully applied {applied} UI changes!\n\n" +
            "- Background: mainmenu.png\n" +
            "- Play button: PLAYBUT.png\n" +
            "- Settings button: settingbut.png\n" +
            "- Credits button: creditbut (1).png\n" +
            "- Quit button: quitbut.png",
            "OK");
    }

    private static int ApplyBackground(Canvas canvas)
    {
        // Find Background image
        string imagePath = "Assets/sources_ui/mainmenu.png";

        // Ensure sprite import
        TextureImporter importer = AssetImporter.GetAtPath(imagePath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
        if (bgSprite == null)
        {
            Debug.LogWarning($"[ApplyAllUISprites] Background not found: {imagePath}");
            return 0;
        }

        // Find Background image in canvas
        Image bgImage = FindImageByName(canvas, "Background");
        if (bgImage == null) bgImage = FindImageByName(canvas, "BG");

        if (bgImage != null)
        {
            bgImage.sprite = bgSprite;
            bgImage.color = Color.white;
            bgImage.type = Image.Type.Simple;
            bgImage.preserveAspect = false;
            EditorUtility.SetDirty(bgImage);
            Debug.Log("[ApplyAllUISprites] Applied background: mainmenu.png");
            return 1;
        }

        Debug.LogWarning("[ApplyAllUISprites] No Background image found in Canvas.");
        return 0;
    }

    private static int ApplyButtonSprite(Canvas canvas, string buttonNameContains, string spritePath, string mainSpriteName)
    {
        // 1. Ensure texture is imported as Sprite Multiple
        TextureImporter importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
        if (importer != null)
        {
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Multiple)
            { importer.spriteImportMode = SpriteImportMode.Multiple; changed = true; }
            if (importer.filterMode != FilterMode.Point)
            { importer.filterMode = FilterMode.Point; changed = true; }
            if (!importer.alphaIsTransparency)
            { importer.alphaIsTransparency = true; changed = true; }
            if (changed) importer.SaveAndReimport();
        }

        // 2. Load sub-sprites
        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(spritePath);
        List<Sprite> sprites = new List<Sprite>();
        foreach (var obj in allAssets)
        {
            if (obj is Sprite spr && spr.name != mainSpriteName)
            {
                // Filter out tiny auto-sliced fragments (keep only real button sprites)
                if (spr.rect.width > 100f && spr.rect.height > 50f)
                    sprites.Add(spr);
            }
        }

        if (sprites.Count == 0)
        {
            // Try loading as single sprite
            Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (single != null)
            {
                sprites.Add(single);
            }
            else
            {
                Debug.LogWarning($"[ApplyAllUISprites] No sprites found in {spritePath}. " +
                    "Please open Sprite Editor and slice the image first.");
                return 0;
            }
        }

        // Sort by Y position (highest Y = top = Normal)
        sprites.Sort((a, b) => b.rect.y.CompareTo(a.rect.y));

        Sprite sprNormal = sprites[0];
        Sprite sprHover = sprites.Count > 1 ? sprites[1] : null;
        Sprite sprPressed = sprites.Count > 2 ? sprites[2] : sprites.Count > 1 ? sprites[1] : null;

        // 3. Find button in canvas
        Button targetButton = null;
        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn.name.ToLower().Contains(buttonNameContains.ToLower()))
            {
                targetButton = btn;
                break;
            }
        }

        if (targetButton == null)
        {
            Debug.LogWarning($"[ApplyAllUISprites] Button '{buttonNameContains}' not found in Canvas.");
            return 0;
        }

        // 4. Apply normal sprite
        Image img = targetButton.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprNormal;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;

            // Size based on sprite aspect ratio
            float spriteW = sprNormal.rect.width;
            float spriteH = sprNormal.rect.height;
            float aspect = spriteW / spriteH;
            float targetWidth = 300f;
            float targetHeight = targetWidth / aspect;

            RectTransform btnRect = targetButton.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(targetWidth, targetHeight);
        }

        // 5. Remove text child (sprites have baked-in text)
        var textChild = targetButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (textChild != null)
        {
            Object.DestroyImmediate(textChild.gameObject);
        }
        // Also check for legacy Text
        var legacyText = targetButton.GetComponentInChildren<UnityEngine.UI.Text>();
        if (legacyText != null)
        {
            Object.DestroyImmediate(legacyText.gameObject);
        }

        // 6. Setup SpriteSwap transitions
        if (sprHover != null || sprPressed != null)
        {
            targetButton.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState();
            if (sprHover != null) state.highlightedSprite = sprHover;
            if (sprPressed != null) state.pressedSprite = sprPressed;
            targetButton.spriteState = state;
        }

        EditorUtility.SetDirty(targetButton);
        Debug.Log($"[ApplyAllUISprites] Applied '{buttonNameContains}' button: " +
            $"Normal={sprNormal.name}, Hover={sprHover?.name ?? "none"}, Pressed={sprPressed?.name ?? "none"}");
        return 1;
    }

    private static Image FindImageByName(Canvas canvas, string name)
    {
        foreach (Image img in canvas.GetComponentsInChildren<Image>(true))
        {
            if (img.name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                return img;
        }
        return null;
    }
}
#endif
