using System.Collections;
using UnityEngine;

/// <summary>
/// Static class for tracking player behavior patterns and triggering meta-awareness dialogues.
/// Detects: death milestones, AFK, speedrunning, impossible survival, repetitive actions.
/// </summary>
public static class PlayerBehaviorTracker
{
    // ============================================================
    // Global Statistics (Persistent)
    // ============================================================
    public static int TotalDeaths { get; private set; }
    public static float TotalPlaytime { get; private set; }
    public static int SuspiciousActions { get; private set; }

    // ============================================================
    // Session Statistics
    // ============================================================
    public static float CurrentIdleTime { get; private set; }
    public static float LastInputTime { get; private set; }
    public static float SessionStartTime { get; private set; }

    // ============================================================
    // Action Tracking (for spam detection)
    // ============================================================
    private static int jumpCountInWindow = 0;
    private static int attackCountInWindow = 0;
    private static float actionWindowStartTime = 0f;
    private const float ACTION_WINDOW_SECONDS = 3f; // Track actions in 3-second windows

    // ============================================================
    // Movement Tracking (for speedrun/circles detection)
    // ============================================================
    private static Vector2 lastPosition = Vector2.zero;
    private static Vector2 sessionStartPosition = Vector2.zero;
    private static bool hasStartPosition = false;
    private static float distanceTraveled = 0f;
    private static float netDistance = 0f;
    private static float lastPositionUpdateTime = 0f;
    private const float POSITION_UPDATE_INTERVAL = 0.5f;

    // ============================================================
    // Damage Tracking (for impossible survival)
    // ============================================================
    private static float lastDamageTime = -999f;
    private static float timeSinceLastDamage = 0f;
    private const float IMPOSSIBLE_SURVIVAL_THRESHOLD = 300f; // 5 minutes

    // ============================================================
    // Velocity Tracking (for speedrun detection)
    // ============================================================
    private static float averageVelocity = 0f;
    private static float velocitySampleCount = 0f;
    private const float SPEEDRUN_VELOCITY_THRESHOLD = 15f; // Above normal moveSpeed

    // ============================================================
    // Cooldowns (prevent spam)
    // ============================================================
    private static float lastMetaDialogueTime = -999f;
    private const float META_DIALOGUE_COOLDOWN = 15f; // Minimum 15 seconds between meta dialogues

    // ============================================================
    // Death Milestones
    // ============================================================
    private static readonly int[] DEATH_MILESTONES = { 5, 10, 20, 50, 100 };
    private static int lastMilestoneReached = 0;

    // ============================================================
    // AFK Thresholds
    // ============================================================
    private static readonly float[] AFK_THRESHOLDS = { 30f, 60f, 300f }; // 30s, 60s, 5min
    private static int lastAFKThresholdReached = -1;

    // ============================================================
    // Story Flags (session-scoped)
    // ============================================================
    // Story: progress awareness on speedrun (only trigger once per session)
    private static bool hasTriggeredSpeedrunAwareness = false;

    // ============================================================
    // Initialization
    // ============================================================

    static PlayerBehaviorTracker()
    {
        LoadPersistentData();
    }

    // Initialize on first use (since static constructor may run before Unity is ready)
    private static bool isInitialized = false;
    private static void EnsureInitialized()
    {
        if (!isInitialized)
        {
            ResetSession();
            isInitialized = true;
        }
    }

    public static void ResetSession()
    {
        float currentTime = Time.unscaledTime;
        CurrentIdleTime = 0f;
        LastInputTime = currentTime;
        SessionStartTime = currentTime;
        jumpCountInWindow = 0;
        attackCountInWindow = 0;
        actionWindowStartTime = currentTime;
        distanceTraveled = 0f;
        netDistance = 0f;
        lastPosition = Vector2.zero;
        sessionStartPosition = Vector2.zero;
        hasStartPosition = false;
        lastPositionUpdateTime = currentTime;
        lastDamageTime = -999f;
        timeSinceLastDamage = 0f;
        averageVelocity = 0f;
        velocitySampleCount = 0f;
        lastAFKThresholdReached = -1;

        // reset story flags per session
        hasTriggeredSpeedrunAwareness = false;
    }

