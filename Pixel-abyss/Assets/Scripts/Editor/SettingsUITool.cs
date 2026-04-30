using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SettingsUITool : EditorWindow
{
    [MenuItem("Tools/Pixel Abyss/Create Settings UI in Scene")]
    public static void CreateUI()
    {
        SettingsUI existing = Object.FindAnyObjectByType<SettingsUI>();
        if (existing != null)
        {
            if (EditorUtility.DisplayDialog("Settings UI", "Giao diện Settings đã tồn tại trong Scene. Bạn có muốn tạo mới không?", "Cứ tạo mới", "Hủy"))
            {
                // Proceed
            }
            else
            {
                return;
            }
        }

        SettingsUI ui = SettingsUI.CreateRuntimeUI();
        if (ui != null)
        {
            // Remove the DontDestroyOnLoad if we are baking it into a scene
            // (Optional depending on how the game handles scene transitions)
            // For a dedicated settings scene, it's fine to keep it.
            
            Selection.activeGameObject = ui.gameObject;
            EditorUtility.DisplayDialog("Thành công", "Đã tạo giao diện Settings trong Scene. Bạn có thể lưu Scene ngay bây giờ.", "OK");
        }
    }
}
