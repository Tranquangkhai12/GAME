using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton dialogue manager for Pixel Abyss.
/// Tracks player statistics and manages dialogue queue from world triggers.
/// </summary>
public class DialogueManager : MonoBehaviour
{
    // PlayerPrefs keys
    private const string KEY_DEATHS = "PA_DLG_DEATHS";
    private const string KEY_TOTAL_PLAYTIME = "PA_DLG_TOTAL_TIME";
    private const string KEY_DAMAGE_TAKEN = "PA_DLG_DAMAGE";
    private const string KEY_JUMP_COUNT = "PA_DLG_JUMPS";
    private const string KEY_TRIGGERED_IDS = "PA_DLG_TRIGGERED";

    public static DialogueManager Instance { get; private set; }

    [Header("UI Reference")]
    [SerializeField] private DialogueUI dialogueUI;
    public DialogueUI DialogueUI => dialogueUI; // Public accessor for behavior tracker

    [Header("Settings")]
    [SerializeField] private bool pausePlayerDuringDialogue = false;
    [SerializeField] private float autoSaveInterval = 5f;

    [Header("Meta Integration")]
    [SerializeField] private bool autoGlitchInAwakening = true;
    [SerializeField] private bool triggerUIGlitchOnImportantLines = true;
    [SerializeField] private float uiGlitchIntensity = 0.35f;
    [SerializeField] private float uiGlitchDuration = 0.5f;
    [SerializeField] private bool pauseOnGlitchLines = false;

    // --- Persistent Statistics ---
    public int DeathCount { get; private set; }
    public float TotalPlaytime { get; private set; }
    public int TotalDamageTaken { get; private set; }
    public int TotalJumpCount { get; private set; }

    // --- Session Statistics ---
    public float SessionPlaytime { get; private set; }
    public float IdleTime { get; private set; }
    public int SessionJumpCount { get; private set; }
    public int SessionDamageTaken { get; private set; }

    // --- Trigger Tracking ---
    private HashSet<string> triggeredIds = new HashSet<string>();


    // --- Dialogue Queue ---
    private Queue<DialogueData.DialogueVariant> dialogueQueue = new Queue<DialogueData.DialogueVariant>();
    private bool isProcessingDialogue = false;

    // --- Input Blocking ---
    private PlayerController playerController;
    private float lastInputTime;
    private float saveTimer;

    void Awake()
    {
        // Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Load saved data
        LoadStatistics();
        LoadTriggeredIds();

        // Listen for scene changes
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Find or create DialogueUI
        if (dialogueUI == null)
        {
            dialogueUI = FindAnyObjectByType<DialogueUI>();
            if (dialogueUI == null)
            {
                dialogueUI = DialogueUI.CreateRuntimeUI();
            }
        }

        GameDataManager.EnsureLoaded();

        // Initialize for current scene
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        // Sync meta stats and display any pending meta messages
        GameDataManager.AddPlaytime(0f);
        GameDataManager.UpdateStoryProgress(StoryManager.GetAwarenessLevel(), StoryManager.GetCurrentAct());
        GameDataManager.NotifyDialogueReady();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SaveStatistics();
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Find player controller
        playerController = FindAnyObjectByType<PlayerController>();

        // Reset session stats
        SessionPlaytime = 0f;
        SessionJumpCount = 0;
        SessionDamageTaken = 0;
        lastInputTime = Time.unscaledTime;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        SessionPlaytime += dt;
        TotalPlaytime += dt;
        GameDataManager.AddPlaytime(dt);

        // Track idle time
        if (HasAnyInput())
        {
            lastInputTime = Time.unscaledTime;
            IdleTime = 0f;
        }
        else
        {
            IdleTime = Time.unscaledTime - lastInputTime;
        }

        // Auto-save
        saveTimer += dt;
        if (saveTimer >= autoSaveInterval)
        {
            saveTimer = 0f;
            SaveStatistics();
            GameDataManager.Save();
        }

        // Process dialogue queue
        if (!isProcessingDialogue && dialogueQueue.Count > 0)
        {
            ProcessNextDialogue();
        }

        // Display any pending meta-narrative messages (reset/deletion/corruption)
        GameDataManager.NotifyDialogueReady();
    }

    // ============================================================
    // Statistics Tracking (called from PlayerController)
    // ============================================================

    public void RecordDeath()
    {
        DeathCount++;
        GameDataManager.RecordDeath();
        SaveStatistics();
    }

    public void RecordJump()
    {
        SessionJumpCount++;
        TotalJumpCount++;
    }

    public void RecordDamage(int damage)
    {
        SessionDamageTaken += damage;
        TotalDamageTaken += damage;
    }

