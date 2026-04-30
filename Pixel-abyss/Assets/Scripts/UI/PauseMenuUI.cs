using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject confirmQuitPanel;
    [SerializeField] private Button confirmQuitButton;
    [SerializeField] private Button cancelQuitButton;

    private bool isPaused = false;

    public static PauseMenuUI Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ShowQuitConfirmation);
        if (quitButton != null) quitButton.onClick.AddListener(ShowQuitConfirmation);
        if (confirmQuitButton != null) confirmQuitButton.onClick.AddListener(QuitToMainMenu);
        if (cancelQuitButton != null) cancelQuitButton.onClick.AddListener(HideQuitConfirmation);

        if (pausePanel != null) pausePanel.SetActive(false);
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);

        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void Update()
    {
        if (!CanPauseCurrentScene()) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        if (!CanPauseCurrentScene()) return;

        isPaused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        SetHUDVisible(false);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
        SetHUDVisible(true);
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Ẩn/hiện tất cả HUD elements (thanh máu, skill icons, boss HP, v.v.)
    /// </summary>
    private void SetHUDVisible(bool visible)
    {
        // Ẩn GameHUD canvas (chứa HealthBar, SkillHUD, MetaAwarenessMeter)
        if (GameHUD.Instance != null)
        {
            Canvas[] hudCanvases = GameHUD.Instance.GetComponentsInChildren<Canvas>(true);
            foreach (Canvas c in hudCanvases)
            {
                // Không tắt canvas của chính PauseMenu
                if (c.gameObject == this.gameObject) continue;
                if (c.gameObject == pausePanel) continue;
                c.enabled = visible;
            }

            // Ẩn/hiện trực tiếp các thành phần HUD con
            HealthBarUI hb = GameHUD.Instance.GetComponentInChildren<HealthBarUI>(true);
            if (hb != null) hb.gameObject.SetActive(visible);

            SkillHUD sh = GameHUD.Instance.GetComponentInChildren<SkillHUD>(true);
            if (sh != null) sh.gameObject.SetActive(visible);

            MetaAwarenessMeterUI meter = GameHUD.Instance.GetComponentInChildren<MetaAwarenessMeterUI>(true);
            if (meter != null) meter.gameObject.SetActive(visible);
        }

        // Tìm MetaAwarenessMeter trên canvas riêng (nếu không nằm trong GameHUD)
        if (MetaAwarenessMeterUI.Instance != null)
        {
            MetaAwarenessMeterUI.Instance.gameObject.SetActive(visible);
            // Ẩn luôn canvas cha nếu là canvas riêng
            Canvas meterCanvas = MetaAwarenessMeterUI.Instance.GetComponentInParent<Canvas>();
            if (meterCanvas != null && meterCanvas.gameObject != this.gameObject
                && (GameHUD.Instance == null || !meterCanvas.transform.IsChildOf(GameHUD.Instance.transform)))
            {
                meterCanvas.enabled = visible;
            }
        }

        // Ẩn standalone HealthBarCanvas (nếu có)
        GameObject standaloneHB = GameObject.Find("HealthBarCanvas_Standalone");
        if (standaloneHB != null)
        {
            Canvas c = standaloneHB.GetComponent<Canvas>();
            if (c != null) c.enabled = visible;
        }

        // Ẩn Boss health bar (nếu đang hiển thị) - tìm theo tên
        GameObject bossHB = GameObject.Find("BossHealthBar");
        if (bossHB != null) bossHB.SetActive(visible);

        // Ẩn hộp thoại Dialogue (dùng Canvas.enabled để không phá Coroutine)
        DialogueUI dialogueUI = FindAnyObjectByType<DialogueUI>(FindObjectsInactive.Include);
        if (dialogueUI != null)
        {
            Canvas dlgCanvas = dialogueUI.GetComponent<Canvas>();
            if (dlgCanvas == null) dlgCanvas = dialogueUI.GetComponentInParent<Canvas>();
            if (dlgCanvas != null)
            {
                dlgCanvas.enabled = visible;
            }
            else
            {
                // Fallback: ẩn CanvasGroup nếu có
                CanvasGroup cg = dialogueUI.GetComponent<CanvasGroup>();
                if (cg == null) cg = dialogueUI.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = visible ? 1f : 0f;
                cg.blocksRaycasts = visible;
            }
        }

        // Ẩn luôn DialogueManager canvas (nếu có)
        if (DialogueManager.Instance != null)
        {
            Canvas dlgMgrCanvas = DialogueManager.Instance.GetComponentInChildren<Canvas>(true);
            if (dlgMgrCanvas != null && dlgMgrCanvas.gameObject != this.gameObject)
            {
                dlgMgrCanvas.enabled = visible;
            }
        }
    }

    private void OpenSettings()
    {
        SettingsUI settingsUI = FindAnyObjectByType<SettingsUI>();
        if (settingsUI == null)
        {
            settingsUI = SettingsUI.CreateRuntimeUI();
        }
        if (settingsUI != null)
        {
            settingsUI.Show();
        }
    }

    private void ShowQuitConfirmation()
    {
        if (confirmQuitPanel != null)
        {
            confirmQuitPanel.SetActive(true);
            return;
        }

        // Runtime fallback UI does not always have a confirmation panel.
        QuitToMainMenu();
    }

    private void HideQuitConfirmation()
    {
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
    }

    private void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        GameDataManager.Save();
        SceneManager.LoadScene(SceneIds.MainMenu);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsMenuScene(scene.name)) return;

        isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (confirmQuitPanel != null) confirmQuitPanel.SetActive(false);
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }

    private static bool IsMenuScene(string sceneName)
    {
        return SceneIds.IsMenuScene(sceneName);
    }

    private bool CanPauseCurrentScene()
    {
        return !IsMenuScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
        if (Time.timeScale == 0f) Time.timeScale = 1f;
    }

    public static PauseMenuUI CreateRuntimeUI()
    {
        GameObject go = new GameObject("PauseMenuUI");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1f;
        go.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        PauseMenuUI pauseMenu = go.AddComponent<PauseMenuUI>();

        // Panel background
        GameObject panel = new GameObject("PausePanel");
        panel.transform.SetParent(go.transform, false);
        Image panelImage = panel.AddComponent<Image>();
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // Use custom pause panel sprite
        Sprite pauseSprite = UIAssetLoader.LoadSprite("Pause Panel");
        if (pauseSprite != null)
        {
            panelImage.sprite = pauseSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = Color.white;
        }
        else
        {
            panelImage.color = new Color(0f, 0f, 0f, 0.8f);
        }

        // Resume button
        Sprite resumeSprite = UIAssetLoader.LoadSprite("resumebut");
        GameObject resumeGo = new GameObject("ResumeButton");
        resumeGo.transform.SetParent(panel.transform, false);
        Image resumeImg = resumeGo.AddComponent<Image>();
        Button resumeBtn = resumeGo.AddComponent<Button>();
        resumeBtn.targetGraphic = resumeImg;
        RectTransform resumeRect = resumeGo.GetComponent<RectTransform>();
        resumeRect.anchoredPosition = new Vector2(0f, 40f);
        UIAssetLoader.ApplySpriteSimple(resumeImg, resumeSprite, new Color(0.2f, 0.6f, 0.2f, 1f));
        resumeRect.sizeDelta = resumeSprite != null ?
            new Vector2(200f, 200f * (resumeSprite.rect.height / resumeSprite.rect.width)) :
            new Vector2(200f, 50f);

        // Quit/MainMenu button
        Sprite quitSprite = UIAssetLoader.LoadSprite("quitbut");
        GameObject quitGo = new GameObject("QuitButton");
        quitGo.transform.SetParent(panel.transform, false);
        Image quitImg = quitGo.AddComponent<Image>();
        Button quitBtn = quitGo.AddComponent<Button>();
        quitBtn.targetGraphic = quitImg;
        RectTransform quitRect = quitGo.GetComponent<RectTransform>();
        quitRect.anchoredPosition = new Vector2(0f, -40f);
        UIAssetLoader.ApplySpriteSimple(quitImg, quitSprite, new Color(0.6f, 0.2f, 0.2f, 1f));
        quitRect.sizeDelta = quitSprite != null ?
            new Vector2(200f, 200f * (quitSprite.rect.height / quitSprite.rect.width)) :
            new Vector2(200f, 50f);

        pauseMenu.pausePanel = panel;
        pauseMenu.resumeButton = resumeBtn;
        pauseMenu.quitButton = quitBtn;

        DontDestroyOnLoad(go);
        return pauseMenu;
    }
}
