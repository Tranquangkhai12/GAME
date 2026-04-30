using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

/// <summary>
/// Scene transition effect — fade, async loading screen, and glitch transitions.
/// Singleton, persists across scene loads.
/// </summary>
public class SceneTransitionEffect : MonoBehaviour
{
    public static SceneTransitionEffect Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private float defaultFadeDuration = 0.4f;

    // ── Fade overlay ──
    private Canvas fadeCanvas;
    private CanvasGroup fadeGroup;
    private Image fadeImage;
    private bool isFading = false;
    private Coroutine currentFade;

    // ── Loading screen ──
    private GameObject loadingScreenGo;
    private CanvasGroup loadingGroup;
    private Image loadingBarFill;
    private Image loadingBarGlow;
    private TextMeshProUGUI loadingPercentText;
    private TextMeshProUGUI loadingTipText;

    public bool IsFading => isFading;
    public bool IsLoading { get; private set; }

    private static readonly string[] GameTips =
    {
        "TIP: Press ESC to pause the game",
        "TIP: Dash through enemies to dodge attacks",
        "TIP: Mystery potions have random effects",
        "TIP: Explore every corner for hidden loot",
        "TIP: Enemies grow stronger as you progress",
        "TIP: Checkpoints save your progress automatically",
        "TIP: Watch your health bar closely in combat"
    };