    // ============================================================
    // Dialogue Management
    // ============================================================

    /// <summary>
    /// Request a dialogue to be shown. Will queue if another is playing.
    /// </summary>
    public void RequestDialogue(DialogueData dialogueData, string triggerId)
    {
        if (dialogueData == null) return;

        // Check if trigger should only fire once
        if (dialogueData.onlyOnce && HasTriggered(triggerId))
        {
            return;
        }

        // Find matching variant based on conditions
        DialogueData.DialogueVariant variant = EvaluateDialogueVariant(dialogueData, triggerId);
        if (variant == null) return;

        // Mark as triggered
        if (!string.IsNullOrEmpty(triggerId))
        {
            MarkTriggered(triggerId);
        }

        // Queue dialogue
        dialogueQueue.Enqueue(variant);
    }

    private DialogueData.DialogueVariant EvaluateDialogueVariant(DialogueData dialogueData, string triggerId)
    {
        if (dialogueData.variants == null || dialogueData.variants.Count == 0)
        {
            return null;
        }

        // Check variants in order - first matching condition wins
        foreach (var variant in dialogueData.variants)
        {
            if (EvaluateCondition(variant.condition))
            {
                return variant;
            }
        }

        // Fallback: use first variant if no conditions match (or if first has no condition)
        if (dialogueData.variants.Count > 0 && string.IsNullOrEmpty(dialogueData.variants[0].condition))
        {
            return dialogueData.variants[0];
        }

        return null;
    }

    private bool EvaluateCondition(string condition)
    {
        if (string.IsNullOrEmpty(condition)) return true;

        // Support AND conditions using "&&"
        condition = condition.Trim().ToLower();
        if (condition.Contains("&&"))
        {
            string[] andParts = condition.Split(new[] { "&&" }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in andParts)
            {
                if (!EvaluateSingleCondition(part))
                {
                    return false;
                }
            }
            return true;
        }

        return EvaluateSingleCondition(condition);
    }

    private bool EvaluateSingleCondition(string condition)
    {
        if (string.IsNullOrEmpty(condition)) return true;

        // Simple condition parser: supports "deaths > 5", "playtime > 300", "jumps > 50", "damage > 100", "idle > 10"
        // Also supports "firstTime" for trigger-based checks
        condition = condition.Trim().ToLower();

        // First time check (handled by trigger system, but can be explicit)
        if (condition == "firsttime") return true;

        // Parse numeric conditions
        string[] operators = { ">=", "<=", ">", "<", "==", "!=" };
        string op = "";
        string[] parts = null;

        foreach (var opCheck in operators)
        {
            if (condition.Contains(opCheck))
            {
                op = opCheck;
                parts = condition.Split(new[] { opCheck }, System.StringSplitOptions.None);
                break;
            }
        }

        if (parts == null || parts.Length != 2) return true; // Default to true if parse fails

        string stat = parts[0].Trim();
        if (!float.TryParse(parts[1].Trim(), out float value)) return true;

        float statValue = GetStatValue(stat);
        return CompareValues(statValue, value, op);
    }

    private float GetStatValue(string stat)
    {
        switch (stat)
        {
            case "deaths": return DeathCount;
            case "behaviordeaths": return PlayerBehaviorTracker.TotalDeaths;
            case "playtime": return TotalPlaytime;
            case "sessionplaytime": return SessionPlaytime;
            case "jumps": return TotalJumpCount;
            case "sessionjumps": return SessionJumpCount;
            case "damage": return TotalDamageTaken;
            case "sessiondamage": return SessionDamageTaken;
            case "idle": return IdleTime;
            case "behavioridle": return PlayerBehaviorTracker.CurrentIdleTime;
            case "suspicious": return PlayerBehaviorTracker.SuspiciousActions;
            case "awareness": return StoryManager.GetAwarenessLevel();
            case "act": return (int)StoryManager.GetCurrentAct();
            default: return 0f;
        }
    }

    private bool CompareValues(float a, float b, string op)
    {
        switch (op)
        {
            case ">": return a > b;
            case ">=": return a >= b;
            case "<": return a < b;
            case "<=": return a <= b;
            case "==": return Mathf.Approximately(a, b);
            case "!=": return !Mathf.Approximately(a, b);
            default: return true;
        }
    }