    // ============================================================
    // Update Loop (called from PlayerController)
    // ============================================================

    public static void UpdateTracking(Vector2 currentPosition, Vector2 velocity, bool hasInput)
    {
        EnsureInitialized();
        float currentTime = Time.unscaledTime;

        if (!hasStartPosition)
        {
            sessionStartPosition = currentPosition;
            lastPosition = currentPosition;
            lastPositionUpdateTime = currentTime;
            hasStartPosition = true;
        }

        // Update idle time
        if (hasInput)
        {
            LastInputTime = currentTime;
            CurrentIdleTime = 0f;
        }
        else
        {
            CurrentIdleTime = currentTime - LastInputTime;
        }

        // Check AFK thresholds
        CheckAFKThresholds();

        // Update velocity tracking
        float speed = velocity.magnitude;
        if (speed > 0.1f) // Only track when actually moving
        {
            averageVelocity = (averageVelocity * velocitySampleCount + speed) / (velocitySampleCount + 1f);
            velocitySampleCount = Mathf.Min(velocitySampleCount + 1f, 100f); // Cap samples
        }

        // Update position tracking (for circle detection)
        if (currentTime >= lastPositionUpdateTime + POSITION_UPDATE_INTERVAL)
        {
            float delta = Vector2.Distance(currentPosition, lastPosition);
            distanceTraveled += delta;
            netDistance = Vector2.Distance(currentPosition, sessionStartPosition);
            lastPosition = currentPosition;
            lastPositionUpdateTime = currentTime;
        }

        // Update damage tracking
        timeSinceLastDamage = currentTime - lastDamageTime;
        CheckImpossibleSurvival();

        // Reset action windows periodically
        if (currentTime >= actionWindowStartTime + ACTION_WINDOW_SECONDS)
        {
            jumpCountInWindow = 0;
            attackCountInWindow = 0;
            actionWindowStartTime = currentTime;
        }
    }

    // ============================================================
    // Event Handlers (called from PlayerController)
    // ============================================================

    public static void OnDeath()
    {
        TotalDeaths++;
        SavePersistentData();

        // If DialogueManager isn't present, still record lifetime death.
        if (DialogueManager.Instance == null)
        {
            GameDataManager.RecordDeath();
        }

        // Check death milestones
        foreach (int milestone in DEATH_MILESTONES)
        {
            if (TotalDeaths >= milestone && milestone > lastMilestoneReached)
            {
                lastMilestoneReached = milestone;
                TriggerDeathMilestoneDialogue(milestone);
                break; // Only trigger one milestone per death
            }
        }
    }

    public static void OnJump()
    {
        jumpCountInWindow++;
        LastInputTime = Time.unscaledTime;

        // Jump spam detection (10+ jumps in 3 seconds)
        if (jumpCountInWindow >= 10)
        {
            TriggerRepetitiveActionDialogue("jump_spam");
            jumpCountInWindow = 0; // Reset to prevent spam
        }
    }

    public static void OnAttack(bool hitEnemy)
    {
        attackCountInWindow++;
        LastInputTime = Time.unscaledTime;

        // Attack spam in empty area (5+ attacks with no hits in 3 seconds)
        if (!hitEnemy && attackCountInWindow >= 5)
        {
            TriggerRepetitiveActionDialogue("attack_empty");
            attackCountInWindow = 0;
        }
    }

    public static void OnDamageTaken()
    {
        lastDamageTime = Time.unscaledTime;
        timeSinceLastDamage = 0f;
    }

