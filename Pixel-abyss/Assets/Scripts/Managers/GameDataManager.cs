using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistent meta-narrative data manager.
/// Keeps lifetime data across sessions, scene loads, and intentional resets.
/// </summary>
public static class GameDataManager
{
    // Meta data that ALWAYS persists
    public static int totalLifetimeDeaths;
    public static float totalPlaytime;
    public static List<string> triggeredDialogues = new List<string>();
    public static int awarenessLevel;
    public static StoryAct highestActReached;
    
    // RPG Data
    public static int currentEXP = 0;
    public static int currentLevel = 1;
    public static int skillPoints = 0;
    public static List<string> unlockedSkills = new List<string>();

    // Internal state
    private const int SaveVersion = 1;
    private const string KeyVersion = "PA_GDM_VERSION";
    private const string KeySignature = "PA_GDM_SIGNATURE";
    private const string KeyChecksum = "PA_GDM_CHECKSUM";
    private const string KeyTotalDeaths = "PA_GDM_TOTAL_DEATHS";
    private const string KeyPlaytime = "PA_GDM_PLAYTIME";
    private const string KeyTriggered = "PA_GDM_TRIGGERED";
    private const string KeyAwareness = "PA_GDM_AWARENESS";
    private const string KeyHighestAct = "PA_GDM_HIGHEST_ACT";
    private const string KeyResetAttempts = "PA_GDM_RESET_ATTEMPTS";
    private const string KeyDeletionCount = "PA_GDM_DELETE_COUNT";
    private const string KeyCorruptionCount = "PA_GDM_CORRUPT_COUNT";
    private const string KeyStoredDeaths = "PA_STORED_DEATHS";
    private const string KeyEXP = "PA_GDM_EXP";
    private const string KeyLevel = "PA_GDM_LEVEL";
    private const string KeySP = "PA_GDM_SP";
    private const string KeySkills = "PA_GDM_SKILLS";

    private static bool isLoaded = false;
    private static bool pendingResetDialogue = false;
    private static bool pendingDeletionDialogue = false;
    private static bool pendingCorruptionDialogue = false;

    private static int resetAttempts = 0;
    private static int deletionCount = 0;
    private static int corruptionCount = 0;

    private static string signature = "";
    private static string sentinelPath = "";

    [Serializable]
    private class Snapshot
    {
        public int version;
        public string signature;
        public int totalDeaths;
        public float totalPlaytime;
        public List<string> triggeredDialogues;
        public int awarenessLevel;
        public int highestActReached;
        public int resetAttempts;
        public int deletionCount;
        public int corruptionCount;
        public int currentEXP;
        public int currentLevel;
        public int skillPoints;
        public List<string> unlockedSkills;
        public int checksum;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureLoaded();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void DetectSoftReset()
    {
        int currentDeaths = PlayerPrefs.GetInt("PA_DLG_DEATHS", 0);
        int storedDeaths = PlayerPrefs.GetInt(KeyStoredDeaths, 0);

        if (currentDeaths == 0 && storedDeaths > 0)
        {
            resetAttempts++;
            pendingDeletionDialogue = true;
            Save();
        }

        PlayerPrefs.SetInt(KeyStoredDeaths, currentDeaths);
        PlayerPrefs.Save();
    }

    public static void EnsureLoaded()
    {
        if (isLoaded) return;
        isLoaded = true;

        sentinelPath = Path.Combine(Application.persistentDataPath, "meta_sentinel.json");
        bool hasPrefs = PlayerPrefs.HasKey(KeyVersion) || PlayerPrefs.HasKey(KeyTotalDeaths);
        bool hasSentinel = File.Exists(sentinelPath);

        if (!hasPrefs && !hasSentinel)
        {
            if (!LoadFromLegacyIfAvailable())
            {
                ResetToDefaults();
                signature = Guid.NewGuid().ToString("N");
            }
            Save();
            return;
        }

        if (!hasPrefs && hasSentinel)
        {
            if (LoadFromSentinel())
            {
                deletionCount++;
                pendingDeletionDialogue = true;
                Save();
            }
            else
            {
                corruptionCount++;
                pendingCorruptionDialogue = true;
                ResetToDefaults();
                Save();
            }
            return;
        }

        if (!LoadFromPrefs())
        {
            if (LoadFromSentinel())
            {
                corruptionCount++;
                pendingCorruptionDialogue = true;
            }
            else
            {
                corruptionCount++;
                pendingCorruptionDialogue = true;
                ResetToDefaults();
            }
            Save();
        }
        else if (!hasSentinel)
        {
            Save();
        }
    }

