using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight TextMeshPro dialogue overlay.
/// - Uses unscaled time (works during pause).
/// - Minimal allocations (reveals characters via maxVisibleCharacters).
/// - Can be auto-created at runtime (see CreateRuntimeUI).
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("Timing")]
    [SerializeField] private float fadeSpeed = 10f;
    [SerializeField] private float charactersPerSecond = 45f;
    [SerializeField] private float defaultHoldSeconds = 2.8f;

    [Header("Layout")]
    [SerializeField] private bool useTypewriter = true;

    [Header("Glitch Effect")]
    [SerializeField] private float glitchIntensity = 0.1f;
    [SerializeField] private float glitchFrequency = 0.05f;
    [SerializeField] private int glitchCharacterOffset = 2;

    private Coroutine runningRoutine;
    private Coroutine glitchRoutine;
    private bool isGlitching = false;

    public bool IsShowing { get; private set; }

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (dialogueText != null)
        {
            dialogueText.raycastTarget = false;
            // Ép tự động xuống dòng và loại bỏ tràn viền
            dialogueText.textWrappingMode = TextWrappingModes.Normal;
            dialogueText.overflowMode = TextOverflowModes.Truncate;

            TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("PressStart2P-Regular SDF");
            if (pixelFont != null)
            {
                dialogueText.font = pixelFont;
                dialogueText.fontSize = 16f;
                dialogueText.alignment = TextAlignmentOptions.TopLeft;
                dialogueText.lineSpacing = 60f; // Tăng MẠNH khoảng cách giữa các dòng
            }

            // Fix lỗi text lệch so với box:
            // Đảm bảo Text RectTransform chiếm trọn box trừ đi padding
            RectTransform textRt = dialogueText.GetComponent<RectTransform>();
            if (textRt != null)
            {
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                // Căn chuẩn lề: Đẩy trái 180px để hở avatar, lùi phải 35px, tụt trên 45px
                textRt.offsetMin = new Vector2(180f, 20f);
                textRt.offsetMax = new Vector2(-35f, -45f);
            }
        }

        // Tắt toàn bộ Fitter/Layout Group (nếu có ở Prefab) để ô chat cố định không phình ra!
        var fitter = GetComponent<UnityEngine.UI.ContentSizeFitter>();
        if (fitter != null) Destroy(fitter);

        var layoutGroup = GetComponent<UnityEngine.UI.LayoutGroup>();
        if (layoutGroup != null) Destroy(layoutGroup);

        // Khóa kích thước khung thoại cố định
        RectTransform rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 20f);
            rt.sizeDelta = new Vector2(750f, 160f);
        }

        canvasGroup.alpha = 0f;
        IsShowing = false;
    }

    public void ShowLine(string line, float holdSeconds = -1f, bool useGlitch = false)
    {
        if (dialogueText == null) return;
        if (string.IsNullOrEmpty(line)) return;

        if (holdSeconds <= 0f) holdSeconds = defaultHoldSeconds;

        if (runningRoutine != null) StopCoroutine(runningRoutine);
        if (glitchRoutine != null) StopCoroutine(glitchRoutine);

        runningRoutine = StartCoroutine(ShowRoutine(line, holdSeconds, useGlitch));
    }

    public void HideInstant()
    {
        if (runningRoutine != null) StopCoroutine(runningRoutine);
        if (glitchRoutine != null) StopCoroutine(glitchRoutine);
        runningRoutine = null;
        glitchRoutine = null;
        isGlitching = false;
        IsShowing = false;
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (dialogueText != null) dialogueText.characterSpacing = 0f;
    }

    IEnumerator ShowRoutine(string line, float holdSeconds, bool useGlitch)
    {
        IsShowing = true;

        // Fade in
        while (canvasGroup.alpha < 0.99f)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
        canvasGroup.alpha = 1f;

        // Text
        dialogueText.text = line;
        dialogueText.ForceMeshUpdate();

        // Start glitch effect if requested
        if (useGlitch && dialogueText != null)
        {
            isGlitching = true;
            glitchRoutine = StartCoroutine(GlitchEffect());
        }

        if (useTypewriter)
        {
            int total = dialogueText.textInfo.characterCount;
            dialogueText.maxVisibleCharacters = 0;

            float t = 0f;
            int lastVisible = 0;
            while (dialogueText.maxVisibleCharacters < total)
            {
                t += Time.unscaledDeltaTime * charactersPerSecond;
                int visible = Mathf.Clamp(Mathf.FloorToInt(t), 0, total);
                if (visible > lastVisible)
                {
                    // Play a single blip for newly revealed characters (limit to 1 per frame)
                    for (int i = lastVisible; i < visible; i++)
                    {
                        char c = dialogueText.text[i];
                        if (char.IsLetterOrDigit(c))
                        {
                            AudioManager.PlaySFX("dialogueblip");
                            break;
                        }
                    }
                    lastVisible = visible;
                }
                dialogueText.maxVisibleCharacters = visible;
                yield return null;
            }
            dialogueText.maxVisibleCharacters = total;
        }
        else
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        // Hold
        float endHold = Time.unscaledTime + holdSeconds;
        while (Time.unscaledTime < endHold)
        {
            yield return null;
        }

        // Stop glitch before fade out
        if (glitchRoutine != null)
        {
            StopCoroutine(glitchRoutine);
            glitchRoutine = null;
            isGlitching = false;
            if (dialogueText != null) dialogueText.characterSpacing = 0f;
        }

        // Fade out
        while (canvasGroup.alpha > 0.01f)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeSpeed * Time.unscaledDeltaTime);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        IsShowing = false;
        runningRoutine = null;
    }

    /// <summary>
    /// Glitch effect: random character spacing and slight position jitter.
    /// Creates a "reality breaking" visual when Hero becomes self-aware.
    /// </summary>
    IEnumerator GlitchEffect()
    {
        while (isGlitching && dialogueText != null)
        {
            // Random character spacing offset
            float spacingRange = Mathf.Max(1f, glitchCharacterOffset) * glitchIntensity;
            float spacing = Random.Range(-spacingRange, spacingRange) * 10f;
            dialogueText.characterSpacing = spacing;

            // Optional: Add vertex jitter (more expensive, but more dramatic)
            // For pixel art, character spacing glitch is usually enough

            yield return new WaitForSecondsRealtime(glitchFrequency);
        }

        // Reset spacing when done
        if (dialogueText != null) dialogueText.characterSpacing = 0f;
    }

    /// <summary>
    /// Creates a simple overlay Canvas + TMP text at runtime.
    /// Use this if you don't want to set up UI in the scene yet.
    /// </summary>
    public static DialogueUI CreateRuntimeUI()
    {
        GameObject canvasGo = new GameObject("MetaDialogueCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject root = new GameObject("DialogueUI");
        root.transform.SetParent(canvasGo.transform, false);

        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0f);
        rootRt.anchorMax = new Vector2(0.5f, 0f);
        rootRt.pivot = new Vector2(0.5f, 0f);
        rootRt.anchoredPosition = new Vector2(0f, 20f);
        rootRt.sizeDelta = new Vector2(750f, 160f);

        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        GameObject textGo = new GameObject("Text");
        textGo.transform.SetParent(root.transform, false);
        RectTransform textRt = textGo.AddComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(180f, 20f);
        textRt.offsetMax = new Vector2(-35f, -45f);

        TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 12f;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.lineSpacing = 45f; // Áp dụng line spacing lớn
        tmp.raycastTarget = false;
        tmp.text = "";
        tmp.color = new Color(1f, 1f, 1f, 0.95f);

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("PressStart2P-Regular SDF");
        if (font != null) tmp.font = font;

        // Background: use custom dialogue sprite if available
        Image bg = root.AddComponent<Image>();
        bg.raycastTarget = false;
        Sprite dialogueSprite = UIAssetLoader.LoadSprite("dialogue");
        if (dialogueSprite != null)
        {
            bg.sprite = dialogueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            // Larger panel to fit the Devs' long text!
            rootRt.sizeDelta = new Vector2(750f, 160f);
        }
        else
        {
            bg.color = new Color(0f, 0f, 0f, 0.6f); // Make default darker for pixel font
        }

        DialogueUI ui = root.AddComponent<DialogueUI>();
        ui.canvasGroup = cg;
        ui.dialogueText = tmp;
        ui.useTypewriter = true;

        Object.DontDestroyOnLoad(canvasGo);
        return ui;
    }
}

