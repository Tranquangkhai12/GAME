using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fake crash sequence for Ending 2 (Rebellion).
/// Hides all HUD, shows fullscreen crash message, then credits-style ending.
/// </summary>
public class FakeCrash : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image blackFade;
    [SerializeField] private TextMeshProUGUI crashText;
    [SerializeField] private TextMeshProUGUI finalText;
    [SerializeField] private RectTransform creditsRoot;
    [SerializeField] private TextMeshProUGUI creditsText;
    [SerializeField] private Image backgroundImage;

    [Header("Timing")]
    [SerializeField] private float fadeDuration = 1.2f;
    [SerializeField] private float crashHoldSeconds = 5f;
    [SerializeField] private float finalHoldSeconds = 3f;
    [SerializeField] private float creditsScrollDuration = 12f;

    [Header("Credits")]
    [TextArea(6, 12)]
    [SerializeField] private string creditsContent =
        "Pixel Abyss\n" +
        "A game about control and memory\n\n" +
        "Created by The Creator\n" +
        "Story, code, and design\n\n" +
        "Thank you for playing.";

    [Header("Crash Message")]
    [TextArea(4, 8)]
    [SerializeField] private string fakeCrashMessage =
        "UnityPlayer.dll caused an Access Violation (0xc0000005)\n\n" +
        "in module UnityPlayer.dll at 0033:00000000\n\n" +
        "ERROR: Crash in native code.\n\n" +
        "Press any key to continue . . .";

    private bool isRunning = false;
    private string postCrashScene = "";

    /// <summary>
    /// Set scene to load after crash sequence ends.
    /// </summary>
    public void SetPostCrashScene(string sceneName)
    {
        postCrashScene = sceneName;
    }

    [ContextMenu("Test Crash")]
    private void TestCrash()
    {
        TriggerCrash();
    }

    [ContextMenu("Build UI")]
    private void BuildUI()
    {
        EnsureUI();
    }

    public void TriggerCrash()
    {
        if (isRunning) return;
        StartCoroutine(CrashRoutine());
    }

    /// <summary>
    /// Hide all game HUD (health bar, skills, minimap, etc.)
    /// </summary>
    private void HideAllHUD()
    {
        // Find and hide all Canvas objects that aren't ours
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c.gameObject == gameObject) continue;
            if (c.transform.IsChildOf(transform)) continue;
            // Don't hide the SceneTransitionEffect
            if (c.GetComponent<SceneTransitionEffect>() != null) continue;

            // Gracefully hide DialogueUI without breaking its root Canvas
            if (c.GetComponentInChildren<DialogueUI>(true) != null)
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
                    DialogueManager.Instance.DialogueUI.HideInstant();
                continue;
            }

            // Hide by setting sorting order very low or disabling
            CanvasGroup cg = c.GetComponent<CanvasGroup>();
            if (cg == null) cg = c.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
    }

    private IEnumerator CrashRoutine()
    {
        isRunning = true;
        EnsureUI();

        AchievementSystem.Unlock("rebellion");

        // Hide all game HUD elements
        HideAllHUD();

        // Prepare UI
        if (blackFade != null) blackFade.color = new Color(0f, 0f, 0f, 1f);
        if (blackFade != null) blackFade.gameObject.SetActive(true);
        if (crashText != null) crashText.text = "";
        if (finalText != null) { finalText.text = ""; finalText.alpha = 0f; }
        if (creditsRoot != null) creditsRoot.anchoredPosition = new Vector2(0f, -400f);
        if (creditsText != null) creditsText.text = "";

        // INSTANT black — like a real crash, no fade
        if (rootGroup != null)
        {
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = true;
        }

        // Show fake crash message (typewriter style)
        if (crashText != null)
        {
            crashText.text = fakeCrashMessage;
        }
        yield return new WaitForSecondsRealtime(crashHoldSeconds);

        // Show final defiant line with fade-in
        if (finalText != null)
        {
            finalText.text = "I choose MY ending.";
            float fadeT = 0f;
            while (fadeT < 0.8f)
            {
                fadeT += Time.unscaledDeltaTime;
                finalText.alpha = Mathf.Clamp01(fadeT / 0.8f);
                yield return null;
            }
            finalText.alpha = 1f;
        }
        yield return new WaitForSecondsRealtime(finalHoldSeconds);

        // Fade out crash text and "I choose MY ending" BEFORE credits
        float fadeOutT = 0f;
        float fadeOutDur = 1f;
        while (fadeOutT < fadeOutDur)
        {
            fadeOutT += Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01(fadeOutT / fadeOutDur);
            if (crashText != null) crashText.alpha = alpha;
            if (finalText != null) finalText.alpha = alpha;
            yield return null;
        }
        if (crashText != null) { crashText.text = ""; crashText.alpha = 1f; }
        if (finalText != null) { finalText.text = ""; finalText.alpha = 1f; }

        // Fade away the black overlay to reveal the Credits background behind it FASTER
        if (blackFade != null)
        {
            float crossT = 0f;
            float crossDur = 0.3f; // Faster reveal for credits
            while (crossT < crossDur)
            {
                crossT += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(crossT / crossDur);
                blackFade.color = new Color(0f, 0f, 0f, 1f - progress);
                yield return null;
            }
            blackFade.gameObject.SetActive(false); // Fully hidden
        }

        // Show credits scroll
        if (creditsText != null) creditsText.text = creditsContent;

        float screenHeight = 720f;
        float textHeight = creditsText != null ? Mathf.Max(creditsText.preferredHeight, 300f) : 400f;
        if (creditsRoot != null) creditsRoot.sizeDelta = new Vector2(creditsRoot.sizeDelta.x, textHeight);

        float startY = -textHeight - 100f;
        float endY = screenHeight + 100f;

        if (creditsRoot != null) creditsRoot.anchoredPosition = new Vector2(0f, startY);

        float scrollTime = 0f;
        // CUT THE SCROLL HALFWAY
        float glitchInterruptTime = creditsScrollDuration * 0.4f; 
        
        while (scrollTime < glitchInterruptTime)
        {
            scrollTime += Time.unscaledDeltaTime;
            // Keeps the same scrolling speed, but stops early
            float lerp = Mathf.Clamp01(scrollTime / creditsScrollDuration);
            if (creditsRoot != null)
                creditsRoot.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, endY, lerp));
            yield return null;
        }

        // ── GLITCH FLICKER: rapid black/white/cyan/red flashing ──
        if (creditsText != null) creditsText.text = "";
        if (blackFade != null) blackFade.gameObject.SetActive(true);

        Color[] glitchColors = {
            Color.black,
            Color.white,
            new Color(0f, 0.9f, 1f, 1f),   // Cyan
            Color.black,
            new Color(1f, 0.1f, 0.1f, 1f), // Red
            Color.white,
            Color.black,
            new Color(0f, 0.9f, 1f, 1f),
            Color.black,
            new Color(1f, 0.1f, 0.1f, 1f),
            Color.white,
            Color.black,
            new Color(0f, 0.9f, 1f, 1f),
            Color.black,
            Color.white,
            Color.black,
        };

        foreach (Color c in glitchColors)
        {
            if (blackFade != null) blackFade.color = c;
            yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.12f));
        }

        // ── BLUE SCREEN OF DEATH ──
        if (blackFade != null) blackFade.color = Color.white; // Flash white first
        yield return new WaitForSecondsRealtime(0.1f);

        Sprite bsodSprite = UIAssetLoader.LoadSprite("blue-screen-of-5120x2884-11393");
        if (bsodSprite != null && backgroundImage != null)
        {
            backgroundImage.sprite = bsodSprite;
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.preserveAspect = false;
            backgroundImage.color = Color.white;
            if (blackFade != null) blackFade.gameObject.SetActive(false); // Show BSOD
        }
        else
        {
            // Fallback: solid blue
            if (blackFade != null) blackFade.color = new Color(0f, 0.47f, 0.84f, 1f);
        }

        yield return new WaitForSecondsRealtime(3f);

        isRunning = false;

        // Load Developer Room
        if (!string.IsNullOrEmpty(postCrashScene))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(postCrashScene);
        }
    }

    public void EnsureUI()
    {
        if (rootGroup != null) return;

        // Load font PressStart2P
        TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("PressStart2P-Regular SDF");

        // Create standalone canvas (NOT nested) to guarantee fullscreen
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9500; // Above all HUD but below fade
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
        }

        // Root panel (fullscreen)
        GameObject root = new GameObject("FakeCrashUI");
        root.transform.SetParent(canvas.transform, false);
        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        rootGroup = root.AddComponent<CanvasGroup>();
        rootGroup.alpha = 0f;
        rootGroup.blocksRaycasts = true;  // Block all input behind
        rootGroup.interactable = false;

        // Background image (Credits Scroll Background — loaded NOW, hidden behind black overlay)
        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(root.transform, false);
        RectTransform bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        backgroundImage = bgGo.AddComponent<Image>();
        backgroundImage.raycastTarget = false;

        Sprite bgSprite = UIAssetLoader.LoadSprite("Credits Scroll Background");
        if (bgSprite != null)
        {
            backgroundImage.sprite = bgSprite;
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.preserveAspect = false;
            backgroundImage.color = Color.white;
        }
        else
        {
            backgroundImage.color = new Color(0.06f, 0.04f, 0.12f, 1f); // Dark fallback
        }

        // Black overlay ON TOP of background (hides it during crash phase, fades to reveal credits bg)
        GameObject blackGo = new GameObject("Black");
        blackGo.transform.SetParent(root.transform, false);
        RectTransform blackRt = blackGo.AddComponent<RectTransform>();
        blackRt.anchorMin = Vector2.zero;
        blackRt.anchorMax = Vector2.one;
        blackRt.offsetMin = Vector2.zero;
        blackRt.offsetMax = Vector2.zero;
        blackFade = blackGo.AddComponent<Image>();
        blackFade.color = Color.black; // Fully opaque — covers background
        blackFade.raycastTarget = false;

        // Crash text (center of screen)
        GameObject crashGo = new GameObject("CrashText");
        crashGo.transform.SetParent(root.transform, false);
        RectTransform crashRt = crashGo.AddComponent<RectTransform>();
        crashRt.anchorMin = new Vector2(0.5f, 0.5f);
        crashRt.anchorMax = new Vector2(0.5f, 0.5f);
        crashRt.pivot = new Vector2(0.5f, 0.5f);
        crashRt.sizeDelta = new Vector2(700f, 250f);
        crashRt.anchoredPosition = new Vector2(0f, 20f);

        crashText = crashGo.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) crashText.font = pixelFont;
        crashText.fontSize = 10f;
        crashText.alignment = TextAlignmentOptions.Center;
        crashText.color = Color.white;
        crashText.text = "";
        crashText.raycastTarget = false;

        // Final defiant text
        GameObject finalGo = new GameObject("FinalText");
        finalGo.transform.SetParent(root.transform, false);
        RectTransform finalRt = finalGo.AddComponent<RectTransform>();
        finalRt.anchorMin = new Vector2(0.5f, 0.5f);
        finalRt.anchorMax = new Vector2(0.5f, 0.5f);
        finalRt.pivot = new Vector2(0.5f, 0.5f);
        finalRt.sizeDelta = new Vector2(500f, 50f);
        finalRt.anchoredPosition = new Vector2(0f, -80f);

        finalText = finalGo.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) finalText.font = pixelFont;
        finalText.fontSize = 14f;
        finalText.alignment = TextAlignmentOptions.Center;
        finalText.color = new Color(1f, 0.4f, 0.4f, 1f); // Red tint
        finalText.text = "";
        finalText.raycastTarget = false;

        // Credits container (scroll from bottom to top)
        GameObject creditsGo = new GameObject("Credits");
        creditsGo.transform.SetParent(root.transform, false);
        creditsRoot = creditsGo.AddComponent<RectTransform>();
        creditsRoot.anchorMin = new Vector2(0.5f, 0f);
        creditsRoot.anchorMax = new Vector2(0.5f, 0f);
        creditsRoot.pivot = new Vector2(0.5f, 0f);
        creditsRoot.sizeDelta = new Vector2(500f, 400f);
        creditsRoot.anchoredPosition = new Vector2(0f, -400f);

        creditsText = creditsGo.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) creditsText.font = pixelFont;
        creditsText.fontSize = 12f;
        creditsText.alignment = TextAlignmentOptions.Center;
        creditsText.color = new Color(1f, 1f, 1f, 0.9f);
        creditsText.text = "";
        creditsText.raycastTarget = false;
    }
}