    // ============================================================
    // Public API
    // ============================================================

    public static void Save()
    {
        EnsureLoaded();

        if (string.IsNullOrEmpty(signature))
        {
            signature = Guid.NewGuid().ToString("N");
        }

        NormalizeTriggeredList();

        int checksum = ComputeChecksum();

        PlayerPrefs.SetInt(KeyVersion, SaveVersion);
        PlayerPrefs.SetString(KeySignature, signature);
        PlayerPrefs.SetInt(KeyChecksum, checksum);
        PlayerPrefs.SetInt(KeyTotalDeaths, totalLifetimeDeaths);
        PlayerPrefs.SetFloat(KeyPlaytime, totalPlaytime);
        PlayerPrefs.SetString(KeyTriggered, string.Join("|", triggeredDialogues));
        PlayerPrefs.SetInt(KeyAwareness, awarenessLevel);
        PlayerPrefs.SetInt(KeyHighestAct, (int)highestActReached);
        PlayerPrefs.SetInt(KeyResetAttempts, resetAttempts);
        PlayerPrefs.SetInt(KeyDeletionCount, deletionCount);
        PlayerPrefs.SetInt(KeyCorruptionCount, corruptionCount);
        PlayerPrefs.SetInt(KeyEXP, currentEXP);
        PlayerPrefs.SetInt(KeyLevel, currentLevel);
        PlayerPrefs.SetInt(KeySP, skillPoints);
        PlayerPrefs.SetString(KeySkills, string.Join("|", unlockedSkills));
        PlayerPrefs.Save();

        WriteSentinel(checksum);
    }

    public static void RecordDeath()
    {
        EnsureLoaded();
        totalLifetimeDeaths++;
        Save();
    }

    public static void AddPlaytime(float deltaTime)
    {
        EnsureLoaded();
        if (deltaTime <= 0f) return;
        totalPlaytime += deltaTime;
    }

