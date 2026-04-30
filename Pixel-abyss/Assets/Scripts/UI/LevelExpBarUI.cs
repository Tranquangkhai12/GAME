using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Thanh EXP nhỏ trên HUD — hiển thị Level + thanh ngang EXP ngay khi đang chơi.
/// Tự khởi tạo runtime, không cần setup trong Editor.
/// </summary>
public class LevelExpBarUI : MonoBehaviour
{
    public static LevelExpBarUI Instance { get; private set; }

    private TextMeshProUGUI levelText;
    private Image expBarFill;
    private Image expBarBg;
    private CanvasGroup canvasGroup;

    private int cachedLevel = -1;
    private int cachedEXP = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!SceneIds.IsGameplayScene(scene)) return;

        GameObject go = new GameObject("LevelExpBarUI");
        go.AddComponent<LevelExpBarUI>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        BuildUI();
    }

    void Update()
    {
        // Chỉ cập nhật khi giá trị thay đổi (tiết kiệm hiệu năng)
        if (GameDataManager.currentLevel != cachedLevel || GameDataManager.currentEXP != cachedEXP)
        {
            cachedLevel = GameDataManager.currentLevel;
            cachedEXP = GameDataManager.currentEXP;
            RefreshUI();
        }

        // Ẩn nếu đang ở menu
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        bool show = SceneIds.IsGameplayScene(scene);
        if (canvasGroup != null) canvasGroup.alpha = show ? 1f : 0f;
    }

    private void RefreshUI()
    {
        if (levelText != null) levelText.text = $"Lv.{cachedLevel}";
        if (expBarFill != null)
        {
            int needed = 100 * cachedLevel;
            float pct = needed > 0 ? (float)cachedEXP / needed : 0f;
            expBarFill.fillAmount = Mathf.Clamp01(pct);
        }
    }

    private void BuildUI()
    {
        // Canvas
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90; // Dưới menu nhưng trên gameplay

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        // Container — góc dưới trái
        GameObject container = new GameObject("ExpContainer");
        container.transform.SetParent(transform, false);
        RectTransform containerRT = container.AddComponent<RectTransform>();
        containerRT.anchorMin = new Vector2(0f, 0f);
        containerRT.anchorMax = new Vector2(0f, 0f);
        containerRT.pivot = new Vector2(0f, 0f);
        containerRT.anchoredPosition = new Vector2(20f, 15f);
        containerRT.sizeDelta = new Vector2(220f, 32f);

        // Level Text
        GameObject lvGo = new GameObject("LevelText");
        lvGo.transform.SetParent(container.transform, false);
        RectTransform lvRT = lvGo.AddComponent<RectTransform>();
        lvRT.anchorMin = new Vector2(0f, 0f);
        lvRT.anchorMax = new Vector2(0f, 1f);
        lvRT.pivot = new Vector2(0f, 0.5f);
        lvRT.anchoredPosition = new Vector2(0f, 0f);
        lvRT.sizeDelta = new Vector2(55f, 0f);

        levelText = lvGo.AddComponent<TextMeshProUGUI>();
        levelText.text = "Lv.1";
        levelText.fontSize = 16;
        levelText.alignment = TextAlignmentOptions.MidlineLeft;
        levelText.color = new Color(0.8f, 0.95f, 1f);
        levelText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

        // EXP Bar Background
        GameObject barBgGo = new GameObject("ExpBarBg");
        barBgGo.transform.SetParent(container.transform, false);
        RectTransform barBgRT = barBgGo.AddComponent<RectTransform>();
        barBgRT.anchorMin = new Vector2(0f, 0.25f);
        barBgRT.anchorMax = new Vector2(1f, 0.75f);
        barBgRT.offsetMin = new Vector2(55f, 0f);
        barBgRT.offsetMax = new Vector2(0f, 0f);

        expBarBg = barBgGo.AddComponent<Image>();
        expBarBg.color = new Color(0.1f, 0.12f, 0.18f, 0.85f);

        // EXP Bar Fill
        GameObject barFillGo = new GameObject("ExpBarFill");
        barFillGo.transform.SetParent(barBgGo.transform, false);
        RectTransform barFillRT = barFillGo.AddComponent<RectTransform>();
        barFillRT.anchorMin = Vector2.zero;
        barFillRT.anchorMax = Vector2.one;
        barFillRT.offsetMin = Vector2.zero;
        barFillRT.offsetMax = Vector2.zero;

        expBarFill = barFillGo.AddComponent<Image>();
        expBarFill.color = new Color(0f, 0.85f, 0.95f, 0.9f);
        expBarFill.type = Image.Type.Filled;
        expBarFill.fillMethod = Image.FillMethod.Horizontal;
        expBarFill.fillOrigin = 0;
        expBarFill.fillAmount = 0f;

        // Outline glow cho thanh bar
        Outline glow = barBgGo.AddComponent<Outline>();
        glow.effectColor = new Color(0f, 0.7f, 0.9f, 0.3f);
        glow.effectDistance = new Vector2(1f, -1f);

        RefreshUI();
    }
}
