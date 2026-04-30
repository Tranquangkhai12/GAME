using UnityEngine;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private HealthBarUI healthBar;
    [SerializeField] private PauseMenuUI pauseMenu;

    [Header("Settings")]
    [SerializeField] private bool showHealthBar = true;
    [SerializeField] private bool enablePauseMenu = true;

    public static GameHUD Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        Initialize();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (healthBar == null) healthBar = GetComponentInChildren<HealthBarUI>(true);
        if (pauseMenu == null) pauseMenu = GetComponentInChildren<PauseMenuUI>(true);

        ApplyFeatureFlags();
        UpdateCanvasVisibility(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        ApplyFeatureFlags();
        UpdateCanvasVisibility(scene.name);
    }

    private void UpdateCanvasVisibility(string sceneName)
    {
        bool isMenuScene = SceneIds.IsMenuScene(sceneName);

        Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null) canvases[i].enabled = !isMenuScene;
        }
    }

    private void ApplyFeatureFlags()
    {
        if (healthBar != null)
        {
            healthBar.gameObject.SetActive(showHealthBar);
        }

        if (pauseMenu != null)
        {
            if (!enablePauseMenu)
            {
                pauseMenu.Resume();
            }
            pauseMenu.enabled = enablePauseMenu;
        }
    }

    public static void Initialize()
    {
        if (Instance != null) return;

        GameObject prefab = Resources.Load<GameObject>("GameHUD");
        if (prefab != null)
        {
            Instantiate(prefab);
            Debug.Log("[GameHUD] Instantiated from Resources");
            return;
        }

        CreateFallbackHUD();
    }

    private static void CreateFallbackHUD()
    {
        Debug.Log("[GameHUD] Creating fallback HUD");
        GameObject go = new GameObject("GameHUD_Fallback");
        GameHUD hud = go.AddComponent<GameHUD>();

        GameObject canvasGo = new GameObject("HUD_Canvas");
        canvasGo.transform.SetParent(go.transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGo.AddComponent<GraphicRaycaster>();

        hud.healthBar = HealthBarUI.CreateAttachedToCanvas(canvasGo.transform);

        if (FindAnyObjectByType<MetaAwarenessMeterUI>() == null)
        {
            MetaAwarenessMeterUI.CreateAttachedToCanvas(canvasGo.transform);
        }

        if (FindAnyObjectByType<PauseMenuUI>() == null)
        {
            hud.pauseMenu = PauseMenuUI.CreateRuntimeUI();
        }

        SkillHUD.CreateAttachedToCanvas(canvasGo.transform);

        hud.ApplyFeatureFlags();
    }
}