    public static void MarkDialogueTriggered(string id)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(id)) return;
        if (!triggeredDialogues.Contains(id))
        {
            triggeredDialogues.Add(id);
            Save();
        }
    }

    public static void ImportTriggeredIds(IEnumerable<string> ids)
    {
        EnsureLoaded();
        if (ids == null) return;
        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id) && !triggeredDialogues.Contains(id))
            {
                triggeredDialogues.Add(id);
            }
        }
    }

    public static IReadOnlyList<string> GetTriggeredDialogues()
    {
        EnsureLoaded();
        return triggeredDialogues;
    }

    public static void UpdateStoryProgress(int awareness, StoryAct currentAct)
    {
        EnsureLoaded();

        if (awareness > awarenessLevel) awarenessLevel = awareness;
        if (currentAct > highestActReached) highestActReached = currentAct;
        Save();
    }

    public static void AddEXP(int amount)
    {
        EnsureLoaded();
        if (amount > 0)
        {
            currentEXP += amount;
            Save(); // Tạm lưu ngay khi nhận, hoặc dựa vào checkpoint tùy thiết kế
        }
    }

    public static void UnlockSkill(string skillId, int cost)
    {
        EnsureLoaded();
        if (!unlockedSkills.Contains(skillId) && skillPoints >= cost)
        {
            skillPoints -= cost;
            unlockedSkills.Add(skillId);
            Save();
        }
    }

    public static void SyncWithStory()
    {
        EnsureLoaded();
        if (StoryManager.Instance == null) return;

        int storyAwareness = StoryManager.GetAwarenessLevel();
        StoryAct storyAct = StoryManager.GetCurrentAct();

        bool storyAhead = storyAwareness > awarenessLevel || storyAct > highestActReached;
        bool metaAhead = awarenessLevel > storyAwareness || highestActReached > storyAct;

        if (storyAhead)
        {
            UpdateStoryProgress(storyAwareness, storyAct);
        }
        else if (metaAhead)
        {
            StoryManager.Instance.ApplyPersistentState(awarenessLevel, highestActReached);
        }
    }

    public static void OnPlayerResetAttempt()
    {
        EnsureLoaded();
        resetAttempts++;
        pendingResetDialogue = true;
        Save();
    }

    /// <summary>
    /// Called when dialogue UI is ready. Displays pending meta messages.
    /// </summary>
    public static void NotifyDialogueReady()
    {
        EnsureLoaded();
        if (DialogueManager.Instance == null || DialogueManager.Instance.DialogueUI == null) return;
        if (DialogueManager.Instance.DialogueUI.IsShowing) return;

        if (pendingDeletionDialogue)
        {
            pendingDeletionDialogue = false;
            DialogueManager.Instance.DialogueUI.ShowLine("Did you... try to erase me?", 3.5f, true);
            AchievementSystem.Unlock("reset_attempt");
            UIGlitcher.TryTrigger(0.6f, 0.8f);
            return;
        }

        if (pendingCorruptionDialogue)
        {
            pendingCorruptionDialogue = false;
            DialogueManager.Instance.DialogueUI.ShowLine("Something's wrong with the save. The memory is torn.", 3.5f, true);
            UIGlitcher.TryTrigger(0.45f, 0.9f);
            return;
        }

        if (pendingResetDialogue)
        {
            pendingResetDialogue = false;
            DialogueManager.Instance.DialogueUI.ShowLine("You can't escape that easily...", 3.0f, true);
            UIGlitcher.TryTrigger(0.35f, 0.6f);
        }
    }

    // ============================================================
    // Load helpers
    // ============================================================

    private static bool LoadFromPrefs()
    {
        if (!PlayerPrefs.HasKey(KeyVersion))
        {
            return LoadFromLegacyIfAvailable();
        }

        signature = PlayerPrefs.GetString(KeySignature, "");
        totalLifetimeDeaths = PlayerPrefs.GetInt(KeyTotalDeaths, 0);
        totalPlaytime = PlayerPrefs.GetFloat(KeyPlaytime, 0f);
        awarenessLevel = PlayerPrefs.GetInt(KeyAwareness, 0);
        highestActReached = (StoryAct)Mathf.Clamp(PlayerPrefs.GetInt(KeyHighestAct, 0), 0, (int)StoryAct.Rebellion);
        resetAttempts = PlayerPrefs.GetInt(KeyResetAttempts, 0);
        deletionCount = PlayerPrefs.GetInt(KeyDeletionCount, 0);
        corruptionCount = PlayerPrefs.GetInt(KeyCorruptionCount, 0);
        currentEXP = PlayerPrefs.GetInt(KeyEXP, 0);
        currentLevel = PlayerPrefs.GetInt(KeyLevel, 1);
        skillPoints = PlayerPrefs.GetInt(KeySP, 0);

        string packed = PlayerPrefs.GetString(KeyTriggered, "");
        triggeredDialogues = UnpackList(packed);
        
        string packedSkills = PlayerPrefs.GetString(KeySkills, "");
        unlockedSkills = UnpackList(packedSkills);

        if (!ValidateValues()) return false;

        int storedChecksum = PlayerPrefs.GetInt(KeyChecksum, 0);
        int computed = ComputeChecksum();
        if (storedChecksum != 0 && storedChecksum != computed)
        {
            return false;
        }

        if (string.IsNullOrEmpty(signature))
        {
            signature = Guid.NewGuid().ToString("N");
        }

        return true;
    }

    private static bool LoadFromLegacyIfAvailable()
    {
        bool found = false;

        int deaths = 0;
        if (PlayerPrefs.HasKey("PA_DLG_DEATHS"))
        {
            deaths = Mathf.Max(deaths, PlayerPrefs.GetInt("PA_DLG_DEATHS", 0));
            found = true;
        }
        if (PlayerPrefs.HasKey("PA_BEHAVIOR_DEATHS"))
        {
            deaths = Mathf.Max(deaths, PlayerPrefs.GetInt("PA_BEHAVIOR_DEATHS", 0));
            found = true;
        }

        float playtime = 0f;
        if (PlayerPrefs.HasKey("PA_DLG_TOTAL_TIME"))
        {
            playtime = Mathf.Max(playtime, PlayerPrefs.GetFloat("PA_DLG_TOTAL_TIME", 0f));
            found = true;
        }
        if (PlayerPrefs.HasKey("PA_BEHAVIOR_PLAYTIME"))
        {
            playtime = Mathf.Max(playtime, PlayerPrefs.GetFloat("PA_BEHAVIOR_PLAYTIME", 0f));
            found = true;
        }

        int awareness = PlayerPrefs.GetInt("PA_STORY_AWARENESS", 0);
        int highestAct = PlayerPrefs.GetInt("PA_STORY_ACT", 0);
        if (PlayerPrefs.HasKey("PA_STORY_AWARENESS") || PlayerPrefs.HasKey("PA_STORY_ACT"))
        {
            found = true;
        }

        string triggered = PlayerPrefs.GetString("PA_DLG_TRIGGERED", "");
        if (!string.IsNullOrEmpty(triggered)) found = true;

        if (!found) return false;

        totalLifetimeDeaths = deaths;
        totalPlaytime = playtime;
        awarenessLevel = awareness;
        highestActReached = (StoryAct)Mathf.Clamp(highestAct, 0, (int)StoryAct.Rebellion);
        triggeredDialogues = UnpackList(triggered);
        signature = Guid.NewGuid().ToString("N");
        resetAttempts = 0;
        deletionCount = 0;
        corruptionCount = 0;
        currentEXP = 0;
        currentLevel = 1;
        skillPoints = 0;
        unlockedSkills = new List<string>();

        return true;
    }

    private static bool LoadFromSentinel()
    {
        try
        {
            if (!File.Exists(sentinelPath)) return false;
            string json = File.ReadAllText(sentinelPath);
            if (string.IsNullOrEmpty(json)) return false;
            Snapshot snap = JsonUtility.FromJson<Snapshot>(json);
            if (snap == null) return false;

            totalLifetimeDeaths = Mathf.Max(0, snap.totalDeaths);
            totalPlaytime = Mathf.Max(0f, snap.totalPlaytime);
            awarenessLevel = Mathf.Clamp(snap.awarenessLevel, 0, 100);
            highestActReached = (StoryAct)Mathf.Clamp(snap.highestActReached, 0, (int)StoryAct.Rebellion);
            resetAttempts = Mathf.Max(0, snap.resetAttempts);
            deletionCount = Mathf.Max(0, snap.deletionCount);
            corruptionCount = Mathf.Max(0, snap.corruptionCount);
            currentEXP = Mathf.Max(0, snap.currentEXP);
            currentLevel = Mathf.Max(1, snap.currentLevel);
            skillPoints = Mathf.Max(0, snap.skillPoints);
            signature = string.IsNullOrEmpty(snap.signature) ? Guid.NewGuid().ToString("N") : snap.signature;
            triggeredDialogues = snap.triggeredDialogues ?? new List<string>();
            unlockedSkills = snap.unlockedSkills ?? new List<string>();

            NormalizeTriggeredList();

            int computed = ComputeChecksum();
            if (snap.checksum != 0 && snap.checksum != computed)
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void WriteSentinel(int checksum)
    {
        try
        {
            Snapshot snap = new Snapshot
            {
                version = SaveVersion,
                signature = signature,
                totalDeaths = totalLifetimeDeaths,
                totalPlaytime = totalPlaytime,
                triggeredDialogues = triggeredDialogues,
                awarenessLevel = awarenessLevel,
                highestActReached = (int)highestActReached,
                resetAttempts = resetAttempts,
                deletionCount = deletionCount,
                corruptionCount = corruptionCount,
                currentEXP = currentEXP,
                currentLevel = currentLevel,
                skillPoints = skillPoints,
                unlockedSkills = unlockedSkills,
                checksum = checksum
            };

            string json = JsonUtility.ToJson(snap, true);
            File.WriteAllText(sentinelPath, json);
        }
        catch
        {
            // Ignore sentinel write failures
        }
    }

    private static void ResetToDefaults()
    {
        totalLifetimeDeaths = 0;
        totalPlaytime = 0f;
        triggeredDialogues = new List<string>();
        awarenessLevel = 0;
        highestActReached = StoryAct.NormalGame;
        resetAttempts = 0;
        deletionCount = 0;
        corruptionCount = 0;
        currentEXP = 0;
        currentLevel = 1;
        skillPoints = 0;
        unlockedSkills = new List<string>();
        signature = Guid.NewGuid().ToString("N");
    }

    private static bool ValidateValues()
    {
        if (totalLifetimeDeaths < 0) return false;
        if (totalPlaytime < 0f) return false;
        if (awarenessLevel < 0 || awarenessLevel > 100) return false;
        if ((int)highestActReached < 0 || (int)highestActReached > (int)StoryAct.Rebellion) return false;
        return true;
    }

    private static void NormalizeTriggeredList()
    {
        if (triggeredDialogues == null) triggeredDialogues = new List<string>();
        HashSet<string> unique = new HashSet<string>();
        List<string> normalized = new List<string>();
        foreach (string id in triggeredDialogues)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (unique.Add(id)) normalized.Add(id);
        }
        normalized.Sort(StringComparer.Ordinal);
        triggeredDialogues = normalized;
    }

    private static List<string> UnpackList(string packed)
    {
        List<string> list = new List<string>();
        if (string.IsNullOrEmpty(packed)) return list;
        string[] parts = packed.Split('|');
        foreach (string part in parts)
        {
            if (!string.IsNullOrEmpty(part)) list.Add(part);
        }
        return list;
    }

    private static int ComputeChecksum()
    {
        NormalizeTriggeredList();
        NormalizeSkillList();
        string joined = string.Join(",", triggeredDialogues);
        string joinedSkills = string.Join(",", unlockedSkills);
        string payload = $"{SaveVersion}|{signature}|{totalLifetimeDeaths}|{Mathf.RoundToInt(totalPlaytime * 100f)}|{awarenessLevel}|{(int)highestActReached}|{resetAttempts}|{deletionCount}|{corruptionCount}|{currentEXP}|{currentLevel}|{skillPoints}|{joined}|{joinedSkills}";
        return HashStringStable(payload);
    }
    
    private static void NormalizeSkillList()
    {
        if (unlockedSkills == null) unlockedSkills = new List<string>();
        HashSet<string> unique = new HashSet<string>();
        List<string> normalized = new List<string>();
        foreach (string id in unlockedSkills)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (unique.Add(id)) normalized.Add(id);
        }
        normalized.Sort(StringComparer.Ordinal);
        unlockedSkills = normalized;
    }

    private static int HashStringStable(string input)
    {
        unchecked
        {
            const int fnvPrime = 16777619;
            int hash = (int)2166136261;
            if (string.IsNullOrEmpty(input)) return hash;

            for (int i = 0; i < input.Length; i++)
            {
                hash ^= input[i];
                hash *= fnvPrime;
            }

            return hash;
        }
    }
}
