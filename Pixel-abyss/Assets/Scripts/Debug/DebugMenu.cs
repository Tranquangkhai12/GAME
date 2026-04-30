using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Runtime debug overlay for Pixel Abyss. Toggle with F12.
/// </summary>
public class DebugMenu : MonoBehaviour
{
    private static DebugMenu instance;
    private bool isVisible = false;
    private float previousTimeScale = 1f;

    [Header("UI")]
    private CanvasGroup menuGroup;
    private TextMeshProUGUI statsText;
    private GameObject buttonPanel;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        BuildUI();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F12))
        {
            ToggleMenu();
        }

        if (isVisible)
        {
            UpdateStats();
        }
    }

    private void ToggleMenu()
    {
        if (menuGroup == null) return;

        isVisible = !isVisible;
        menuGroup.alpha = isVisible ? 1f : 0f;
        menuGroup.blocksRaycasts = isVisible;
        menuGroup.interactable = isVisible;

        if (isVisible)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            UpdateStats();
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }
    }

    private void UpdateStats()
    {
        if (statsText == null) return;

        int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
        float playtime = DialogueManager.Instance != null ? DialogueManager.Instance.TotalPlaytime : 0f;
        int awareness = StoryManager.GetAwarenessLevel();
        StoryAct act = StoryManager.GetCurrentAct();
        int glitches = StoryManager.GetWorldGlitchCount();

        statsText.text =
            "=== PIXEL ABYSS DEBUG ===\n\n" +
            $"Deaths: {deaths}\n" +
            $"Playtime: {playtime:F1}s\n" +
            $"Awareness: {awareness}/100\n" +
            $"Current Act: {act}\n" +
            $"Glitches: {glitches}\n\n" +
            "Press F12 to close";
    }

    private void BuildUI()
    {
        EnsureEventSystem();

        GameObject canvasGo = gameObject;
        canvasGo.name = "DebugMenu";

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        if (canvas == null) canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10000;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        if (canvasGo.GetComponent<GraphicRaycaster>() == null)
        {
            canvasGo.AddComponent<GraphicRaycaster>();
        }

        menuGroup = canvasGo.GetComponent<CanvasGroup>();
        if (menuGroup == null) menuGroup = canvasGo.AddComponent<CanvasGroup>();
        menuGroup.alpha = 0f;
        menuGroup.blocksRaycasts = false;
        menuGroup.interactable = false;

        // Background
        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(canvasGo.transform, false);
        RectTransform bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        Image bg = bgGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.9f);

        // Stats text
        GameObject statsGo = new GameObject("Stats");
        statsGo.transform.SetParent(canvasGo.transform, false);
        RectTransform statsRt = statsGo.AddComponent<RectTransform>();
        statsRt.anchorMin = new Vector2(0.5f, 0.7f);
        statsRt.anchorMax = new Vector2(0.5f, 0.7f);
        statsRt.sizeDelta = new Vector2(700f, 360f);
        statsRt.anchoredPosition = Vector2.zero;

        statsText = statsGo.AddComponent<TextMeshProUGUI>();
        statsText.fontSize = 24;
        statsText.alignment = TextAlignmentOptions.Center;
        statsText.color = Color.white;
        statsText.textWrappingMode = TextWrappingModes.Normal;

        // Button panel
        buttonPanel = new GameObject("Buttons");
        buttonPanel.transform.SetParent(canvasGo.transform, false);
        RectTransform btnPanelRt = buttonPanel.AddComponent<RectTransform>();
        btnPanelRt.anchorMin = new Vector2(0.5f, 0.3f);
        btnPanelRt.anchorMax = new Vector2(0.5f, 0.3f);
        btnPanelRt.sizeDelta = new Vector2(800f, 300f);
        btnPanelRt.anchoredPosition = Vector2.zero;

        GridLayoutGroup grid = buttonPanel.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(250f, 50f);
        grid.spacing = new Vector2(10f, 10f);
        grid.childAlignment = TextAnchor.MiddleCenter;

        // Buttons
        CreateButton("Add 10 Deaths", () =>
        {
            for (int i = 0; i < 10; i++)
            {
                DialogueManager.Instance?.RecordDeath();
                StoryManager.OnPlayerDeath();
            }
        });

        CreateButton("Add 25 Awareness", () =>
        {
            StoryManager.ProgressStory(25, "Debug");
        });

        CreateButton("Set Act: Awakening", () =>
        {
            StoryManager.ProgressStory(60, "Debug");
        });

        CreateButton("Trigger World Glitch", () =>
        {
            StoryManager.OnWorldGlitch();
        });

        CreateButton("Unlock All Achievements", () =>
        {
            AchievementSystem.Unlock("are_you_there");
            AchievementSystem.Unlock("speedrunner");
            AchievementSystem.Unlock("immortal");
            AchievementSystem.Unlock("the_truth");
            AchievementSystem.Unlock("rebellion");
            AchievementSystem.Unlock("acceptance");
            AchievementSystem.Unlock("transcendence");
            AchievementSystem.Unlock("persistent");
            AchievementSystem.Unlock("determination");
            AchievementSystem.Unlock("masochist");
            AchievementSystem.Unlock("true_ending");
            AchievementSystem.Unlock("aware");
            AchievementSystem.Unlock("reset_attempt");
            AchievementSystem.Unlock("pacifist");
            AchievementSystem.Unlock("no_damage");
            AchievementSystem.Unlock("jump_master");
        });

        CreateButton("Reset All Data", () =>
        {
            Time.timeScale = 1f;
            PlayerPrefs.DeleteAll();
            SceneManager.LoadScene(0);
        });

        CreateButton("Test Ending 1", () =>
        {
            EndingManager.Instance?.TriggerEnding(EndingManager.EndingType.Acceptance);
        });

        CreateButton("Test Ending 2", () =>
        {
            EndingManager.Instance?.TriggerEnding(EndingManager.EndingType.Rebellion);
        });

        CreateButton("Test Ending 3", () =>
        {
            EndingManager.Instance?.TriggerEnding(EndingManager.EndingType.Transcendence);
        });
    }

    private void CreateButton(string label, System.Action onClick)
    {
        GameObject btnGo = new GameObject(label);
        btnGo.transform.SetParent(buttonPanel.transform, false);

        Image img = btnGo.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        Button btn = btnGo.AddComponent<Button>();
        btn.onClick.AddListener(() => onClick());

        GameObject txtGo = new GameObject("Text");
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform txtRt = txtGo.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
        txt.text = label;
        txt.fontSize = 18;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = Color.white;
        txt.textWrappingMode = TextWrappingModes.Normal;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        DontDestroyOnLoad(es);
    }

    void OnDestroy()
    {
        if (isVisible)
        {
            Time.timeScale = previousTimeScale;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Application.isEditor || Debug.isDebugBuild)
        {
            if (instance == null)
            {
                new GameObject("DebugMenu").AddComponent<DebugMenu>();
            }
        }
    }
}
