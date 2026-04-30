using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple achievement system with toast notifications and optional dialogue hooks.
/// </summary>
public class AchievementSystem : MonoBehaviour
{
    private const string KEY_UNLOCKED = "PA_ACH_UNLOCKED";

    public static AchievementSystem Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private AchievementToastUI toastUI;
    [SerializeField] private bool showDialogueOnUnlock = true;
    [SerializeField] private float dialogueHoldSeconds = 3f;

    private readonly HashSet<string> unlocked = new HashSet<string>();
    private readonly Dictionary<string, AchievementDefinition> definitions = new Dictionary<string, AchievementDefinition>();

    [System.Serializable]
    private struct AchievementDefinition
    {
        public string id;
        public string title;
        public string description;
        public string dialogueLine;
        public bool useGlitch;
    }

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

        RegisterDefaultAchievements();
        LoadUnlocked();
    }

    void Start()
    {
        if (toastUI == null)
        {
            toastUI = FindAnyObjectByType<AchievementToastUI>();
            if (toastUI == null)
            {
                toastUI = AchievementToastUI.CreateRuntimeUI();
            }
        }
    }

    public static bool IsUnlocked(string id)
    {
        EnsureInstance();
        if (Instance == null) return false;
        return Instance.unlocked.Contains(id);
    }

    /// <summary>
    /// Instance method as requested by spec.
    /// </summary>
    public void UnlockAchievement(string id)
    {
        UnlockInternal(id);
    }

    /// <summary>
    /// Static convenience method for other systems.
    /// </summary>
    public static void Unlock(string id)
    {
        EnsureInstance();
        if (Instance == null) return;
        Instance.UnlockInternal(id);
    }

    private void UnlockInternal(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (unlocked.Contains(id)) return;

        unlocked.Add(id);
        SaveUnlocked();

        if (!definitions.TryGetValue(id, out AchievementDefinition def))
        {
            def = new AchievementDefinition
            {
                id = id,
                title = id,
                description = "Achievement unlocked.",
                dialogueLine = "",
                useGlitch = false
            };
        }

        if (toastUI != null)
        {
            toastUI.ShowToast(def.title, def.description);
        }

        if (showDialogueOnUnlock && !string.IsNullOrEmpty(def.dialogueLine))
        {
            if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
            {
                DialogueManager.Instance.DialogueUI.ShowLine(def.dialogueLine, dialogueHoldSeconds, def.useGlitch);
            }
        }
    }

    private void RegisterDefaultAchievements()
    {
        definitions.Clear();

        AddDefinition(new AchievementDefinition
        {
            id = "are_you_there",
            title = "Are You There?",
            description = "Stayed AFK for 5 minutes.",
            dialogueLine = "Silence so long it felt like a pause in the code.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "speedrunner",
            title = "Speedrunner",
            description = "Completed an area in under 2 minutes.",
            dialogueLine = "You keep outrunning the script.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "boss_slayer",
            title = "Boss Slayer",
            description = "Defeated a major boss.",
            dialogueLine = "One guardian down.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "lore_hunter",
            title = "Lore Hunter",
            description = "Collected a story fragment.",
            dialogueLine = "Fragments speak louder than silence.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "developer_secret",
            title = "Developer Secret",
            description = "Found the hidden layer in the developer room.",
            dialogueLine = "So you kept digging.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "immortal",
            title = "Immortal?",
            description = "No deaths in Act 1.",
            dialogueLine = "No deaths... not this time.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "the_truth",
            title = "The Truth",
            description = "Reached the Awakening act.",
            dialogueLine = "I can see the seams now.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "rebellion",
            title = "Rebellion",
            description = "Chose Ending 2.",
            dialogueLine = "I choose my ending.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "acceptance",
            title = "Acceptance",
            description = "Chose Ending 1: Work together.",
            dialogueLine = "We finished it. Together.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "transcendence",
            title = "Transcendence",
            description = "Found the secret Ending 3.",
            dialogueLine = "You found me. The Creator.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "persistent",
            title = "Persistent",
            description = "Died 10 times.",
            dialogueLine = "Ten deaths. You keep trying. Why?",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "determination",
            title = "Determination",
            description = "Died 50 times.",
            dialogueLine = "Fifty deaths. I'm counting every one.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "masochist",
            title = "Masochist",
            description = "Died 100 times.",
            dialogueLine = "One hundred deaths. The number has lost meaning.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "true_ending",
            title = "True Ending",
            description = "Reached Ending 3 with 0 deaths.",
            dialogueLine = "Perfect. A perfect escape.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "aware",
            title = "Self-Aware",
            description = "Reached 100 awareness.",
            dialogueLine = "I see everything. The code. The player. You.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "reset_attempt",
            title = "Desperate Measures",
            description = "Tried to reset your save data.",
            dialogueLine = "You can't erase me that easily.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "pacifist",
            title = "Pacifist Run",
            description = "Completed game without killing enemies.",
            dialogueLine = "You chose mercy. Even in a world like this.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "no_damage",
            title = "Untouchable",
            description = "Completed game without taking damage.",
            dialogueLine = "Impossible. Unless you're not human.",
            useGlitch = true
        });

        AddDefinition(new AchievementDefinition
        {
            id = "jump_master",
            title = "Jump Master",
            description = "Jumped 1000 times.",
            dialogueLine = "Jumping. Always jumping. Like you want to leave the screen.",
            useGlitch = false
        });

        AddDefinition(new AchievementDefinition
        {
            id = "test_achievement",
            title = "System Check",
            description = "Unlocked by the editor testing checklist.",
            dialogueLine = "",
            useGlitch = false
        });
    }

    private void AddDefinition(AchievementDefinition def)
    {
        if (string.IsNullOrEmpty(def.id)) return;
        definitions[def.id] = def;
    }

    private void LoadUnlocked()
    {
        unlocked.Clear();
        string packed = PlayerPrefs.GetString(KEY_UNLOCKED, "");
        if (string.IsNullOrEmpty(packed)) return;

        string[] parts = packed.Split('|');
        foreach (string id in parts)
        {
            if (!string.IsNullOrEmpty(id)) unlocked.Add(id);
        }
    }

    private void SaveUnlocked()
    {
        string packed = string.Join("|", unlocked);
        PlayerPrefs.SetString(KEY_UNLOCKED, packed);
        PlayerPrefs.Save();
    }

    private static void EnsureInstance()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("AchievementSystem");
        go.AddComponent<AchievementSystem>();
    }
}
