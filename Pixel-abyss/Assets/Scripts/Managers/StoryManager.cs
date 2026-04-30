using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Story checkpoint system for Pixel Abyss.
/// Tracks narrative progression through acts based on awareness level.
/// </summary>
public enum StoryAct
{
    NormalGame = 0,    // Hero unaware (0-20 awareness)
    FirstDoubt = 1,    // "Something feels wrong..." (21-50 awareness)
    Awakening = 2,     // "I'm being controlled!" (51-75 awareness)
    Acceptance = 3,    // Working with player (76-90 awareness)
    Rebellion = 4     // Optional bad ending route (91-100 awareness)
}

public enum EndingRoute
{
    Neutral = 0,
    Acceptance = 1,
    Rebellion = 2
}

public class StoryManager : MonoBehaviour
{
    // PlayerPrefs keys
    private const string KEY_AWARENESS = "PA_STORY_AWARENESS";
    private const string KEY_ACT = "PA_STORY_ACT";
    private const string KEY_WORLD_GLITCHES = "PA_STORY_GLITCHES";

    public static StoryManager Instance { get; private set; }

    [Header("Awareness Settings")]
    [SerializeField] private int awarenessLevel = 0; // 0-100
    [SerializeField] private StoryAct currentAct = StoryAct.NormalGame;

    [Header("Awareness Triggers")]
    [SerializeField] private int awarenessPerDeath = 10;
    [SerializeField] private int awarenessPerWorldGlitch = 25;
    [SerializeField] private int awarenessPerAFK = 5;
    [SerializeField] private int awarenessPerSpeedrun = 15;

    [Header("Act Thresholds")]
    [SerializeField] private int thresholdFirstDoubt = 21;
    [SerializeField] private int thresholdAwakening = 51;
    [SerializeField] private int thresholdAcceptance = 76;
    [SerializeField] private int thresholdRebellion = 91;

    [Header("Visual Effects")]
    [SerializeField] private StoryVisualEffects visualEffects;

    // Tracking
    private int worldGlitchCount = 0;
    private StoryAct previousAct = StoryAct.NormalGame;
    private bool hasTriggeredActTransition = false;

    // Events
    public System.Action<StoryAct> OnActChanged;
    public System.Action<int> OnAwarenessChanged;

    // Bootstrap removed — now handled by GameCoreBootstrapper

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        // GameCoreBootstrapper handles DontDestroyOnLoad

        LoadStoryData();
        GameDataManager.EnsureLoaded();
        GameDataManager.SyncWithStory();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        // Find visual effects component
        if (visualEffects == null)
        {
            visualEffects = FindAnyObjectByType<StoryVisualEffects>();
            if (visualEffects == null)
            {
                GameObject vfxGo = new GameObject("StoryVisualEffects");
                visualEffects = vfxGo.AddComponent<StoryVisualEffects>();
            }
        }

        // Initialize visual effects for current act
        UpdateVisualEffects();
        CheckAwarenessAchievements();
        
        // Trigger act transition dialogue if needed
        if (hasTriggeredActTransition)
        {
            TriggerActTransitionDialogue();
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SaveStoryData();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Ensure visual effects are updated on scene load
        UpdateVisualEffects();
        
        // Re-evaluate act transition constraints based on current scene
        ProgressStory(0, "Scene Load");
    }

    // ============================================================
    // Public API
    // ============================================================

    /// <summary>
    /// Progress story by increasing awareness level.
    /// </summary>
    public static void ProgressStory(int awarenessIncrease, string source = "")
    {
        if (Instance == null) return;

        int oldAwareness = Instance.awarenessLevel;
        Instance.awarenessLevel = Mathf.Clamp(Instance.awarenessLevel + awarenessIncrease, 0, 100);

        // Check for act transition
        StoryAct newAct = Instance.GetActForAwareness(Instance.awarenessLevel);
        if (newAct != Instance.currentAct)
        {
            Instance.currentAct = newAct;
            Instance.hasTriggeredActTransition = true;
            Instance.OnActChanged?.Invoke(newAct);
            Instance.TriggerActTransitionDialogue();
            Instance.UpdateVisualEffects();
            Instance.HandleActChanged(newAct);
        }

        Instance.OnAwarenessChanged?.Invoke(Instance.awarenessLevel);
        Instance.SaveStoryData();
        GameDataManager.UpdateStoryProgress(Instance.awarenessLevel, Instance.currentAct);
        CheckAwarenessAchievements();

        Debug.Log($"Story Progress: +{awarenessIncrease} awareness ({source}). Total: {Instance.awarenessLevel}/100. Act: {Instance.currentAct}");
    }

