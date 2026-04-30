#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

/// <summary>
/// Auto-copies sources_ui/ to Resources/UI/ before build.
/// In Editor, sprites load directly from sources_ui/ (no copy needed).
/// This only runs automatically when building the game.
/// </summary>
public class UIAssetIntegrator : IPreprocessBuildWithReport
{
    private const string SOURCE_DIR = "Assets/sources_ui";
    private const string DEST_DIR = "Assets/Resources/UI";

    public int callbackOrder => 0;

    /// <summary>
    /// Auto-runs before building to ensure Resources/UI/ is populated.
    /// </summary>
    public void OnPreprocessBuild(BuildReport report)
    {
        CopyAssets();
    }

    /// <summary>
    /// Also available as manual menu item if needed.
    /// </summary>
    [MenuItem("Tools/Pixel Abyss/Integrate UI Assets (for Build)")]
    public static void CopyAssets()
    {
        // 1. Ensure destination folder
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(DEST_DIR))
            AssetDatabase.CreateFolder("Assets/Resources", "UI");

        // 2. Copy all .png files
        string sourcePath = Path.Combine(Application.dataPath, "sources_ui");
        if (!Directory.Exists(sourcePath))
        {
            Debug.LogError($"[UIAssetIntegrator] Source not found: {sourcePath}");
            return;
        }

        string[] pngFiles = Directory.GetFiles(sourcePath, "*.png");
        int copied = 0;

        foreach (string fullPath in pngFiles)
        {
            string fileName = Path.GetFileName(fullPath);
            string src = SOURCE_DIR + "/" + fileName;
            string dst = DEST_DIR + "/" + fileName;

            AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
            copied++;
        }

        AssetDatabase.Refresh();

        // 3. Configure import settings
        string destPath = Path.Combine(Application.dataPath, "Resources/UI");
        if (!Directory.Exists(destPath)) return;

        foreach (string fullPath in Directory.GetFiles(destPath, "*.png"))
        {
            string assetPath = DEST_DIR + "/" + Path.GetFileName(fullPath);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.filterMode != FilterMode.Point)
            { importer.filterMode = FilterMode.Point; changed = true; }
            if (!importer.alphaIsTransparency)
            { importer.alphaIsTransparency = true; changed = true; }

            if (changed) importer.SaveAndReimport();
        }

        Debug.Log($"[UIAssetIntegrator] Copied {copied} assets to {DEST_DIR} for build.");
    }
}
#endif