    // ────────────────────────────────────────────────────────────────
    //  Lifecycle
    // ────────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildFadeUI();
        BuildLoadingScreenUI();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsLoading && fadeGroup != null && fadeGroup.alpha > 0.5f)
        {
            FadeIn();
        }
    }

    // ────────────────────────────────────────────────────────────────
    //  Fade API (quick transitions)
    // ────────────────────────────────────────────────────────────────

    public void FadeOut(float duration = -1f)
    {
        if (duration < 0f) duration = defaultFadeDuration;
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FadeRoutine(0f, 1f, duration));
    }

    public void FadeIn(float duration = -1f)
    {
        if (duration < 0f) duration = defaultFadeDuration;
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FadeRoutine(1f, 0f, duration));
    }

    public void DoTransition(float fadeDuration = -1f, float holdDuration = 0.2f)
    {
        if (fadeDuration < 0f) fadeDuration = defaultFadeDuration;
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(FullTransitionRoutine(fadeDuration, holdDuration));
    }

    public void DoGlitchTransition(float duration = 1f)
    {
        if (currentFade != null) StopCoroutine(currentFade);
        currentFade = StartCoroutine(GlitchTransitionRoutine(duration));
    }

    // ────────────────────────────────────────────────────────────────
    //  Async Scene Loading with Loading Screen
    // ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Load a scene asynchronously with a full loading screen.
    /// </summary>
    public void LoadSceneWithScreen(string sceneName)
    {
        if (IsLoading) return;
        StartCoroutine(AsyncLoadRoutine(sceneName));
    }

    private IEnumerator AsyncLoadRoutine(string sceneName)
    {
        IsLoading = true;

        // Prepare loading screen
        ResetLoadingScreen();

        // Show loading screen
        if (loadingScreenGo != null) loadingScreenGo.SetActive(true);
        yield return StartCoroutine(FadeCanvasGroup(loadingGroup, 0f, 1f, 0.15f));

        // Start async scene load
        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName);
        if (asyncOp == null)
        {
            Debug.LogError($"[SceneTransition] Failed to start async load: {sceneName}");
            yield return StartCoroutine(FadeCanvasGroup(loadingGroup, 1f, 0f, 0.2f));
            if (loadingScreenGo != null) loadingScreenGo.SetActive(false);
            IsLoading = false;
            yield break;
        }

        asyncOp.allowSceneActivation = false;

        float displayProgress = 0f;

        // Track loading progress (Unity goes 0 → 0.9, then waits)
        while (asyncOp.progress < 0.9f)
        {
            float realProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
            displayProgress = Mathf.MoveTowards(displayProgress, realProgress, Time.unscaledDeltaTime * 2.5f);
            UpdateLoadingBar(displayProgress);
            yield return null;
        }

        // Scene ready — animate bar to 100%
        while (displayProgress < 1f)
        {
            displayProgress = Mathf.MoveTowards(displayProgress, 1f, Time.unscaledDeltaTime * 4f);
            UpdateLoadingBar(displayProgress);
            yield return null;
        }

        UpdateLoadingBar(1f);

        // Brief hold at 100%
        yield return new WaitForSecondsRealtime(0.2f);

        // Activate scene
        asyncOp.allowSceneActivation = true;

        // Wait for scene to fully activate
        while (!asyncOp.isDone)
            yield return null;

        yield return null; // One extra frame for setup

        // Fade loading screen out
        yield return StartCoroutine(FadeCanvasGroup(loadingGroup, 1f, 0f, 0.3f));

        if (loadingScreenGo != null) loadingScreenGo.SetActive(false);
        IsLoading = false;
    }

    private void ResetLoadingScreen()
    {
        if (loadingBarFill != null) loadingBarFill.fillAmount = 0f;
        if (loadingPercentText != null) loadingPercentText.text = "0%";
        if (loadingTipText != null)
            loadingTipText.text = GameTips[Random.Range(0, GameTips.Length)];
        if (loadingBarGlow != null)
        {
            Color c = loadingBarGlow.color;
            c.a = 0.3f;
            loadingBarGlow.color = c;
        }
    }

    private void UpdateLoadingBar(float progress)
    {
        if (loadingBarFill != null) loadingBarFill.fillAmount = progress;
        if (loadingPercentText != null) loadingPercentText.text = Mathf.RoundToInt(progress * 100f) + "%";

        // Subtle glow pulse
        if (loadingBarGlow != null)
        {
            float pulse = 0.3f + 0.2f * Mathf.Sin(Time.unscaledTime * 4f);
            Color c = loadingBarGlow.color;
            c.a = pulse;
            loadingBarGlow.color = c;
        }
    }

    // ────────────────────────────────────────────────────────────────
    //  Fade Routines
    // ────────────────────────────────────────────────────────────────

    private IEnumerator FadeRoutine(float fromAlpha, float toAlpha, float duration)
    {
        isFading = true;
        EnsureFadeUI();
        if (fadeGroup == null) { isFading = false; yield break; }

        fadeGroup.alpha = fromAlpha;
        fadeGroup.blocksRaycasts = toAlpha > 0.5f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        fadeGroup.alpha = toAlpha;
        fadeGroup.blocksRaycasts = toAlpha > 0.1f;
        isFading = false;
        currentFade = null;
    }

    private IEnumerator FullTransitionRoutine(float fadeDuration, float holdDuration)
    {
        yield return StartCoroutine(FadeRoutine(0f, 1f, fadeDuration));
        yield return new WaitForSecondsRealtime(holdDuration);
        yield return StartCoroutine(FadeRoutine(1f, 0f, fadeDuration));
    }

    private IEnumerator GlitchTransitionRoutine(float totalDuration)
    {
        isFading = true;
        EnsureFadeUI();

        float half = totalDuration * 0.5f;

        float elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            if (fadeGroup != null) fadeGroup.alpha = t;
            if (fadeImage != null)
            {
                RectTransform rt = fadeImage.rectTransform;
                float jitter = (1f - t) * 5f;
                rt.anchoredPosition = new Vector2(
                    Random.Range(-jitter, jitter),
                    Random.Range(-jitter, jitter));
            }
            yield return null;
        }

        if (fadeImage != null) fadeImage.rectTransform.anchoredPosition = Vector2.zero;
        yield return new WaitForSecondsRealtime(0.2f);

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(elapsed / half);
            if (fadeGroup != null) fadeGroup.alpha = t;
            yield return null;
        }

        if (fadeGroup != null)
        {
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
        }
        isFading = false;
        currentFade = null;
    }

    /// <summary>
    /// Generic CanvasGroup fade helper (for loading screen).
    /// </summary>
    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;
        float elapsed = 0f;
        group.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = to;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Construction: Fade Overlay
    // ────────────────────────────────────────────────────────────────

    private void EnsureFadeUI()
    {
        if (fadeCanvas != null && fadeGroup != null && fadeImage != null) return;
        BuildFadeUI();
    }

    private void BuildFadeUI()
    {
        fadeCanvas = gameObject.GetComponent<Canvas>();
        if (fadeCanvas == null)
        {
            fadeCanvas = gameObject.AddComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 9999;
        }

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
        }

        Transform existing = transform.Find("FadePanel");
        GameObject panel;
        if (existing != null)
            panel = existing.gameObject;
        else
        {
            panel = new GameObject("FadePanel");
            panel.transform.SetParent(transform, false);
        }

        RectTransform rt = panel.GetComponent<RectTransform>();
        if (rt == null) rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        fadeImage = panel.GetComponent<Image>();
        if (fadeImage == null) fadeImage = panel.AddComponent<Image>();
        fadeImage.raycastTarget = false;
        fadeImage.color = Color.black;

        fadeGroup = panel.GetComponent<CanvasGroup>();
        if (fadeGroup == null) fadeGroup = panel.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Construction: Loading Screen
    // ────────────────────────────────────────────────────────────────

    private void BuildLoadingScreenUI()
    {
        // Standalone object (NOT parented to avoid nested canvas issues)
        loadingScreenGo = new GameObject("LoadingScreen");
        DontDestroyOnLoad(loadingScreenGo);

        Canvas loadingCanvas = loadingScreenGo.AddComponent<Canvas>();
        loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        loadingCanvas.sortingOrder = 10000; // Above fade overlay

        CanvasScaler scaler = loadingScreenGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        loadingScreenGo.AddComponent<GraphicRaycaster>();

        loadingGroup = loadingScreenGo.AddComponent<CanvasGroup>();
        loadingGroup.alpha = 0f;
        loadingGroup.blocksRaycasts = true;
        loadingGroup.interactable = false;

        // ── Background (full screen) ──
        GameObject bgGo = CreateStretchedChild("Background", loadingScreenGo);
        Image bgImage = bgGo.AddComponent<Image>();
        Sprite bgSprite = UIAssetLoader.LoadSprite("Whisk_6f8db9a1fa2f113b37e4ac914259830edr");
        if (bgSprite != null)
        {
            bgImage.sprite = bgSprite;
            bgImage.type = Image.Type.Simple;
            bgImage.preserveAspect = false;
            bgImage.color = Color.white;
        }
        else
        {
            bgImage.color = new Color(0.06f, 0.04f, 0.12f, 1f);
        }

        // ── Loading bar (below the title text, bigger) ──
        float barWidth = 600f;
        float barHeight = 32f;
        float barY = -50f; // Just below the SHADOW SLASH 2D title

        // Bar outer frame (dark navy)
        GameObject barFrameGo = CreateCenteredChild("BarFrame", loadingScreenGo, new Vector2(0f, barY), new Vector2(barWidth + 12f, barHeight + 12f));
        Image barFrameImg = barFrameGo.AddComponent<Image>();
        barFrameImg.color = new Color(0.08f, 0.09f, 0.18f, 0.95f);

        // Bar inner track
        GameObject barTrackGo = CreateStretchedChild("BarTrack", barFrameGo, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        Image barTrackImg = barTrackGo.AddComponent<Image>();
        barTrackImg.color = new Color(0.12f, 0.14f, 0.25f, 1f);

        // Bar fill (cyan, filled horizontally)
        GameObject barFillGo = CreateStretchedChild("BarFill", barTrackGo);
        loadingBarFill = barFillGo.AddComponent<Image>();
        loadingBarFill.color = new Color(0f, 0.88f, 0.95f, 1f);
        loadingBarFill.type = Image.Type.Filled;
        loadingBarFill.fillMethod = Image.FillMethod.Horizontal;
        loadingBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        loadingBarFill.fillAmount = 0f;

        // Bar glow overlay (subtle pulse)
        GameObject barGlowGo = CreateStretchedChild("BarGlow", barTrackGo, new Vector2(-2f, -2f), new Vector2(2f, 2f));
        loadingBarGlow = barGlowGo.AddComponent<Image>();
        loadingBarGlow.color = new Color(0.4f, 1f, 1f, 0.3f);
        loadingBarGlow.raycastTarget = false;

        // ── Percentage text ──
        GameObject percentGo = CreateCenteredChild("PercentText", loadingScreenGo, new Vector2(0f, barY - 35f), new Vector2(200f, 36f));
        loadingPercentText = percentGo.AddComponent<TextMeshProUGUI>();
        loadingPercentText.text = "0%";
        loadingPercentText.fontSize = 24;
        loadingPercentText.color = new Color(0.7f, 0.92f, 1f, 0.9f);
        loadingPercentText.alignment = TextAlignmentOptions.Center;
        loadingPercentText.fontStyle = FontStyles.Bold;

        // ── Tip text ──
        GameObject tipGo = CreateCenteredChild("TipText", loadingScreenGo, new Vector2(0f, barY - 70f), new Vector2(700f, 30f));
        loadingTipText = tipGo.AddComponent<TextMeshProUGUI>();
        loadingTipText.text = "";
        loadingTipText.fontSize = 16;
        loadingTipText.color = new Color(0.55f, 0.6f, 0.7f, 0.75f);
        loadingTipText.alignment = TextAlignmentOptions.Center;
        loadingTipText.fontStyle = FontStyles.Italic;

        loadingScreenGo.SetActive(false);
    }

    // ── UI Helpers ──

    private static GameObject CreateStretchedChild(string name, GameObject parent, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return go;
    }

    private static GameObject CreateCenteredChild(string name, GameObject parent, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return go;
    }
}
