using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEditor.SceneManagement;

public class UIThemeApplicator : EditorWindow
{
    // --- 1. Button Sprites ---
    public Sprite btnNormal;
    public Sprite btnHover;
    public Sprite btnPressed;
    public Sprite btnDisabled;

    // --- 2. Panel / Window ---
    public Sprite panelBackground; // 9-Slice Border
    
    // --- 3. Bars ---
    public Sprite barBackground;
    public Sprite barFill;

    // --- 4. Checkbox ---
    public Sprite checkboxUnchecked;
    public Sprite checkboxChecked;

    [MenuItem("Pixel Abyss/Apply UI Theme")]
    public static void ShowWindow()
    {
        GetWindow<UIThemeApplicator>("UI Theme");
    }

    void OnGUI()
    {
        GUILayout.Label("Assign Sliced Sprites", EditorStyles.boldLabel);

        btnNormal = (Sprite)EditorGUILayout.ObjectField("Button Normal", btnNormal, typeof(Sprite), false);
        btnHover = (Sprite)EditorGUILayout.ObjectField("Button Hover", btnHover, typeof(Sprite), false);
        btnPressed = (Sprite)EditorGUILayout.ObjectField("Button Pressed", btnPressed, typeof(Sprite), false);
        btnDisabled = (Sprite)EditorGUILayout.ObjectField("Button Disabled", btnDisabled, typeof(Sprite), false);
        
        EditorGUILayout.Space();
        panelBackground = (Sprite)EditorGUILayout.ObjectField("Panel/Window BG", panelBackground, typeof(Sprite), false);

        EditorGUILayout.Space();
        if (GUILayout.Button("Apply to Main Menu"))
        {
            ApplyToMainMenu();
        }
    }

    void ApplyToMainMenu()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Apply to Buttons
        foreach(var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            Image img = btn.GetComponent<Image>();
            if (img != null && btnNormal != null)
            {
                img.sprite = btnNormal;
                img.type = Image.Type.Sliced;
            }

            // Update SpriteState for transitions
            SpriteState state = btn.spriteState;
            if (btnHover != null) state.highlightedSprite = btnHover;
            if (btnPressed != null) state.pressedSprite = btnPressed;
            if (btnDisabled != null) state.disabledSprite = btnDisabled;
            btn.spriteState = state;
            
            // Set Transition Mode
            btn.transition = Selectable.Transition.SpriteSwap;
        }

        // Apply to Panels (heuristic: if name contains 'Panel' or 'Window')
        foreach(var img in canvas.GetComponentsInChildren<Image>(true))
        {
            if (panelBackground != null && (img.name.Contains("Panel") || img.name.Contains("Window") || img.name.Contains("Background")))
            {
                // Verify it's not a button
                if (img.GetComponent<Button>() == null)
                {
                    img.sprite = panelBackground;
                    img.type = Image.Type.Sliced;
                }
            }
        }

        EditorSceneManager.SaveScene(scene);
        Debug.Log("✅ Applied UI Theme to Main Menu!");
    }
}
