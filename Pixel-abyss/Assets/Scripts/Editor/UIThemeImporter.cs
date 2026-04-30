using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class UIThemeImporter : MonoBehaviour
{
    private const string TEXTURE_PATH = "Assets/sources_ui/button-ui.png";

    [MenuItem("Pixel Abyss/Setup UI Theme Sprites")]
    public static void SetupSprites()
    {
        // 1. Configure Texture Importer
        TextureImporter importer = AssetImporter.GetAtPath(TEXTURE_PATH) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Could not find texture at {TEXTURE_PATH}");
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point; // Pixel Art Look
        importer.SaveAndReimport();

        Debug.Log("Configured button-ui.png as Multiple Sprite Sheet.");

        // 2. Guide User for Slicing
        EditorUtility.DisplayDialog("UI Theme Setup", 
            "The image has been configured.\n\n" +
            "Please open the Sprite Editor for 'button-ui.png' and click 'Slice' -> 'Automatic' (or slice manually).\n\n" +
            "Naming Convention (Optional but helpful):\n" +
            "- Button_Normal\n" +
            "- Button_Hover\n" +
            "- Button_Pressed\n" +
            "- Panel_Bkg\n\n" +
            "Once sliced, come back and run 'Pixel Abyss -> Apply UI Theme'.", 
            "OK, I will Slice it");
            
        // Open Sprite Editor window for them if possible
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH);
    }
}
