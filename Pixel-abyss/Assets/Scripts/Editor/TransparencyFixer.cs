using UnityEngine;
using UnityEditor;

public class TransparencyFixer : MonoBehaviour
{
    [MenuItem("Pixel Abyss/Fix UI Transparency")]
    public static void FixTransparency()
    {
        string path = "Assets/sources_ui/button-ui.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        
        if (importer == null)
        {
            Debug.LogError($"Could not find file at {path}");
            return;
        }

        // Force Alpha Settings
        importer.alphaIsTransparency = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        
        // Optional: Check if we need to remove a specific color (Chroma Key) 
        // But usually "Alpha Is Transparency" is just missing.
        
        importer.SaveAndReimport();
        Debug.Log("✅ Updated Import Settings: Alpha Is Transparency = TRUE");
        
        EditorUtility.DisplayDialog("Transparency Fix", 
            "Đã bật tính năng 'Alpha Is Transparency' cho file button-ui.png.\n\n" +
            "Nếu ảnh vẫn còn nền màu (ví dụ: nền xanh/đen), nghĩa là bản thân file ảnh đó chưa được xóa nền.\n" +
            "Khi đó bạn cần dùng Photoshop/Canva để xóa nền rồi chép đè lại file này.", 
            "OK");
    }
}
