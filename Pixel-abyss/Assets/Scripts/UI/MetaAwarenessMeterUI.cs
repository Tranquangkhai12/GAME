using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD element showing the player's meta-awareness level (0-100).
/// Uses the Meta-Awareness-Meter sprite from sources_ui.
/// Reads from StoryManager.GetAwarenessLevel().
/// </summary>
public class MetaAwarenessMeterUI : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Image fillImage;
    [SerializeField] private Image frameImage;

    [Header("Settings")]
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Gradient meterGradient;

    private float targetFill = 0f;
    private StoryManager subscribedStoryManager;

    public static MetaAwarenessMeterUI Instance { get; private set; }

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
        // Setup default gradient (blue → purple → red)
        if (meterGradient == null || meterGradient.colorKeys.Length == 0)
        {
            meterGradient = new Gradient();
            GradientColorKey[] colorKeys = new GradientColorKey[3];
            colorKeys[0] = new GradientColorKey(new Color(0.2f, 0.4f, 1f), 0f);
            colorKeys[1] = new GradientColorKey(new Color(0.6f, 0.2f, 0.8f), 0.5f);
            colorKeys[2] = new GradientColorKey(new Color(1f, 0.1f, 0.1f), 1f);
            meterGradient.colorKeys = colorKeys;
        }

        TrySubscribeToStoryEvents();

        // Set initial value
        UpdateFromStoryManager();
    }

    void OnDestroy()
    {
        if (subscribedStoryManager != null)
        {
            subscribedStoryManager.OnAwarenessChanged -= OnAwarenessChanged;
            subscribedStoryManager = null;
        }
    }

    void Update()
    {
        if (subscribedStoryManager == null)
        {
            TrySubscribeToStoryEvents();
        }

        if (fillImage != null)
        {
            fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, targetFill, smoothSpeed * Time.deltaTime);

            if (meterGradient != null)
            {
                fillImage.color = meterGradient.Evaluate(fillImage.fillAmount);
            }
        }
    }

    private void TrySubscribeToStoryEvents()
    {
        StoryManager story = StoryManager.Instance;
        if (story == null || story == subscribedStoryManager) return;

        if (subscribedStoryManager != null)
        {
            subscribedStoryManager.OnAwarenessChanged -= OnAwarenessChanged;
        }

        subscribedStoryManager = story;
        subscribedStoryManager.OnAwarenessChanged += OnAwarenessChanged;
    }

    private void OnAwarenessChanged(int newAwareness)
    {
        targetFill = Mathf.Clamp01(newAwareness / 100f);
    }

    private void UpdateFromStoryManager()
    {
        int awareness = StoryManager.GetAwarenessLevel();
        targetFill = Mathf.Clamp01(awareness / 100f);
        if (fillImage != null)
        {
            fillImage.fillAmount = targetFill;
        }
    }

    /// <summary>
    /// Create MetaAwarenessMeterUI at runtime with sprite from sources_ui.
    /// </summary>
    public static MetaAwarenessMeterUI CreateRuntimeUI()
    {
        if (Instance != null) return Instance;

        // Find existing canvas or create one
        Canvas existingCanvas = null;
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in canvases)
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < 1000)
            {
                existingCanvas = c;
                break;
            }
        }

        Transform parent;
        if (existingCanvas != null)
        {
            parent = existingCanvas.transform;
        }
        else
        {
            GameObject canvasGo = new GameObject("AwarenessMeterCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();
            DontDestroyOnLoad(canvasGo);
            parent = canvasGo.transform;
        }

        // Container
        GameObject meterGo = new GameObject("MetaAwarenessMeter");
        meterGo.transform.SetParent(parent, false);
        RectTransform meterRect = meterGo.AddComponent<RectTransform>();
        meterRect.anchorMin = new Vector2(1, 1); // Top Right
        meterRect.anchorMax = new Vector2(1, 1);
        meterRect.pivot = new Vector2(1, 1);
        meterRect.anchoredPosition = new Vector2(-20, -20);
        meterRect.sizeDelta = new Vector2(200, 30);

        // Fill bar (underneath frame)
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(meterGo.transform, false);
        Image fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.4f, 0.2f, 0.8f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;
        fillImg.raycastTarget = false;
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4, 4);
        fillRect.offsetMax = new Vector2(-4, -4);

        // Frame overlay (custom sprite)
        Image frameImg = null;
        Sprite meterSprite = UIAssetLoader.LoadSprite("Meta-Awareness-Meter");
        if (meterSprite != null)
        {
            GameObject frameGo = new GameObject("Frame");
            frameGo.transform.SetParent(meterGo.transform, false);
            frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = meterSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;
            RectTransform frameRect = frameGo.GetComponent<RectTransform>();
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
        }
        else
        {
            // Fallback: add a simple border
            Image bgImg = meterGo.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            bgImg.raycastTarget = false;
        }

        MetaAwarenessMeterUI meterUI = meterGo.AddComponent<MetaAwarenessMeterUI>();
        meterUI.fillImage = fillImg;
        meterUI.frameImage = frameImg;

        return meterUI;
    }

    /// <summary>
    /// Create and attach to an existing canvas.
    /// </summary>
    public static MetaAwarenessMeterUI CreateAttachedToCanvas(Transform parentCanvas)
    {
        if (Instance != null) return Instance;

        // Container
        GameObject meterGo = new GameObject("MetaAwarenessMeter");
        meterGo.transform.SetParent(parentCanvas, false);
        RectTransform meterRect = meterGo.AddComponent<RectTransform>();
        meterRect.anchorMin = new Vector2(1, 1);
        meterRect.anchorMax = new Vector2(1, 1);
        meterRect.pivot = new Vector2(1, 1);
        meterRect.anchoredPosition = new Vector2(-20, -20);
        meterRect.sizeDelta = new Vector2(200, 30);

        // Fill bar
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(meterGo.transform, false);
        Image fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.4f, 0.2f, 0.8f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;
        fillImg.raycastTarget = false;
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4, 4);
        fillRect.offsetMax = new Vector2(-4, -4);

        // Frame overlay
        Image frameImg = null;
        Sprite meterSprite = UIAssetLoader.LoadSprite("Meta-Awareness-Meter");
        if (meterSprite != null)
        {
            GameObject frameGo = new GameObject("Frame");
            frameGo.transform.SetParent(meterGo.transform, false);
            frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = meterSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = Color.white;
            frameImg.raycastTarget = false;
            RectTransform frameRect = frameGo.GetComponent<RectTransform>();
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
        }
        else
        {
            Image bgImg = meterGo.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
            bgImg.raycastTarget = false;
        }

        MetaAwarenessMeterUI meterUI = meterGo.AddComponent<MetaAwarenessMeterUI>();
        meterUI.fillImage = fillImg;
        meterUI.frameImage = frameImg;

        return meterUI;
    }
}
