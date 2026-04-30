using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class ApplyCreditButtonUI : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Apply Credit Button Sprites")]
    public static void Apply()
    {
        // 1. Load the 3 sliced sprites
        string spritePath = "Assets/sources_ui/creditbut (1).png";
        Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(spritePath);

        // Collect all sub-sprites (exclude the main texture asset)
        List<Sprite> sprites = new List<Sprite>();
        foreach (var obj in allAssets)
        {
            if (obj is Sprite spr && spr.name != "creditbut (1)")
                sprites.Add(spr);
        }

        if (sprites.Count < 3)
        {
            Debug.LogError($"Expected 3 sprites, found {sprites.Count} in {spritePath}");
            return;
        }

        // Sort by Y position (highest Y = top of image = Normal)
        sprites.Sort((a, b) => b.rect.y.CompareTo(a.rect.y));

        // Mapping based on user's reference image:
        // Top (highest Y)    = State 1 - NORMAL
        // Middle             = State 2 - HOVER (highlighted)
        // Bottom (lowest Y)  = State 3 - PRESSED
        Sprite sprNormal  = sprites[0]; // highest Y = top
        Sprite sprHover   = sprites[1]; // middle Y
        Sprite sprPressed = sprites[2]; // lowest Y = bottom

        Debug.Log($"Mapping: Normal={sprNormal.name} (y:{sprNormal.rect.y}), " +
                  $"Hover={sprHover.name} (y:{sprHover.rect.y}), " +
                  $"Pressed={sprPressed.name} (y:{sprPressed.rect.y})");

        // 2. Open MainMenu scene
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 3. Find Credit button
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) { Debug.LogError("No Canvas!"); return; }

        Button creditBtn = null;
        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            if (btn.name.ToLower().Contains("credit"))
            {
                creditBtn = btn;
                break;
            }
        }

        if (creditBtn == null)
        {
            Debug.LogError("Could not find a button with 'Credit' in its name!");
            return;
        }

        // 4. Apply Normal sprite
        Image img = creditBtn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = sprNormal;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;

            // Scale up while keeping aspect ratio
            float spriteW = sprNormal.rect.width;
            float spriteH = sprNormal.rect.height;
            float aspect = spriteW / spriteH;
            float targetWidth = 300f; // Desired width (increase this for bigger)
            float targetHeight = targetWidth / aspect;
            
            RectTransform btnRect = creditBtn.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(targetWidth, targetHeight);
            Debug.Log($"Button size: {targetWidth} x {targetHeight} (aspect {aspect:F2})");
        }

        // 4b. Hide text child (sprite already has "CREDITS" baked in)
        var textChild = creditBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (textChild != null)
        {
            Object.DestroyImmediate(textChild.gameObject);
            Debug.Log("Removed old text child from Credit button.");
        }

        // 5. Setup SpriteSwap: Hover = highlighted, Pressed = pressed
        creditBtn.transition = Selectable.Transition.SpriteSwap;
        SpriteState state = new SpriteState();
        state.highlightedSprite = sprHover;
        state.pressedSprite = sprPressed;
        creditBtn.spriteState = state;

        EditorUtility.SetDirty(creditBtn);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("✅ Applied Credit button sprites: Normal / Hover / Pressed!");
    }
}
