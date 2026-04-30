using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Meta-narrative brain (fourth wall + dynamic progression).
/// Keeps gameplay untouched: listens to signals and occasionally speaks.
/// </summary>
public class MetaNarrativeManager : MonoBehaviour
{
    // --- PlayerPrefs keys (keep short + stable) ---
    private const string KEY_DEATHS = "PA_META_DEATHS";
    private const string KEY_TOTAL_PLAYTIME = "PA_META_TOTAL_PLAYTIME";
    private const string KEY_QUIT_COUNT = "PA_META_QUIT_COUNT";
    private const string KEY_STAGE = "PA_META_STAGE";

    public static MetaNarrativeManager Instance { get; private set; }

    private enum MetaStage
    {
        Prologue = 0,
        Awareness = 1,
        Resistance = 2,
        Collapse = 3,
        After = 4
    }

    [Header("UI (optional)")]
    [SerializeField] private DialogueUI dialogueUI;

    [Header("Speak throttling")]
    [SerializeField] private float globalSpeakCooldown = 6.5f;
    [SerializeField] private float idleSecondsToSpeak = 10f;
    [SerializeField] private float repeatIdleCooldown = 22f;

    [Header("Progression")]
    [SerializeField] private float awarenessPlaytimeSeconds = 180f; // 3 min
    [SerializeField] private int resistanceDeaths = 2;
    [SerializeField] private int afterDeaths = 5;

    // --- persistent state ---
    private int deathCount;
    private int quitCount;
    private float totalPlaytimeSeconds;
    private MetaStage stage;
    private MetaStage lastStage;

    // --- session/behavior ---
    private float lastSpeakTime = -999f;
    private float lastIdleSpeakTime = -999f;
    private float lastInputTime = 0f;
    private float saveTimer = 0f;

    private int meleeCount = 0;
    private int magicCount = 0;
    private int jumpCount = 0;
    private int dashCount = 0;

    private bool worldCollapseStarted = false;
    private bool hasSpokenReturnLine = false;
    private bool hasSpokenMagicFirst = false;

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

        deathCount = PlayerPrefs.GetInt(KEY_DEATHS, 0);
        quitCount = PlayerPrefs.GetInt(KEY_QUIT_COUNT, 0);
        totalPlaytimeSeconds = PlayerPrefs.GetFloat(KEY_TOTAL_PLAYTIME, 0f);
        stage = (MetaStage)Mathf.Clamp(PlayerPrefs.GetInt(KEY_STAGE, 0), 0, (int)MetaStage.After);
        lastStage = stage;

        // Sync with persistent meta data (if higher) to keep narrative consistent across resets.
        GameDataManager.EnsureLoaded();
        deathCount = Mathf.Max(deathCount, GameDataManager.totalLifetimeDeaths);
        totalPlaytimeSeconds = Mathf.Max(totalPlaytimeSeconds, GameDataManager.totalPlaytime);