    private void ProcessNextDialogue()
    {
        if (dialogueQueue.Count == 0) return;

        isProcessingDialogue = true;
        DialogueData.DialogueVariant variant = dialogueQueue.Dequeue();

        StoryAct currentAct = StoryManager.GetCurrentAct();
        bool useGlitch = variant.useGlitchEffect || (autoGlitchInAwakening && currentAct >= StoryAct.Awakening);
        bool shouldPause = pausePlayerDuringDialogue || (pauseOnGlitchLines && useGlitch);
        bool playerWasEnabledBeforeLine = false;

        // Pause player if needed
        if (shouldPause && playerController != null)
        {
            playerWasEnabledBeforeLine = playerController.enabled;
            playerController.enabled = false;
        }

        // Show dialogue
        if (dialogueUI != null)
        {
            dialogueUI.ShowLine(variant.text, variant.displayDuration, useGlitch);

            if (useGlitch && triggerUIGlitchOnImportantLines)
            {
                UIGlitcher.TryTrigger(uiGlitchIntensity, uiGlitchDuration);
            }
        }

        // Resume after dialogue
        StartCoroutine(ResumeAfterDialogue(variant.displayDuration, shouldPause, playerWasEnabledBeforeLine));
    }

    private System.Collections.IEnumerator ResumeAfterDialogue(float duration, bool shouldResumePlayer, bool playerWasEnabledBeforeLine)
    {
        yield return new WaitForSecondsRealtime(duration + 0.5f); // Extra buffer for fade

        if (shouldResumePlayer && playerController != null && playerWasEnabledBeforeLine)
        {
            playerController.enabled = true;
        }

        isProcessingDialogue = false;
    }

    // ============================================================
    // Trigger Tracking
    // ============================================================

    public bool HasTriggered(string triggerId)
    {
        if (string.IsNullOrEmpty(triggerId)) return false;
        return triggeredIds.Contains(triggerId);
    }

    public void MarkTriggered(string triggerId)
    {
        if (string.IsNullOrEmpty(triggerId)) return;
        triggeredIds.Add(triggerId);
        SaveTriggeredIds();
        GameDataManager.MarkDialogueTriggered(triggerId);
    }

    // ============================================================
    // Input Detection
    // ============================================================

    private bool HasAnyInput()
    {
        if (Input.touchCount > 0) return true;
        if (Input.anyKeyDown) return true;
        if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f) return true;
        if (Input.GetButtonDown("Jump")) return true;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) return true;
        return false;
    }

    // ============================================================
    // Save/Load
    // ============================================================

    private void SaveStatistics()
    {
        PlayerPrefs.SetInt(KEY_DEATHS, DeathCount);
        PlayerPrefs.SetFloat(KEY_TOTAL_PLAYTIME, TotalPlaytime);
        PlayerPrefs.SetInt(KEY_DAMAGE_TAKEN, TotalDamageTaken);
        PlayerPrefs.SetInt(KEY_JUMP_COUNT, TotalJumpCount);
        PlayerPrefs.Save();
    }

    private void LoadStatistics()
    {
        DeathCount = PlayerPrefs.GetInt(KEY_DEATHS, 0);
        TotalPlaytime = PlayerPrefs.GetFloat(KEY_TOTAL_PLAYTIME, 0f);
        TotalDamageTaken = PlayerPrefs.GetInt(KEY_DAMAGE_TAKEN, 0);
        TotalJumpCount = PlayerPrefs.GetInt(KEY_JUMP_COUNT, 0);
    }

    private void SaveTriggeredIds()
    {
        // Store as comma-separated string (simple but works)
        string ids = string.Join(",", triggeredIds);
        PlayerPrefs.SetString(KEY_TRIGGERED_IDS, ids);
        PlayerPrefs.Save();
    }

    private void LoadTriggeredIds()
    {
        triggeredIds.Clear();
        string ids = PlayerPrefs.GetString(KEY_TRIGGERED_IDS, "");
        if (!string.IsNullOrEmpty(ids))
        {
            string[] parts = ids.Split(',');
            foreach (string id in parts)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    triggeredIds.Add(id);
                }
            }
        }

        GameDataManager.ImportTriggeredIds(triggeredIds);

        // Merge back any persistent meta triggers into this session
        foreach (string id in GameDataManager.GetTriggeredDialogues())
        {
            if (!string.IsNullOrEmpty(id)) triggeredIds.Add(id);
        }

        SaveTriggeredIds();
    }

    // ============================================================
    // Public API for External Queries
    // ============================================================

    public float GetTimeInArea(float areaEnterTime)
    {
        return Time.unscaledTime - areaEnterTime;
    }

    public int GetSkillLevel()
    {
        // Simple skill calculation: lower damage = higher skill
        if (TotalPlaytime < 60f) return 0; // New player
        float damagePerMinute = TotalDamageTaken / (TotalPlaytime / 60f);
        if (damagePerMinute < 10f) return 3; // Expert
        if (damagePerMinute < 25f) return 2; // Intermediate
        return 1; // Beginner
    }
}
