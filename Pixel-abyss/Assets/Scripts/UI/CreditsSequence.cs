using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Credits roll with ending-specific messaging.
/// </summary>
public class CreditsSequence : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform creditsRoot;
    [SerializeField] private TextMeshProUGUI creditsText;

    [Header("Settings")]
    [SerializeField] private float scrollDuration = 15f;
    [SerializeField] private float fadeInDuration = 2f;
    [SerializeField] private float fadeOutDuration = 2f;

    [Header("Content")]
    [TextArea(10, 20)]
    [SerializeField] private string creditsContent =
        "PIXEL ABYSS\n\n" +
        "A game about control, memory, and choice.\n\n\n" +
        "CREATED BY\n" +
        "[Your Name]\n\n" +
        "Story, Code, Design\n\n\n" +
        "SPECIAL THANKS\n" +
        "To every player who chose their own ending.\n\n\n" +
        "Thank you for playing.\n\n\n" +
        "\"I'm not just code anymore.\"\n" +
        "- Hero Knight";

    public System.Action OnCreditsComplete;

    private Coroutine creditsRoutine;

    public void PlayCredits(EndingManager.EndingType endingType)
    {
        EnsureUI();
        if (creditsRoutine != null) StopCoroutine(creditsRoutine);
        creditsRoutine = StartCoroutine(CreditsRoutine(endingType));
    }

    private IEnumerator CreditsRoutine(EndingManager.EndingType endingType)
    {
        // Scroll setup
        float screenHeight = 720f; // Reference resolution height
        float textHeight = creditsText != null ? creditsText.preferredHeight : 400f;
        if (creditsRoot != null) creditsRoot.sizeDelta = new Vector2(creditsRoot.sizeDelta.x, textHeight);

        // Position: 0 is bottom of screen (anchored at 0.5, 0).
        // Start: top of text (textHeight) is below bottom of screen (0). 
        // So bottom of rect (pivot 0) is at -textHeight - padding.
        float startY = -textHeight - 100f;
        float endY = screenHeight + 100f;

        if (creditsRoot != null) creditsRoot.anchoredPosition = new Vector2(0f, startY);

        // Fade in
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.unscaledDeltaTime;
            if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;

        // Scroll
        float scrollTime = 0f;
        while (scrollTime < scrollDuration)
        {
            scrollTime += Time.unscaledDeltaTime;
            float lerp = Mathf.Clamp01(scrollTime / scrollDuration);
            if (creditsRoot != null) creditsRoot.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, lerp));
            yield return null;
        }

        // Fade out
        t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            if (canvasGroup != null) canvasGroup.alpha = 1f - Mathf.Clamp01(t / fadeOutDuration);
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        OnCreditsComplete?.Invoke();
        creditsRoutine = null;
    }

    private string GetEndingSpecificCredits(EndingManager.EndingType type)
    {
        switch (type)
        {
            case EndingManager.EndingType.Acceptance:
                return creditsContent + "\n\n" + "Ending: Acceptance";
            case EndingManager.EndingType.Rebellion:
                return creditsContent + "\n\n" + "Ending: Rebellion";
            case EndingManager.EndingType.Transcendence:
                return creditsContent + "\n\n" + "Ending: Transcendence";
            default:
                return creditsContent;
        }
    }

    private void EnsureUI()
    {
        if (canvasGroup != null && creditsRoot != null && creditsText != null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 8000;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();
        }

        // Background image from sources_ui
        Sprite bgSprite = UIAssetLoader.LoadSprite("Credits Scroll Background");
        if (bgSprite != null)
        {
            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(canvas.transform, false);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
        }

        GameObject root = new GameObject("CreditsUI");
        root.transform.SetParent(canvas.transform, false);
        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        canvasGroup = root.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        GameObject textGo = new GameObject("CreditsText");
        textGo.transform.SetParent(root.transform, false);
        creditsRoot = textGo.AddComponent<RectTransform>();
        creditsRoot.anchorMin = new Vector2(0.5f, 0f);
        creditsRoot.anchorMax = new Vector2(0.5f, 0f);
        creditsRoot.pivot = new Vector2(0.5f, 0f);
        creditsRoot.sizeDelta = new Vector2(300f, 400f);
        creditsRoot.anchoredPosition = new Vector2(0f, -200f);

        creditsText = textGo.AddComponent<TextMeshProUGUI>();
        // Force the font to the global default to ensure it follows the new font
        creditsText.font = TMP_Settings.defaultFontAsset;
        creditsText.fontSize = 14f;
        creditsText.alignment = TextAlignmentOptions.Center;
        creditsText.color = new Color(1f, 1f, 1f, 0.9f);
        creditsText.text = creditsContent;
        creditsText.raycastTarget = false;
    }

    public static CreditsSequence CreateRuntimeUI()
    {
        GameObject root = new GameObject("CreditsSequence");
        CreditsSequence seq = root.AddComponent<CreditsSequence>();
        seq.EnsureUI();
        Object.DontDestroyOnLoad(root);
        return seq;
    }

    [ContextMenu("Play Credits")]
    private void DebugPlayCredits()
    {
        PlayCredits(EndingManager.EndingType.Acceptance);
    }
}
