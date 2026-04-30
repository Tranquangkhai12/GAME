using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI glitch controller: element jitter, canvas shake, RGB split, and static noise overlay.
/// Place on a Canvas (or any RectTransform root) and call TriggerGlitch().
/// </summary>
public class UIGlitcher : MonoBehaviour
{
    public static UIGlitcher Instance { get; private set; }

    [Header("Targets")]
    [SerializeField] private RectTransform targetRoot;
    [SerializeField] private bool autoFindTargetRoot = true;
    [SerializeField] private bool includeInactive = true;

    [Header("Glitch Settings")]
    [SerializeField] private float baseDuration = 0.6f;
    [SerializeField] private float elementOffset = 8f;
    [SerializeField] private float screenShake = 6f;
    [SerializeField] private float rgbSplitOffset = 3f;
    [SerializeField] private bool enableRgbSplit = true;
    [SerializeField] private bool enableNoiseOverlay = true;
    [SerializeField] private float noiseAlpha = 0.35f;
    [SerializeField] private int noiseTextureSize = 64;
    [SerializeField] private float noiseUpdateRate = 0.05f;
    [SerializeField] private bool useUnscaledTime = true;

    [Header("Runtime Overlay (optional)")]
    [SerializeField] private RawImage noiseOverlay;
    [SerializeField] private CanvasGroup noiseGroup;

    private readonly List<RectTransform> glitchTargets = new List<RectTransform>();
    private readonly Dictionary<RectTransform, Vector2> originalPositions = new Dictionary<RectTransform, Vector2>();
    private readonly List<SplitText> splitTexts = new List<SplitText>();

    private Texture2D noiseTexture;
    private Color32[] noisePixels;
    private Coroutine glitchRoutine;
    private Coroutine noiseRoutine;
    private Vector2 rootOriginalPosition;
    private bool isPrepared = false;

    private class SplitText
    {
        public TextMeshProUGUI source;
        public TextMeshProUGUI red;
        public TextMeshProUGUI blue;
    }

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
        Prepare();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [ContextMenu("Test Glitch")]
    private void TestGlitch()
    {
        TriggerGlitch(0.5f);
    }

    /// <summary>
    /// Trigger a UI glitch effect.
    /// Intensity range 0-1.
    /// </summary>
    public void TriggerGlitch(float intensity)
    {
        TriggerGlitch(intensity, baseDuration);
    }

    /// <summary>
    /// Trigger a UI glitch effect with custom duration.
    /// </summary>
    public void TriggerGlitch(float intensity, float duration)
    {
        Prepare();

        intensity = Mathf.Clamp01(intensity);
        duration = Mathf.Max(0.05f, duration);

        if (glitchRoutine != null) StopCoroutine(glitchRoutine);
        glitchRoutine = StartCoroutine(GlitchRoutine(intensity, duration));
    }

    public static void TryTrigger(float intensity, float duration = -1f)
    {
        if (Instance == null) return;
        if (duration <= 0f) Instance.TriggerGlitch(intensity);
        else Instance.TriggerGlitch(intensity, duration);
    }

    private void Prepare()
    {
        if (isPrepared) return;
        isPrepared = true;

        if (targetRoot == null && autoFindTargetRoot)
        {
            targetRoot = GetComponent<RectTransform>();
            if (targetRoot == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null) targetRoot = canvas.GetComponent<RectTransform>();
            }
        }

        if (targetRoot == null)
        {
            targetRoot = GetComponent<RectTransform>();
        }

        CacheTargets();

        if (enableNoiseOverlay && noiseOverlay == null)
        {
            BuildNoiseOverlay();
        }