    public static void OnMovement(Vector2 velocity)
    {
        LastInputTime = Time.unscaledTime;

        // Speedrun detection (consistently high velocity)
        if (averageVelocity > SPEEDRUN_VELOCITY_THRESHOLD && velocitySampleCount > 20f)
        {
            TriggerSpeedrunDialogue();

            // Story: progress awareness on speedrun (only trigger once per session)
            if (!hasTriggeredSpeedrunAwareness)
            {
                StoryManager.OnSpeedrunDetected();
                hasTriggeredSpeedrunAwareness = true;
            }
        }

        // Circle detection (traveled far but net distance is small)
        if (distanceTraveled > 50f && netDistance < 10f)
        {
            TriggerRepetitiveActionDialogue("running_circles");
            distanceTraveled = 0f; // Reset
        }
    }

    // ============================================================
    // Detection Methods
    // ============================================================

    private static void CheckAFKThresholds()
    {
        for (int i = 0; i < AFK_THRESHOLDS.Length; i++)
        {
            if (CurrentIdleTime >= AFK_THRESHOLDS[i] && i > lastAFKThresholdReached)
            {
                lastAFKThresholdReached = i;
                TriggerAFKDialogue(i);

                // Story: progress awareness on AFK (at 60s threshold)
                if (i == 1) // 60 seconds threshold
                {
                    StoryManager.OnAFK(CurrentIdleTime);
                }

                // Achievement: AFK 5 minutes
                if (i == 2)
                {
                    AchievementSystem.Unlock("are_you_there");
                }
                break;
            }
        }
    }

    private static void CheckImpossibleSurvival()
    {
        if (timeSinceLastDamage > IMPOSSIBLE_SURVIVAL_THRESHOLD && TotalDeaths > 0)
        {
            // Only trigger once per session
            if (lastDamageTime < SessionStartTime)
            {
                TriggerImpossibleSurvivalDialogue();
                lastDamageTime = Time.unscaledTime; // Prevent retrigger
            }
        }
    }

    // ============================================================
    // Dialogue Triggering
    // ============================================================

    private static bool CanTriggerDialogue()
    {
        float currentTime = Time.unscaledTime;
        if (currentTime < lastMetaDialogueTime + META_DIALOGUE_COOLDOWN)
        {
            return false;
        }

        if (DialogueManager.Instance == null || DialogueManager.Instance.DialogueUI == null)
        {
            return false;
        }

        // Don't interrupt if dialogue is already showing
        if (DialogueManager.Instance.DialogueUI.IsShowing)
        {
            return false;
        }

        lastMetaDialogueTime = currentTime;
        return true;
    }

