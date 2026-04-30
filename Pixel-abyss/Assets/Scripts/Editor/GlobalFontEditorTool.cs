using UnityEngine;
using UnityEditor;
using TMPro;
using System.Collections.Generic;

public class GlobalFontEditorTool : EditorWindow
{
    private TMP_FontAsset targetFont;

    [MenuItem("Tools/Pixel Abyss/Global Font Updater")]
    public static void ShowWindow()
    {
        GetWindow<GlobalFontEditorTool>("Global Font Updater");
    }

    private void OnGUI()
    {
        GUILayout.Label("Cập nhật Font TextMesh Pro toàn dự án", EditorStyles.boldLabel);
        targetFont = (TMP_FontAsset)EditorGUILayout.ObjectField("Font mục tiêu", targetFont, typeof(TMP_FontAsset), false);

        if (GUILayout.Button("Cập nhật tất cả đối tượng trong Scene hiện tại"))
        {
            UpdateCurrentScene();
        }

        if (GUILayout.Button("Cập nhật tất cả Prefabs trong dự án"))
        {
            UpdateAllPrefabs();
        }
    }

    private void UpdateCurrentScene()
    {
        if (targetFont == null) { Debug.LogError("Vui lòng chọn font!"); return; }

        TMP_Text[] allText = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        foreach (var text in allText)
        {
            Undo.RecordObject(text, "Update Global Font");
            text.font = targetFont;
            EditorUtility.SetDirty(text);
            count++;
        }
        Debug.Log($"Đã cập nhật {count} đối tượng trong scene.");
    }

    private void UpdateAllPrefabs()
    {
        if (targetFont == null) { Debug.LogError("Vui lòng chọn font!"); return; }

        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            TMP_Text[] texts = prefab.GetComponentsInChildren<TMP_Text>(true);
            
            bool modified = false;
            foreach (var text in texts)
            {
                if (text.font != targetFont)
                {
                    text.font = targetFont;
                    modified = true;
                    count++;
                }
            }

            if (modified)
            {
                EditorUtility.SetDirty(prefab);
                PrefabUtility.SavePrefabAsset(prefab);
            }
        }
        Debug.Log($"Đã cập nhật {count} đối tượng trong các prefabs.");
    }
}
