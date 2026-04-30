using UnityEngine;

/// <summary>
/// Helper class to load DialogueData assets from Resources folder.
/// Add to any bootstrap/manager that needs access to dialogue assets.
/// </summary>
public static class DialogueDataLoader
{
    private const string DialoguesPath = "Dialogues/";
    
    /// <summary>
    /// Load a specific dialogue by trigger ID.
    /// </summary>
    public static DialogueData Load(string triggerId)
    {
        return Resources.Load<DialogueData>(DialoguesPath + triggerId);
    }
    
    /// <summary>
    /// Load all dialogue assets from Resources/Dialogues folder.
    /// </summary>
    public static DialogueData[] LoadAll()
    {
        return Resources.LoadAll<DialogueData>(DialoguesPath);
    }
    
    /// <summary>
    /// Preload all dialogues into memory (call during loading screen).
    /// </summary>
    public static void PreloadAll()
    {
        DialogueData[] all = LoadAll();
        Debug.Log($"[DialogueDataLoader] Preloaded {all.Length} dialogue assets");
    }
}
