using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MainMenuSetupTool : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Setup Main Menu Buttons")]
    public static void SetupButtons()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 1. Find Canvas and Controller
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No Canvas found!");
            return;
        }

        MainMenuController controller = FindFirstObjectByType<MainMenuController>();
        if (controller == null)
        {
            // Attach if missing (assume it should be on Canvas or dedicated object)
            // Ideally it's already there. If not, add to Canvas.
            controller = canvas.gameObject.AddComponent<MainMenuController>();
            Debug.Log("Added MainMenuController to Canvas.");
        }

        // 2. Create Layout Group (Container)
        // 2. Create Layout Group (Container)
        Transform containerTrans = FindChildByName(canvas.transform, "ButtonContainer");
        GameObject container = containerTrans != null ? containerTrans.gameObject : null;
        if (container == null)
        {
            container = new GameObject("ButtonContainer");
            container.transform.SetParent(canvas.transform, false);
        }

        // Setup Container Rect (Right side)
        RectTransform containerRect = container.GetComponent<RectTransform>();
        if (containerRect == null) containerRect = container.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(1, 0.5f);
        containerRect.anchorMax = new Vector2(1, 0.5f);
        containerRect.pivot = new Vector2(1, 0.5f);
        containerRect.sizeDelta = new Vector2(300, 400);
        containerRect.anchoredPosition = new Vector2(-250, 0);

        // Add Vertical Layout Group
        VerticalLayoutGroup vlg = container.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.spacing = 20;
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;

        // 3. Create Buttons
        Button btnPlay = CreateButton(container.transform, "Btn_Play", "PLAY");
        Button btnSettings = CreateButton(container.transform, "Btn_Settings", "SETTING");
        Button btnCredits = CreateButton(container.transform, "Btn_Credits", "CREDIT");
        Button btnQuit = CreateButton(container.transform, "Btn_Quit", "QUIT");

        // 4. Link to Controller
        Undo.RecordObject(controller, "Link Buttons");
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("playButton").objectReferenceValue = btnPlay;
        so.FindProperty("settingsButton").objectReferenceValue = btnSettings;
        so.FindProperty("creditsButton").objectReferenceValue = btnCredits;
        so.FindProperty("quitButton").objectReferenceValue = btnQuit;
        so.ApplyModifiedProperties();

        // 5. Cleanup Old Buttons (Optional - strictly matching "correct" checking)
        // We won't aggressively delete other things to be safe, but we can hide them if needed.
        // For now, let's assume the user will delete old dupes if any.

        EditorSceneManager.SaveScene(scene);
        Debug.Log("✅ Main Menu Buttons Setup Complete!");
    }

    private static Button CreateButton(Transform parent, string name, string label)
    {
        // Check if exists
        Transform existing = FindChildByName(parent, name);
        if (existing != null) return existing.GetComponent<Button>();

        // Create New
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        
        Image img = btnObj.AddComponent<Image>();
        Button btn = btnObj.AddComponent<Button>();
        
        RectTransform rect = btnObj.GetComponent<RectTransform>();

        // Try to load custom sprite from sources_ui
        string spriteName = GetSpriteNameForButton(label);
        if (!string.IsNullOrEmpty(spriteName))
        {
            string assetPath = "Assets/sources_ui/" + spriteName + ".png";
            Sprite[] sprites = null;
            
            #if UNITY_EDITOR
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            System.Collections.Generic.List<Sprite> spriteList = new System.Collections.Generic.List<Sprite>();
            foreach (var obj in allAssets)
            {
                if (obj is Sprite spr && spr.name != spriteName)
                    spriteList.Add(spr);
            }
            // Sort by Y (top = Normal, middle = Hover, bottom = Pressed)
            spriteList.Sort((a, b) => b.rect.y.CompareTo(a.rect.y));
            sprites = spriteList.ToArray();
            #endif

            if (sprites != null && sprites.Length >= 1)
            {
                // Apply normal sprite
                img.sprite = sprites[0];
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                img.color = Color.white;

                // Size based on sprite aspect ratio
                float spriteW = sprites[0].rect.width;
                float spriteH = sprites[0].rect.height;
                float aspect = spriteW / spriteH;
                float targetWidth = 300f;
                rect.sizeDelta = new Vector2(targetWidth, targetWidth / aspect);

                // Setup SpriteSwap transitions
                if (sprites.Length >= 2)
                {
                    btn.transition = Selectable.Transition.SpriteSwap;
                    SpriteState state = new SpriteState();
                    state.highlightedSprite = sprites.Length > 1 ? sprites[1] : null;
                    state.pressedSprite = sprites.Length > 2 ? sprites[2] : sprites[1];
                    btn.spriteState = state;
                }

                // No text needed — sprites have baked-in text
                return btn;
            }
        }

        // Fallback: dark button with text
        img.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        rect.sizeDelta = new Vector2(0, 60);

        // Create Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(btnObj.transform, false);
        
        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 32;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return btn;
    }

    private static string GetSpriteNameForButton(string label)
    {
        switch (label.ToUpper())
        {
            case "PLAY": return "PLAYBUT";
            case "SETTING": return "settingbut";
            case "QUIT": return "quitbut";
            default: return null;
        }
    }

    private static Transform FindChildByName(Transform parent, string name)
    {
        foreach(Transform child in parent)
        {
            if (child.name == name) return child;
        }
        return null;
    }
}