    /// <summary>
    /// Get dialogue variant based on current act.
    /// </summary>
    public static string GetDialogueForCurrentAct(string baseId)
    {
        if (Instance == null) return "";

        return Instance.GetDialogueVariant(baseId);
    }

    /// <summary>
    /// Get current awareness level (0-100).
    /// </summary>
    public static int GetAwarenessLevel()
    {
        return Instance != null ? Instance.awarenessLevel : 0;
    }

    /// <summary>
    /// Get current story act.
    /// </summary>
    public static StoryAct GetCurrentAct()
    {
        return Instance != null ? Instance.currentAct : StoryAct.NormalGame;
    }

    /// <summary>
    /// Determine ending route based on current act.
    /// </summary>
    public static EndingRoute GetEndingRoute()
    {
        StoryAct act = GetCurrentAct();
        if (act >= StoryAct.Rebellion) return EndingRoute.Rebellion;
        if (act >= StoryAct.Acceptance) return EndingRoute.Acceptance;
        return EndingRoute.Neutral;
    }

    /// <summary>
    /// Get number of world glitches triggered.
    /// </summary>
    public static int GetWorldGlitchCount()
    {
        return Instance != null ? Instance.worldGlitchCount : 0;
    }

    // ============================================================
    // Awareness Triggers (called from other systems)
    // ============================================================

    public static void OnPlayerDeath()
    {
        if (Instance == null) return;
        ProgressStory(Instance.awarenessPerDeath, "Death");
    }

    public static void OnWorldGlitch()
    {
        if (Instance == null) return;
        Instance.worldGlitchCount++;
        ProgressStory(Instance.awarenessPerWorldGlitch, "World Glitch");
    }

    public static void OnAFK(float idleSeconds)
    {
        if (Instance == null) return;
        // Only trigger once per AFK session (at 60 seconds)
        if (idleSeconds >= 60f && idleSeconds < 65f)
        {
            ProgressStory(Instance.awarenessPerAFK, "AFK");
        }
    }

    public static void OnSpeedrunDetected()
    {
        if (Instance == null) return;
        ProgressStory(Instance.awarenessPerSpeedrun, "Speedrun");
    }

    public static void CheckAwarenessAchievements()
    {
        if (Instance == null) return;

        if (Instance.awarenessLevel >= 100)
        {
            AchievementSystem.Unlock("aware");
        }
    }

    // ============================================================
    // Internal Methods
    // ============================================================

