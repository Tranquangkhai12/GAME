using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.IO;

public class CreditsSetupTool : MonoBehaviour
{
    private const string BKG_PATH = "Assets/sources_ui/Credits Scroll Background.png";
    private const string SCENE_PATH = "Assets/Scenes/Credits.unity";

    [MenuItem("Pixel Abyss/Setup Credits Screen")]
    public static void SetupCredits()
    {
        // 1. Create or Open Scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        
        // 2. Setup Camera
        GameObject camGo = new GameObject("Main Camera");
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.tag = "MainCamera";

        // 3. Setup Canvas
        GameObject canvasGo = new GameObject("Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        // 4. Background Image
        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(canvasGo.transform, false);
        Image bgImg = bgGo.AddComponent<Image>();
        
        // Ensure Import Settings
        TextureImporter importer = AssetImporter.GetAtPath(BKG_PATH) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }

        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BKG_PATH);
        if (bgSprite != null)
        {
            bgImg.sprite = bgSprite;
            // Ensure full screen stretch
            RectTransform rt = bgImg.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            Debug.LogError($"Could not load background at {BKG_PATH}. Please verify path.");
            bgImg.color = new Color(0.1f, 0.1f, 0.1f); // Dark fallback
        }

        // 5. Credits Text Container (Scroll View)
        // For simplicity, just a moving text object as per prompt "scroll vertically"
        GameObject textGo = new GameObject("CreditsText");
        textGo.transform.SetParent(canvasGo.transform, false);
        
        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = GetCreditsText();
        tmp.fontSize = 40;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.sizeDelta = new Vector2(1000, 2000); // Tall rect
        textRect.anchoredPosition = new Vector2(0, -1200); // Start below screen

        // 6. Add Controller
        GameObject controllerGo = new GameObject("CreditsController");
        CreditsController ctrl = controllerGo.AddComponent<CreditsController>();
        ctrl.creditsTextRect = textRect;
        ctrl.scrollSpeed = 100f;
        ctrl.endYPosition = 1500f;

        // 7. Save Scene
        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        Debug.Log($"Credits Scene created at {SCENE_PATH}");
        
        // Add to Build Settings
        AddSceneToBuildSettings(SCENE_PATH);
    }

    private static string GetCreditsText()
    {
        string path = "CREDITS.txt";
        if (File.Exists(path)) return File.ReadAllText(path);
        
        return "PIXEL ABYSS\n\nCREATED BY\n[Your Name]\n\nTHANKS FOR PLAYING";
    }

    private static void AddSceneToBuildSettings(string path)
    {
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.path == path) return;
        }
        
        var newScenes = new EditorBuildSettingsScene[EditorBuildSettings.scenes.Length + 1];
        System.Array.Copy(EditorBuildSettings.scenes, newScenes, EditorBuildSettings.scenes.Length);
        newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(path, true);
        EditorBuildSettings.scenes = newScenes;
    }
}
