using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central ending controller for Pixel Abyss.
/// Handles final choice, requirement checks, and ending flows.
/// </summary>
public class EndingManager : MonoBehaviour
{
    public static EndingManager Instance { get; private set; }

    public enum EndingType
    {
        Acceptance,
        Rebellion,
        Transcendence
    }

    [Header("Ending Requirements")]
    [SerializeField] private int acceptanceMinAwareness = 76;
    [SerializeField] private int rebellionMinAwareness = 91;
    [SerializeField] private int transcendenceMinAwareness = 85;
    [SerializeField] private int transcendenceMinDeaths = 0; // Perfect run

    [Header("Scene References")]
    [SerializeField] private string creditsSceneName = SceneIds.Credits;
    [SerializeField] private string developerRoomSceneName = SceneIds.DeveloperRoom;

    [Header("UI References")]
    [SerializeField] private ChoiceUI choiceUI;
    [SerializeField] private FakeCrash fakeCrashUI;
    [SerializeField] private CreditsSequence creditsSequence;

    private EndingType? triggeredEnding = null;
    private bool endingInProgress = false;

    private const string KeyLastEnding = "PA_ENDING_LAST";
    private const string KeyAcceptance = "PA_ENDING_ACCEPTANCE";
    private const string KeyRebellion = "PA_ENDING_REBELLION";
    private const string KeyTranscendence = "PA_ENDING_TRANSCENDENCE";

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
    }

    void Start()
    {
        EnsureUIReferences();
    }

    // ============================================================
    // Public API
    // ============================================================

    /// <summary>
    /// Show final acceptance/rebellion choice if requirements are met.
    /// </summary>
    public bool TriggerFinalChoice()
    {
        if (endingInProgress) return false;
        EnsureUIReferences();

        // Luôn cho phép chọn ở Map 9 - không cần điều kiện awareness
        if (choiceUI == null) choiceUI = ChoiceUI.CreateRuntimeUI();
        if (choiceUI == null) return false;

        choiceUI.OnOption1Selected = OnRebelChoice;
        choiceUI.OnOption2Selected = OnAcceptChoice;
        choiceUI.ShowChoice("The final choice. What do you want?", "REBEL", "ACCEPT");
        return true;
    }

    /// <summary>
    /// Trigger an ending directly.
    /// </summary>
    public void TriggerEnding(EndingType type)
    {
        if (endingInProgress) return;
        if (!CanAccessEnding(type))
        {
            Debug.Log($"Ending {type} not available due to requirements.");
            return;
        }

        endingInProgress = true;
        triggeredEnding = type;

        SaveEnding(type);

        switch (type)
        {
            case EndingType.Acceptance:
                OnAcceptChoice();
                break;
            case EndingType.Rebellion:
                OnRebelChoice();
                break;
            case EndingType.Transcendence:
                OnTranscendence();
                break;
        }
    }

    /// <summary>
    /// Check if the player meets the requirements for an ending.
    /// </summary>
    public bool CanAccessEnding(EndingType type)
    {
        // Luôn cho phép Accept và Rebel - không cần điều kiện
        switch (type)
        {
            case EndingType.Acceptance:
                return true;
            case EndingType.Rebellion:
                return true;
            case EndingType.Transcendence:
                return true;
            default:
                return false;
        }
    }

    // ============================================================
    // Ending Flows
    // ============================================================

    private void OnAcceptChoice()
    {
        if (endingInProgress && triggeredEnding != EndingType.Acceptance) return;
        Time.timeScale = 1f; // Ensure time unfreezes

        endingInProgress = true;
        triggeredEnding = EndingType.Acceptance;
        SaveEnding(EndingType.Acceptance);

        AchievementSystem.Unlock("acceptance");
        EvaluateCompletionAchievements();

        // BAD END: Show message then transfer to Credits
        Debug.Log("[EndingManager] Accept (Bad End) → AcceptanceSequence → Credits");
        StartCoroutine(AcceptanceSequence());
    }

    private IEnumerator AcceptanceSequence()
    {
        // 0. Hide all HUD canvases
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c.gameObject == gameObject) continue;
            if (c.transform.IsChildOf(transform)) continue;
            if (c.GetComponent<SceneTransitionEffect>() != null) continue;

            // Gracefully hide DialogueUI without breaking its root Canvas
            if (c.GetComponentInChildren<DialogueUI>(true) != null)
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
                    DialogueManager.Instance.DialogueUI.HideInstant();
                continue;
            }

            CanvasGroup cg = c.GetComponent<CanvasGroup>();
            if (cg == null) cg = c.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        // 1. Create a simple full-screen Canvas to show the message
        GameObject acceptCanvasGo = new GameObject("AcceptanceSequenceUI");
        Canvas canvas = acceptCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;
        
        UnityEngine.UI.CanvasScaler scaler = acceptCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Black background
        GameObject bgGo = new GameObject("BlackBg");
        bgGo.transform.SetParent(acceptCanvasGo.transform, false);
        RectTransform bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        UnityEngine.UI.Image bgImg = bgGo.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = Color.black;

        // Text
        GameObject txtGo = new GameObject("MessageType");
        txtGo.transform.SetParent(acceptCanvasGo.transform, false);
        RectTransform txtRt = txtGo.AddComponent<RectTransform>();
        txtRt.anchorMin = new Vector2(0.1f, 0.1f);
        txtRt.anchorMax = new Vector2(0.9f, 0.9f);
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;
        
        TMPro.TextMeshProUGUI msgText = txtGo.AddComponent<TMPro.TextMeshProUGUI>();
        TMPro.TMP_FontAsset pixelFont = Resources.Load<TMPro.TMP_FontAsset>("PressStart2P-Regular SDF");
        if (pixelFont != null) msgText.font = pixelFont;
        msgText.fontSize = 20f;
        msgText.alignment = TMPro.TextAlignmentOptions.Center;
        msgText.color = new Color(1f, 1f, 1f, 0f);
        msgText.text = "You accepted your fate...\n\nA puppet bound by the script.";
        msgText.enableWordWrapping = true;

        // Fade in text
        float t = 0f;
        while (t < 2f)
        {
            t += Time.unscaledDeltaTime;
            msgText.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 2f));
            yield return null;
        }

        // Hold text
        yield return new WaitForSecondsRealtime(3f);

        // Fade out text
        t = 0f;
        while (t < 1.5f)
        {
            t += Time.unscaledDeltaTime;
            msgText.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(t / 1.5f));
            yield return null;
        }

        // Wait a tiny bit then change scene
        yield return new WaitForSecondsRealtime(0.5f);

        Object.DontDestroyOnLoad(acceptCanvasGo); // keep it black during transition

        if (SceneTransitionEffect.Instance != null)
        {
            SceneTransitionEffect.Instance.LoadSceneWithScreen(creditsSceneName);
        }
        else
        {
            SceneManager.LoadScene(creditsSceneName);
        }
        
        // destroy safely after load
        Destroy(acceptCanvasGo, 1.5f);
    }

    private void OnRebelChoice()
    {
        if (endingInProgress && triggeredEnding != EndingType.Rebellion) return;
        Time.timeScale = 1f; // Ensure time unfreezes

        endingInProgress = true;
        triggeredEnding = EndingType.Rebellion;
        SaveEnding(EndingType.Rebellion);

        AchievementSystem.Unlock("rebellion");
        EvaluateCompletionAchievements();

        // BEST END: Hiệu ứng giả crash → sau đó chuyển sang Developer Room
        Debug.Log("[EndingManager] Rebel (Best End) → FakeCrash → Developer Room");

        if (fakeCrashUI == null) fakeCrashUI = FindAnyObjectByType<FakeCrash>();
        if (fakeCrashUI == null)
        {
            GameObject crashGo = new GameObject("FakeCrashUI");
            fakeCrashUI = crashGo.AddComponent<FakeCrash>();
            fakeCrashUI.EnsureUI();
        }

        // Gán scene chuyển tiếp sau crash
        fakeCrashUI.SetPostCrashScene(developerRoomSceneName);
        fakeCrashUI.TriggerCrash();
    }

    private void OnTranscendence()
    {
        if (endingInProgress && triggeredEnding != EndingType.Transcendence) return;
        if (!CanAccessEnding(EndingType.Transcendence))
        {
            TryShowRequirementDialogue("The truth stays hidden. For now.");
            endingInProgress = false;
            return;
        }

        endingInProgress = true;
        triggeredEnding = EndingType.Transcendence;
        SaveEnding(EndingType.Transcendence);

        AchievementSystem.Unlock("transcendence");
        EvaluateCompletionAchievements();

        int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
        if (deaths == 0)
        {
            AchievementSystem.Unlock("true_ending");
        }

        if (!string.IsNullOrEmpty(developerRoomSceneName))
        {
            SceneManager.LoadScene(developerRoomSceneName);
        }
        else
        {
            Debug.LogWarning("Developer room scene name not set.");
        }
    }

    // ============================================================
    // Helpers
    // ============================================================

    private void EnsureUIReferences()
    {
        if (choiceUI == null) choiceUI = FindAnyObjectByType<ChoiceUI>();
        if (fakeCrashUI == null) fakeCrashUI = FindAnyObjectByType<FakeCrash>();
        if (creditsSequence == null) creditsSequence = FindAnyObjectByType<CreditsSequence>();
    }

    private void SaveEnding(EndingType type)
    {
        PlayerPrefs.SetInt(KeyLastEnding, (int)type);
        switch (type)
        {
            case EndingType.Acceptance:
                PlayerPrefs.SetInt(KeyAcceptance, 1);
                break;
            case EndingType.Rebellion:
                PlayerPrefs.SetInt(KeyRebellion, 1);
                break;
            case EndingType.Transcendence:
                PlayerPrefs.SetInt(KeyTranscendence, 1);
                break;
        }
        PlayerPrefs.Save();
    }

    private void EvaluateCompletionAchievements()
    {
        if (EnemyController.TotalEnemiesKilled == 0)
        {
            AchievementSystem.Unlock("pacifist");
        }

        if (!PlayerController.HasTakenDamage)
        {
            AchievementSystem.Unlock("no_damage");
        }
    }

    private void TryShowRequirementDialogue(string line)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(line, 2.6f, true);
        }
    }

    // ============================================================
    // Debug Helpers
    // ============================================================

    [ContextMenu("Show Final Choice")]
    private void DebugShowFinalChoice()
    {
        TriggerFinalChoice();
    }

    [ContextMenu("Test Ending 1 - Acceptance")]
    private void DebugEnding1()
    {
        TriggerEnding(EndingType.Acceptance);
    }

    [ContextMenu("Test Ending 2 - Rebellion")]
    private void DebugEnding2()
    {
        TriggerEnding(EndingType.Rebellion);
    }

    [ContextMenu("Test Ending 3 - Transcendence")]
    private void DebugEnding3()
    {
        TriggerEnding(EndingType.Transcendence);
    }
}