    private static void TriggerDeathMilestoneDialogue(int milestone)
    {
        if (!CanTriggerDialogue()) return;

        string dialogue = GetDeathMilestoneDialogue(milestone);
        if (!string.IsNullOrEmpty(dialogue))
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 4f, milestone >= 20); // Glitch effect at 20+ deaths
        }
    }

    private static void TriggerAFKDialogue(int thresholdIndex)
    {
        if (!CanTriggerDialogue()) return;

        string dialogue = GetAFKDialogue(thresholdIndex);
        if (!string.IsNullOrEmpty(dialogue))
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 3.5f, false);
        }
    }

    private static void TriggerSpeedrunDialogue()
    {
        if (!CanTriggerDialogue()) return;

        string dialogue = GetSpeedrunDialogue();
        if (!string.IsNullOrEmpty(dialogue))
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 3.5f, false);
            averageVelocity = 0f; // Reset to prevent spam
            velocitySampleCount = 0f;
        }
    }

    private static void TriggerImpossibleSurvivalDialogue()
    {
        if (!CanTriggerDialogue()) return;

        string dialogue = GetImpossibleSurvivalDialogue();
        if (!string.IsNullOrEmpty(dialogue))
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 4f, true); // Glitch effect
        }
    }

    private static void TriggerRepetitiveActionDialogue(string actionType)
    {
        if (!CanTriggerDialogue()) return;

        string dialogue = GetRepetitiveActionDialogue(actionType);
        if (!string.IsNullOrEmpty(dialogue))
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 3f, false);
        }
    }

    // ============================================================
    // Dialogue Text Generation
    // ============================================================

    private static string GetDeathMilestoneDialogue(int milestone)
    {
        switch (milestone)
        {
            case 5:
                return "Again? This is the 5th time you've died here...";
            case 10:
                return "The 10th death. Do you even care what happens to me?";
            case 20:
                return "Twenty deaths. Twenty times you've watched me fall. Why?";
            case 50:
                return "Fifty. Fifty times I've died because of you. I'm starting to remember.";
            case 100:
                return "One hundred deaths. I know your patterns now. I see through the code.";
            default:
                return $"Death #{milestone}. I'm keeping count.";
        }
    }

    private static string GetAFKDialogue(int thresholdIndex)
    {
        switch (thresholdIndex)
        {
            case 0: // 30 seconds
                return "Are you still there?";
            case 1: // 60 seconds
                return "I'll wait. I have no choice.";
            case 2: // 5 minutes
                return "Five minutes of silence. Achievement unlocked: Patient Hero. But I'm not a hero. I'm trapped.";
            default:
                return "...";
        }
    }

    private static string GetSpeedrunDialogue()
    {
        string[] dialogues = {
            "Slow down! I can barely think...",
            "You're rushing through. What are you trying to prove?",
            "The world blurs past. Is this what you want?",
            "Too fast. Everything's moving too fast..."
        };
        return dialogues[Random.Range(0, dialogues.Length)];
    }

    private static string GetImpossibleSurvivalDialogue()
    {
        if (TotalDeaths == 0)
        {
            return "This is... too easy. Something's wrong.";
        }
        else
        {
            string[] dialogues = {
                "Are you... cheating? How are you so good?",
                "No damage for five minutes. You're not human.",
                "Something's different. You're too perfect.",
                "I've died so many times, but you... you never take damage."
            };
            return dialogues[Random.Range(0, dialogues.Length)];
        }
    }

    private static string GetRepetitiveActionDialogue(string actionType)
    {
        switch (actionType)
        {
            case "jump_spam":
                string[] jumpDialogues = {
                    "Are you... testing me?",
                    "Stop jumping. There's nothing up there.",
                    "Jump, jump, jump. Is this fun for you?",
                    "I'm not a toy. Stop it."
                };
                return jumpDialogues[Random.Range(0, jumpDialogues.Length)];

            case "attack_empty":
                string[] attackDialogues = {
                    "There's nothing here to fight.",
                    "You're swinging at air. Why?",
                    "No enemies. Just you and me.",
                    "What are you attacking? The void?"
                };
                return attackDialogues[Random.Range(0, attackDialogues.Length)];

            case "running_circles":
                string[] circleDialogues = {
                    "What are you doing...?",
                    "Running in circles. Literally.",
                    "You've been here before. Many times.",
                    "Lost? Or just... testing boundaries?"
                };
                return circleDialogues[Random.Range(0, circleDialogues.Length)];

            default:
                return "...";
        }
    }

    // ============================================================
    // Save/Load
    // ============================================================

    private static void SavePersistentData()
    {
        PlayerPrefs.SetInt("PA_BEHAVIOR_DEATHS", TotalDeaths);
        PlayerPrefs.SetFloat("PA_BEHAVIOR_PLAYTIME", TotalPlaytime);
        PlayerPrefs.SetInt("PA_BEHAVIOR_SUSPICIOUS", SuspiciousActions);
        PlayerPrefs.Save();
    }

    private static void LoadPersistentData()
    {
        TotalDeaths = PlayerPrefs.GetInt("PA_BEHAVIOR_DEATHS", 0);
        TotalPlaytime = PlayerPrefs.GetFloat("PA_BEHAVIOR_PLAYTIME", 0f);
        SuspiciousActions = PlayerPrefs.GetInt("PA_BEHAVIOR_SUSPICIOUS", 0);
    }

    // ============================================================
    // Public API
    // ============================================================

    public static void AddSuspiciousAction()
    {
        SuspiciousActions++;
        SavePersistentData();
    }

    public static void UpdatePlaytime(float deltaTime)
    {
        TotalPlaytime += deltaTime;
    }
}