        if (enableRgbSplit)
        {
            BuildRGBSplitCopies();
        }
    }

    private void CacheTargets()
    {
        glitchTargets.Clear();

        if (targetRoot == null) return;

        RectTransform[] rects = targetRoot.GetComponentsInChildren<RectTransform>(includeInactive);
        foreach (RectTransform rt in rects)
        {
            if (rt == null) continue;
            if (rt == targetRoot) continue;
            if (ShouldIgnore(rt)) continue;
            glitchTargets.Add(rt);
        }
    }

    private void CaptureOriginalPositions()
    {
        originalPositions.Clear();
        foreach (RectTransform rt in glitchTargets)
        {
            if (rt == null) continue;
            originalPositions[rt] = rt.anchoredPosition;
        }

        if (targetRoot != null)
        {
            rootOriginalPosition = targetRoot.anchoredPosition;
        }
    }

    private bool ShouldIgnore(RectTransform rt)
    {
        if (rt.GetComponent<UIGlitchIgnore>() != null) return true;
        if (rt.GetComponent<UIGlitcherTextClone>() != null) return true;
        if (noiseOverlay != null && rt == noiseOverlay.rectTransform) return true;
        return false;
    }

    private void BuildNoiseOverlay()
    {
        if (targetRoot == null) return;

        GameObject noiseGo = new GameObject("UIGlitchNoise");
        noiseGo.transform.SetParent(targetRoot, false);

        RectTransform rt = noiseGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        noiseOverlay = noiseGo.AddComponent<RawImage>();
        noiseOverlay.raycastTarget = false;

        noiseGroup = noiseGo.AddComponent<CanvasGroup>();
        noiseGroup.alpha = 0f;
        noiseGroup.interactable = false;
        noiseGroup.blocksRaycasts = false;

        noiseTexture = new Texture2D(noiseTextureSize, noiseTextureSize, TextureFormat.RGBA32, false);
        noiseTexture.filterMode = FilterMode.Point;
        noiseTexture.wrapMode = TextureWrapMode.Clamp;
        noisePixels = new Color32[noiseTextureSize * noiseTextureSize];
        noiseOverlay.texture = noiseTexture;

        FillNoiseTexture();
    }

    private void BuildRGBSplitCopies()
    {
        if (targetRoot == null) return;

        TextMeshProUGUI[] texts = targetRoot.GetComponentsInChildren<TextMeshProUGUI>(includeInactive);
        foreach (TextMeshProUGUI text in texts)
        {
            if (text == null) continue;
            if (text.GetComponent<UIGlitcherTextClone>() != null) continue;

            SplitText split = new SplitText
            {
                source = text,
                red = CreateTextClone(text, "_RGB_Red", new Color(1f, 0.2f, 0.2f, text.color.a)),
                blue = CreateTextClone(text, "_RGB_Blue", new Color(0.2f, 0.6f, 1f, text.color.a))
            };

            if (split.red != null) split.red.gameObject.SetActive(false);
            if (split.blue != null) split.blue.gameObject.SetActive(false);

            splitTexts.Add(split);
        }
    }

    private TextMeshProUGUI CreateTextClone(TextMeshProUGUI source, string suffix, Color color)
    {
        GameObject go = new GameObject(source.name + suffix);
        go.transform.SetParent(source.transform, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI clone = go.AddComponent<TextMeshProUGUI>();
        CopyTextSettings(source, clone);
        clone.color = color;
        clone.raycastTarget = false;

        UIGlitcherTextClone marker = go.AddComponent<UIGlitcherTextClone>();
        marker.source = source;

        return clone;
    }

    private void CopyTextSettings(TextMeshProUGUI source, TextMeshProUGUI target)
    {
        if (source == null || target == null) return;

        target.font = source.font;
        target.fontSize = source.fontSize;
        target.alignment = source.alignment;
        target.textWrappingMode = source.textWrappingMode;
        target.overflowMode = source.overflowMode;
        target.richText = source.richText;
        target.text = source.text;
        target.lineSpacing = source.lineSpacing;
        target.characterSpacing = source.characterSpacing;
        target.paragraphSpacing = source.paragraphSpacing;
        target.enableAutoSizing = source.enableAutoSizing;
        target.fontSizeMin = source.fontSizeMin;
        target.fontSizeMax = source.fontSizeMax;
    }

    private IEnumerator GlitchRoutine(float intensity, float duration)
    {
        CaptureOriginalPositions();

        if (enableRgbSplit)
        {
            foreach (SplitText split in splitTexts)
            {
                if (split?.red != null) split.red.gameObject.SetActive(true);
                if (split?.blue != null) split.blue.gameObject.SetActive(true);
            }
        }

        if (enableNoiseOverlay && noiseGroup != null)
        {
            noiseGroup.alpha = noiseAlpha * intensity;
            if (noiseRoutine != null) StopCoroutine(noiseRoutine);
            noiseRoutine = StartCoroutine(NoiseRoutine());
        }

        float startTime = useUnscaledTime ? Time.unscaledTime : Time.time;
        float endTime = startTime + duration;

        while ((useUnscaledTime ? Time.unscaledTime : Time.time) < endTime)
        {
            foreach (RectTransform rt in glitchTargets)
            {
                if (rt == null) continue;
                if (!originalPositions.TryGetValue(rt, out Vector2 original)) continue;
                rt.anchoredPosition = original + Random.insideUnitCircle * elementOffset * intensity;
            }

            if (targetRoot != null)
            {
                targetRoot.anchoredPosition = rootOriginalPosition + Random.insideUnitCircle * screenShake * intensity;
            }

            UpdateRGBSplit(intensity);

            yield return null;
        }

        foreach (KeyValuePair<RectTransform, Vector2> kvp in originalPositions)
        {
            if (kvp.Key != null) kvp.Key.anchoredPosition = kvp.Value;
        }

        if (targetRoot != null) targetRoot.anchoredPosition = rootOriginalPosition;

        if (enableRgbSplit)
        {
            foreach (SplitText split in splitTexts)
            {
                if (split?.red != null) split.red.rectTransform.anchoredPosition = Vector2.zero;
                if (split?.blue != null) split.blue.rectTransform.anchoredPosition = Vector2.zero;
                if (split?.red != null) split.red.gameObject.SetActive(false);
                if (split?.blue != null) split.blue.gameObject.SetActive(false);
            }
        }

        if (enableNoiseOverlay && noiseGroup != null)
        {
            noiseGroup.alpha = 0f;
        }

        if (noiseRoutine != null)
        {
            StopCoroutine(noiseRoutine);
            noiseRoutine = null;
        }

        glitchRoutine = null;
    }

    private void UpdateRGBSplit(float intensity)
    {
        if (!enableRgbSplit) return;

        Vector2 offset = Random.insideUnitCircle * rgbSplitOffset * intensity;

        foreach (SplitText split in splitTexts)
        {
            if (split == null || split.source == null) continue;

            if (split.red != null && split.red.text != split.source.text)
            {
                split.red.text = split.source.text;
            }
            if (split.blue != null && split.blue.text != split.source.text)
            {
                split.blue.text = split.source.text;
            }

            if (split.red != null) split.red.rectTransform.anchoredPosition = offset;
            if (split.blue != null) split.blue.rectTransform.anchoredPosition = -offset;
        }
    }

    private IEnumerator NoiseRoutine()
    {
        float wait = Mathf.Max(0.01f, noiseUpdateRate);
        while (true)
        {
            FillNoiseTexture();
            yield return useUnscaledTime ? new WaitForSecondsRealtime(wait) : new WaitForSeconds(wait);
        }
    }

    private void FillNoiseTexture()
    {
        if (noiseTexture == null || noisePixels == null) return;

        for (int i = 0; i < noisePixels.Length; i++)
        {
            byte value = (byte)Random.Range(0, 255);
            noisePixels[i] = new Color32(value, value, value, 255);
        }

        noiseTexture.SetPixels32(noisePixels);
        noiseTexture.Apply(false);
    }
}

/// <summary>
/// Marker for UI elements that should not be affected by UIGlitcher.
/// </summary>
public class UIGlitchIgnore : MonoBehaviour { }

/// <summary>
/// Marker for RGB split text clones.
/// </summary>
public class UIGlitcherTextClone : MonoBehaviour
{
    public TextMeshProUGUI source;
}