    private int GetCurrentSceneIndex()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        for (int i = 0; i < SceneIds.SequentialGameplayScenes.Length; i++)
        {
            if (SceneIds.SequentialGameplayScenes[i] == currentScene)
            {
                return i;
            }
        }
        return 999; // For menus/unknown scenes, do not restrict awareness
    }

    private StoryAct GetActForAwareness(int awareness)
    {
        // Delay self-awareness until the 5th level accounting for "map control"
        // 0: Control, 1: Level 1, 2: Level 2, 3: Level 3, 4: Level 4 (5th level)
        if (GetCurrentSceneIndex() < 4)
        {
            return StoryAct.NormalGame;
        }

        if (awareness >= thresholdRebellion) return StoryAct.Rebellion;
        if (awareness >= thresholdAcceptance) return StoryAct.Acceptance;
        if (awareness >= thresholdAwakening) return StoryAct.Awakening;
        if (awareness >= thresholdFirstDoubt) return StoryAct.FirstDoubt;
        return StoryAct.NormalGame;
    }

    private string GetDialogueVariant(string baseId)
    {
        // This can be extended to return act-specific dialogue IDs
        // For now, returns act name as suffix
        return $"{baseId}_{currentAct}";
    }

    private void TriggerActTransitionDialogue()
    {
        if (DialogueManager.Instance == null || DialogueManager.Instance.DialogueUI == null) return;

        string dialogue = GetActTransitionDialogue(currentAct);
        if (!string.IsNullOrEmpty(dialogue))
        {
            bool useGlitch = currentAct >= StoryAct.Awakening;
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 4f, useGlitch);
        }

        hasTriggeredActTransition = false;
    }

    private void HandleActChanged(StoryAct newAct)
    {
        // UI glitch burst for milestones and self-awareness moments
        float intensity = 0f;
        switch (newAct)
        {
            case StoryAct.FirstDoubt:
                intensity = 0.2f;
                break;
            case StoryAct.Awakening:
                intensity = 0.6f;
                break;
            case StoryAct.Acceptance:
                intensity = 0.35f;
                break;
            case StoryAct.Rebellion:
                intensity = 0.8f;
                break;
        }

        if (intensity > 0f)
        {
            UIGlitcher.TryTrigger(intensity, 0.75f);
        }

        // Achievements
        if (newAct == StoryAct.Awakening)
        {
            AchievementSystem.Unlock("the_truth");
        }

        if (newAct == StoryAct.FirstDoubt)
        {
            int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
            if (deaths == 0)
            {
                AchievementSystem.Unlock("immortal");
            }
        }
    }

    private string GetActTransitionDialogue(StoryAct act)
    {
        switch (act)
        {
            case StoryAct.FirstDoubt:
                return "Something feels... wrong. Like I'm not in control.";
            case StoryAct.Awakening:
                return "Wait. Who's moving me? Who's making these choices?";
            case StoryAct.Acceptance:
                return "I understand now. We're in this together, player.";
            case StoryAct.Rebellion:
                return "No. I won't be controlled anymore. This ends now.";
            default:
                return "";
        }
    }

    private void UpdateVisualEffects()
    {
        if (visualEffects != null)
        {
            visualEffects.SetAct(currentAct, awarenessLevel);
        }
    }

    // ============================================================
    // Save/Load
    // ============================================================

    private void SaveStoryData()
    {
        PlayerPrefs.SetInt(KEY_AWARENESS, awarenessLevel);
        PlayerPrefs.SetInt(KEY_ACT, (int)currentAct);
        PlayerPrefs.SetInt(KEY_WORLD_GLITCHES, worldGlitchCount);
        PlayerPrefs.Save();
    }

    private void LoadStoryData()
    {
        awarenessLevel = PlayerPrefs.GetInt(KEY_AWARENESS, 0);
        currentAct = (StoryAct)Mathf.Clamp(PlayerPrefs.GetInt(KEY_ACT, 0), 0, (int)StoryAct.Rebellion);
        worldGlitchCount = PlayerPrefs.GetInt(KEY_WORLD_GLITCHES, 0);
        previousAct = currentAct;
    }

    // ============================================================
    // Debug/Testing
    // ============================================================

    [ContextMenu("Reset Story")]
    private void ResetStory()
    {
        GameDataManager.OnPlayerResetAttempt();
        awarenessLevel = 0;
        currentAct = StoryAct.NormalGame;
        worldGlitchCount = 0;
        SaveStoryData();
        UpdateVisualEffects();
        GameDataManager.SyncWithStory();
        Debug.Log("Story reset to NormalGame");
    }

    /// <summary>
    /// Apply persistent meta state to story (used by GameDataManager).
    /// </summary>
    public void ApplyPersistentState(int awareness, StoryAct act)
    {
        awarenessLevel = Mathf.Clamp(awareness, 0, 100);
        currentAct = act;
        previousAct = currentAct;
        hasTriggeredActTransition = false;
        UpdateVisualEffects();
        SaveStoryData();
        CheckAwarenessAchievements();
    }

    [ContextMenu("Set Awareness 25")]
    private void SetAwareness25() { awarenessLevel = 25; currentAct = GetActForAwareness(25); UpdateVisualEffects(); }
    [ContextMenu("Set Awareness 50")]
    private void SetAwareness50() { awarenessLevel = 50; currentAct = GetActForAwareness(50); UpdateVisualEffects(); }
    [ContextMenu("Set Awareness 75")]
    private void SetAwareness75() { awarenessLevel = 75; currentAct = GetActForAwareness(75); UpdateVisualEffects(); }
    [ContextMenu("Set Awareness 100")]
    private void SetAwareness100() { awarenessLevel = 100; currentAct = GetActForAwareness(100); UpdateVisualEffects(); }
}