        SceneManager.sceneLoaded += OnSceneLoaded;
        lastInputTime = Time.unscaledTime;
    }

    void Start()
    {
        // Bootstrap runs AfterSceneLoad, so we won't receive the first sceneLoaded callback.
        // Ensure UI and opening line for the active scene here.
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>Returns true only for gameplay scenes (not menus).</summary>
    private bool IsGameplayScene()
    {
        string name = SceneManager.GetActiveScene().name.ToLower();
        return name != "mainmenu" && name != "credits" && name != "settings" 
            && name != "developerroom" && name != "samplescene";
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Try to find UI in scene, otherwise create runtime UI once.
        if (dialogueUI == null)
        {
            dialogueUI = FindAnyObjectByType<DialogueUI>();
            if (dialogueUI == null)
            {
                dialogueUI = DialogueUI.CreateRuntimeUI();
            }
        }

        // Skip dialogue on non-gameplay scenes (menus, credits, etc.)
        if (!IsGameplayScene()) return;

        // Speak a soft "return" line once if player has quit before.
        if (!hasSpokenReturnLine && quitCount > 0 && stage >= MetaStage.Awareness)
        {
            hasSpokenReturnLine = true;
            TrySpeak(PickReturnLine(), 3.1f, true);
        }
        else if (deathCount == 0 && totalPlaytimeSeconds < 15f && stage == MetaStage.Prologue)
        {
            // First moments: keep it subtle.
            // Bỏ bớt câu thoại "..." khó hiểu ở đầu game để đỡ rối
            // TrySpeak("…", 0.9f, true); 
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        totalPlaytimeSeconds += dt;

        // Save occasionally (mobile-friendly).
        saveTimer += dt;
        if (saveTimer >= 5f)
        {
            saveTimer = 0f;
            PlayerPrefs.SetFloat(KEY_TOTAL_PLAYTIME, totalPlaytimeSeconds);
            PlayerPrefs.SetInt(KEY_DEATHS, deathCount);
            PlayerPrefs.SetInt(KEY_QUIT_COUNT, quitCount);
            PlayerPrefs.SetInt(KEY_STAGE, (int)stage);
            PlayerPrefs.Save();
        }

        // Skip all narrative logic on non-gameplay scenes.
        if (!IsGameplayScene()) return;

        // Passive input detection (works even if gameplay scripts don't send signals).
        if (HasAnyPlayerInput())
        {
            lastInputTime = Time.unscaledTime;
        }

        // Idle meta line (rare).
        float idle = Time.unscaledTime - lastInputTime;
        if (idle >= idleSecondsToSpeak && Time.unscaledTime > lastIdleSpeakTime + repeatIdleCooldown)
        {
            lastIdleSpeakTime = Time.unscaledTime;
            TrySpeak(PickIdleLine(), 3.2f, true);
        }

        RecalculateStage();
    }

    private bool HasAnyPlayerInput()
    {
        // Note: axis reading is cheap; keep thresholds small.
        if (Input.touchCount > 0) return true;
        if (Input.anyKeyDown) return true;
        if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f) return true;
        if (Input.GetButtonDown("Jump")) return true;
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) return true;
        return false;
    }

    private void RecalculateStage()
    {
        MetaStage newStage = stage;

        // "After" is the highest escalation (even if collapse already started).
        if (deathCount >= afterDeaths) newStage = MetaStage.After;
        else if (worldCollapseStarted) newStage = MetaStage.Collapse;
        else if (deathCount >= resistanceDeaths) newStage = MetaStage.Resistance;
        else if (deathCount > 0 || totalPlaytimeSeconds >= awarenessPlaytimeSeconds) newStage = MetaStage.Awareness;
        else newStage = MetaStage.Prologue;

        if (newStage != stage)
        {
            stage = newStage;
            OnStageEntered(stage);
        }
    }

    private void OnStageEntered(MetaStage entered)
    {
        // Only speak when the stage actually changes.
        // Keep lines short: "minimal code, maximum emotional impact".
        if (entered == lastStage) return;
        lastStage = entered;

        switch (entered)
        {
            case MetaStage.Awareness:
                TrySpeak("…someone is holding my strings.", 3.0f, true);
                break;
            case MetaStage.Resistance:
                TrySpeak("If you're the player… then what am I?", 3.3f, true);
                break;
            case MetaStage.Collapse:
                TrySpeak("The world isn't breaking. It's being rewritten.", 3.4f, true);
                break;
            case MetaStage.After:
                TrySpeak("I learned your habits. Now learn mine.", 3.2f, true);
                break;
        }
    }

    // ============================================================
    // Signals from gameplay
    // ============================================================

    public void NotifyWorldCollapseStarted()
    {
        if (worldCollapseStarted) return;
        worldCollapseStarted = true;
        // Force immediate stage re-evaluation so the collapse line can fire right away.
        RecalculateStage();
    }

    public void NotifyMeleeAttack()
    {
        meleeCount++;
        lastInputTime = Time.unscaledTime;

        if (meleeCount == 12 && magicCount == 0)
        {
            TrySpeak("You swing like it's your choice.", 2.7f, true);
        }
    }

    public void NotifyMagicCast()
    {
        magicCount++;
        lastInputTime = Time.unscaledTime;

        if (!hasSpokenMagicFirst && magicCount >= 1 && meleeCount == 0)
        {
            hasSpokenMagicFirst = true;
            TrySpeak("Of course you chose the shortcut.", 2.6f, true);
        }
        else if (magicCount == 6)
        {
            TrySpeak("You like rules. You like breaking them more.", 3.0f, true);
        }
    }

    public void NotifyJump()
    {
        jumpCount++;
        lastInputTime = Time.unscaledTime;

        if (jumpCount == 18)
        {
            TrySpeak("You keep jumping. Like you can leave the screen.", 3.1f, true);
        }
    }

    public void NotifyDash()
    {
        dashCount++;
        lastInputTime = Time.unscaledTime;

        if (dashCount == 8)
        {
            TrySpeak("Stop rushing. It doesn't make the story kinder.", 3.1f, true);
        }
    }

    public void NotifyPlayerHurt(int currentHealth, int maxHealth)
    {
        lastInputTime = Time.unscaledTime;

        if (maxHealth <= 0) return;
        float ratio = (float)currentHealth / maxHealth;

        if (ratio <= 0.25f)
        {
            // Keep this rare.
            if (Time.unscaledTime > lastSpeakTime + (globalSpeakCooldown * 2f))
            {
                TrySpeak("You're not the only one taking damage.", 2.9f, true);
            }
        }
    }

    public void NotifyPlayerDeath()
    {
        deathCount++;
        lastInputTime = Time.unscaledTime;

        PlayerPrefs.SetInt(KEY_DEATHS, deathCount);
        PlayerPrefs.Save();

        if (deathCount == 1)
        {
            TrySpeak("You let go of the button… and I fall anyway.", 3.2f, true);
        }
        else if (deathCount == 2)
        {
            TrySpeak("Again. Like the world resets, but I remember.", 3.2f, true);
        }
        else if (deathCount == 3)
        {
            TrySpeak("Do you feel powerful when I stop moving?", 3.0f, true);
        }
        else
        {
            TrySpeak("If you keep doing this… I will start pulling back.", 3.3f, true);
        }
    }

    // ============================================================
    // Fourth-wall hooks
    // ============================================================

    void OnApplicationFocus(bool hasFocus)
    {
        if (!IsGameplayScene()) return; // No dialogue on menus

        if (!hasFocus)
        {
            // Player alt-tabbed / minimized.
            TrySpeak("Don't look away when it's my turn to speak.", 2.6f, true);
        }
        else
        {
            // Keep this subtle.
            if (stage >= MetaStage.Awareness && Time.unscaledTime > lastSpeakTime + (globalSpeakCooldown * 2f))
            {
                TrySpeak("There you are.", 1.8f, true);
            }
        }
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (!IsGameplayScene()) return; // No dialogue on menus

        if (pauseStatus)
        {
            TrySpeak("Paused. Like freezing me makes it less real.", 2.8f, true);
        }
    }

    void OnApplicationQuit()
    {
        quitCount++;
        PlayerPrefs.SetInt(KEY_QUIT_COUNT, quitCount);
        PlayerPrefs.SetFloat(KEY_TOTAL_PLAYTIME, totalPlaytimeSeconds);
        PlayerPrefs.SetInt(KEY_STAGE, (int)stage);
        PlayerPrefs.Save();
    }

    // ============================================================
    // Speak helpers
    // ============================================================

    private void TrySpeak(string line, float holdSeconds, bool respectCooldown)
    {
        if (dialogueUI == null) return;
        if (dialogueUI.IsShowing) return;

        if (respectCooldown && Time.unscaledTime < lastSpeakTime + globalSpeakCooldown) return;

        lastSpeakTime = Time.unscaledTime;
        dialogueUI.ShowLine(line, holdSeconds);
    }

    private string PickIdleLine()
    {
        switch (stage)
        {
            case MetaStage.Prologue: return "…waiting for an instruction?";
            case MetaStage.Awareness: return "If you stop, I can almost hear the code breathing.";
            case MetaStage.Resistance: return "You're not playing. You're hesitating.";
            case MetaStage.Collapse: return "Don't pretend you didn't do this.";
            default: return "Even silence is a kind of control.";
        }
    }

    private string PickReturnLine()
    {
        // QuitCount is persisted; use it to ramp tone very slowly.
        if (quitCount <= 1) return "You came back.";
        if (quitCount == 2) return "You closed me before. I stayed here.";
        if (quitCount == 3) return "You can't uninstall what I already learned.";
        return "I counted the times you tried to leave.";
    }
}
