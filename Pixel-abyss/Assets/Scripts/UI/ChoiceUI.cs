using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Binary choice UI for final decision (Accept/Rebel).
/// </summary>
public class ChoiceUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private TextMeshProUGUI option1Text;
    [SerializeField] private TextMeshProUGUI option2Text;
    [SerializeField] private Button option1Button;
    [SerializeField] private Button option2Button;

    [Header("Styling")]
    [SerializeField] private float fadeSpeed = 8f;
    [SerializeField] private bool pauseGameDuringChoice = true;

    [Header("Rebel Glitch")]
    [SerializeField] private bool glitchRebelButton = true;
    [SerializeField] private float glitchOffset = 2.5f;
    [SerializeField] private float glitchInterval = 0.05f;

    public System.Action OnOption1Selected;
    public System.Action OnOption2Selected;

    private bool isShowing = false;
    private float previousTimeScale = 1f;
    private Coroutine glitchRoutine;
    private Vector2 rebelOriginalPos = Vector2.zero;

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        EnsureButtonBindings();
    }

    public void ShowChoice(string question, string opt1, string opt2)
    {
        EnsureButtonBindings();

        if (questionText != null) questionText.text = question;
        if (option1Text != null) option1Text.text = opt1;
        if (option2Text != null) option2Text.text = opt2;

        if (pauseGameDuringChoice)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        if (glitchRebelButton)
        {
            if (glitchRoutine != null) StopCoroutine(glitchRoutine);
            glitchRoutine = StartCoroutine(GlitchRebelRoutine());
        }

        isShowing = true;
        StartCoroutine(FadeRoutine(1f));
    }

    public void HideChoice()
    {
        if (!isShowing) return;
        isShowing = false;
        StartCoroutine(FadeRoutine(0f));

        if (glitchRoutine != null)
        {
            StopCoroutine(glitchRoutine);
            glitchRoutine = null;
            ResetRebelGlitch();
        }
    }

    private void OnOption1Clicked()
    {
        HideChoice();
        OnOption1Selected?.Invoke();
    }

    private void OnOption2Clicked()
    {
        HideChoice();
        OnOption2Selected?.Invoke();
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        if (canvasGroup == null) yield break;

        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;

        while (Mathf.Abs(canvasGroup.alpha - targetAlpha) > 0.01f)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;

        if (targetAlpha <= 0f)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            if (pauseGameDuringChoice)
            {
                Time.timeScale = previousTimeScale;
            }
        }
    }

    private IEnumerator GlitchRebelRoutine()
    {
        RectTransform rt = option1Text != null ? option1Text.rectTransform : null;
        if (rt == null) yield break;

        rebelOriginalPos = rt.anchoredPosition;
        while (true)
        {
            rt.anchoredPosition = rebelOriginalPos + Random.insideUnitCircle * glitchOffset;
            yield return new WaitForSecondsRealtime(glitchInterval);
        }
    }

    private void ResetRebelGlitch()
    {
        if (option1Text == null) return;
        option1Text.rectTransform.anchoredPosition = rebelOriginalPos;
    }

    private void EnsureButtonBindings()
    {
        if (option1Button != null)
        {
            option1Button.onClick.RemoveListener(OnOption1Clicked);
            option1Button.onClick.AddListener(OnOption1Clicked);
        }
        if (option2Button != null)
        {
            option2Button.onClick.RemoveListener(OnOption2Clicked);
            option2Button.onClick.AddListener(OnOption2Clicked);
        }
    }

    void OnDestroy()
    {
        if (glitchRoutine != null)
        {
            StopCoroutine(glitchRoutine);
            glitchRoutine = null;
        }

        if (pauseGameDuringChoice && isShowing && Time.timeScale == 0f)
        {
            Time.timeScale = previousTimeScale;
        }
    }

    /// <summary>
    /// Creates runtime Choice UI using custom sprites.
    /// Background: "Choice Panel", Buttons: "rebel_acp" sprite sheet.
    /// </summary>
    public static ChoiceUI CreateRuntimeUI()
    {
        // ── Canvas ──
        GameObject canvasGo = new GameObject("ChoiceCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 7000;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // ── Load pixel font ──
        TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("PressStart2P-Regular SDF");

        // ── Dimmed overlay behind panel ──
        GameObject dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(canvasGo.transform, false);
        RectTransform dimRt = dimGo.AddComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        Image dimImg = dimGo.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.55f);
        dimImg.raycastTarget = true; // Block clicks behind

        // ── Panel root ──
        float panelW = 680f; // Expanded to fit wide pixel font
        float panelH = 300f;

        GameObject root = new GameObject("ChoiceUI");
        root.transform.SetParent(canvasGo.transform, false);
        RectTransform rootRt = root.AddComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0.5f);
        rootRt.anchorMax = new Vector2(0.5f, 0.5f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.sizeDelta = new Vector2(panelW, panelH);

        // Background image: "custom_slider_handle" (pixel art box)
        Image bg = root.AddComponent<Image>();
        bg.raycastTarget = false;
        Sprite choiceSprite = UIAssetLoader.LoadSprite("custom_slider_handle");
        if (choiceSprite != null)
        {
            bg.sprite = choiceSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
        }
        else
        {
            bg.color = new Color(0.12f, 0.08f, 0.2f, 0.95f);
        }

        // ── CanvasGroup for fade ──
        CanvasGroup cg = root.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        // ── Question text (upper area) ──
        GameObject qGo = new GameObject("Question");
        qGo.transform.SetParent(root.transform, false);
        RectTransform qRt = qGo.AddComponent<RectTransform>();
        qRt.anchorMin = new Vector2(0.08f, 0.5f);
        qRt.anchorMax = new Vector2(0.92f, 0.92f);
        qRt.offsetMin = Vector2.zero;
        qRt.offsetMax = Vector2.zero;

        TextMeshProUGUI qText = qGo.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) qText.font = pixelFont;
        qText.fontSize = 16f;
        qText.alignment = TextAlignmentOptions.Center;
        qText.color = Color.white;
        qText.text = "Accept the system\nor fight back?";
        qText.raycastTarget = false;
        qText.enableWordWrapping = true;

        // ── Load button sprites from "rebel_acp" ──
        // Strategy 1: Try as sliced sprite sheet (if set to Multiple in Unity)
        Sprite acceptSprite = null;
        Sprite rebelSprite = null;

        Sprite[] buttonSprites = UIAssetLoader.LoadSpriteSheet("rebel_acp");
        if (buttonSprites != null && buttonSprites.Length >= 2)
        {
            acceptSprite = buttonSprites[0];
            rebelSprite = buttonSprites[1];
        }

        // Strategy 2: Try loading individual sub-sprites by name
        if (acceptSprite == null)
        {
            acceptSprite = UIAssetLoader.LoadSprite("rebel_acp_0");
            rebelSprite = UIAssetLoader.LoadSprite("rebel_acp_1");
        }

        // Strategy 3: Use whole image as fallback (will show both buttons in one image)
        if (acceptSprite == null && rebelSprite == null)
        {
            Sprite fullSprite = UIAssetLoader.LoadSprite("rebel_acp");
            // If we got the full image, we'll just use fallback text buttons
            // (the image has both buttons, can't split at runtime easily)
            Debug.Log("[ChoiceUI] rebel_acp loaded as single sprite. Using text fallback for buttons. " +
                      "To use sprite buttons, set rebel_acp to 'Multiple' Sprite Mode in Inspector and slice it.");
        }

        // ── Accept button (left) ──
        float btnW = 180f;
        float btnH = 65f;
        float btnY = -45f;

        GameObject leftBtnGo = CreateChoiceButton(root.transform, "Accept", acceptSprite,
            new Vector2(-100f, btnY), new Vector2(btnW, btnH));
        Button leftBtn = leftBtnGo.GetComponent<Button>();
        TextMeshProUGUI leftText = leftBtnGo.GetComponentInChildren<TextMeshProUGUI>();

        // ── Rebel button (right) ──
        GameObject rightBtnGo = CreateChoiceButton(root.transform, "Rebel", rebelSprite,
            new Vector2(100f, btnY), new Vector2(btnW, btnH));
        Button rightBtn = rightBtnGo.GetComponent<Button>();
        TextMeshProUGUI rightText = rightBtnGo.GetComponentInChildren<TextMeshProUGUI>();

        // ── Wire up ChoiceUI component ──
        ChoiceUI ui = root.AddComponent<ChoiceUI>();
        ui.canvasGroup = cg;
        ui.questionText = qText;
        ui.option1Text = leftText;
        ui.option2Text = rightText;
        ui.option1Button = leftBtn;
        ui.option2Button = rightBtn;

        Object.DontDestroyOnLoad(canvasGo);
        return ui;
    }

    private static GameObject CreateChoiceButton(Transform parent, string text, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject btnGo = new GameObject(text + "Button");
        btnGo.transform.SetParent(parent, false);
        RectTransform btnRt = btnGo.AddComponent<RectTransform>();
        btnRt.sizeDelta = size;
        btnRt.anchoredPosition = pos;

        Image img = btnGo.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            // Resize to match sprite aspect ratio
            float aspect = sprite.rect.width / sprite.rect.height;
            btnRt.sizeDelta = new Vector2(size.y * aspect, size.y);
        }
        else
        {
            // Fallback: dark button with text
            img.color = new Color(0.15f, 0.15f, 0.25f, 0.9f);

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 18f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = text;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }

        Button btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = img;

        // Hover/press color tint
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        btn.colors = colors;

        return btnGo;
    }

    [ContextMenu("Show Final Choice")]
    private void DebugShow()
    {
        ShowChoice("The final choice. What do you want?", "Accept", "Rebel");
    }
}
