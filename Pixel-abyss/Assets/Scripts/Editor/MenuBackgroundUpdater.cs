using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

public class MenuBackgroundUpdater : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Update Menu Background")]
    public static void UpdateBackground()
    {
        string imagePath = "Assets/sources_ui/mainmenu.png";
        
        // 1. Verify Image Exists
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(imagePath);
        if (tex == null)
        {
            Debug.LogError($"Cannot find image at {imagePath}");
            return;
        }

        // 2. Configure Import Settings (Make sure it's a Sprite)
        TextureImporter importer = AssetImporter.GetAtPath(imagePath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
            Debug.Log("Converted mainmenu.png to Sprite format.");
        }

        // 3. Open MainMenu Scene
        string scenePath = "Assets/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // 4. Find Background Image
        // Try common names: "Background", "BG", "Image", "Backdrop"
        Image bgImage = FindCanvasImage("Background");
        if (bgImage == null) bgImage = FindCanvasImage("BG");
        if (bgImage == null) bgImage = FindCanvasImage("Panel");
        
        if (bgImage != null)
        {
            Sprite newSprite = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
            bgImage.sprite = newSprite;
            
            // Optional: Set strict sizing or Aspect Ratio Fitter if needed
            // For now, simple replacement
            bgImage.color = Color.white; // Ensure it's not tinted black
            
            EditorUtility.SetDirty(bgImage);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"✅ SUCCESSFULLY UPDATED MENU BACKGROUND in {scenePath}");
        }
        else
        {
            Debug.LogError("Could not find a GameObject named 'Background', 'BG', or 'Panel' with an Image component in the Canvas.");
        }
    }

    private static Image FindCanvasImage(string name)
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;

        Transform child = canvas.transform.Find(name);
        if (child != null) return child.GetComponent<Image>();
        
        // Recursive search if not direct child
        foreach(Image img in canvas.GetComponentsInChildren<Image>(true))
        {
            if (img.name.Equals(name, System.StringComparison.OrdinalIgnoreCase)) return img;
        }
        return null;
    }
}
