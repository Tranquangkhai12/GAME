using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple toast notification UI for achievements.
/// Can auto-create itself at runtime.
/// </summary>
public class AchievementToastUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform root;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Timing")]
    [SerializeField] private float fadeSpeed = 10f;
    [SerializeField] private float slideSpeed = 16f;
    [SerializeField] private float holdSeconds = 2.4f;

    [Header("Layout")]
    [SerializeField] private Vector2 shownOffset = new Vector2(-16f, -16f);
    [SerializeField] private Vector2 hiddenOffset = new Vector2(320f, -16f);

    private readonly Queue<ToastData> queue = new Queue<ToastData>();
    private bool isShowing = false;

    private struct ToastData
    {
        public string title;
        public string description;
        public float duration;
    }

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (root == null) root = GetComponent<RectTransform>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }

    void Update()
    {
        if (!isShowing && queue.Count > 0)
        {
            StartCoroutine(ShowRoutine(queue.Dequeue()));
        }
    }

    /// <summary>
    /// Enqueue a toast notification.
    /// </summary>
    public void ShowToast(string title, string description, float duration = -1f)
    {
        if (string.IsNullOrEmpty(title)) return;
        if (duration <= 0f) duration = holdSeconds;

        AudioManager.PlaySFX("achievement");

        queue.Enqueue(new ToastData
        {
            title = title,
            description = description,
            duration = duration
        });
    }

    private IEnumerator ShowRoutine(ToastData toast)
    {
        isShowing = true;

        if (titleText != null) titleText.text = toast.title;
        if (descriptionText != null) descriptionText.text = toast.description;

        Vector2 current = hiddenOffset;
        if (root != null) root.anchoredPosition = hiddenOffset;
        if (canvasGroup != null) canvasGroup.alpha = 0f;

        // Fade + slide in
        while (canvasGroup != null && canvasGroup.alpha < 0.99f)
        {
            float dt = Time.unscaledDeltaTime;
            if (canvasGroup != null) canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * dt);
            if (root != null)
            {
                current = Vector2.Lerp(current, shownOffset, slideSpeed * dt);
                root.anchoredPosition = current;
            }
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (root != null) root.anchoredPosition = shownOffset;

        float endHold = Time.unscaledTime + toast.duration;
        while (Time.unscaledTime < endHold)
        {
            yield return null;
        }

        // Fade + slide out
        while (canvasGroup != null && canvasGroup.alpha > 0.01f)
        {
            float dt = Time.unscaledDeltaTime;
            if (canvasGroup != null) canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeSpeed * dt);
            if (root != null)
            {
                current = Vector2.Lerp(current, hiddenOffset, slideSpeed * dt);
                root.anchoredPosition = current;
            }
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (root != null) root.anchoredPosition = hiddenOffset;

        isShowing = false;
    }

    /// <summary>
    /// Create a runtime toast UI canvas.
    /// </summary>
    public static AchievementToastUI CreateRuntimeUI()
    {
        GameObject canvasGo = new GameObject("AchievementCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 6000;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 1f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject rootGo = new GameObject("AchievementToast");
        rootGo.transform.SetParent(canvasGo.transform, false);
        RectTransform rootRt = rootGo.AddComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(1f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(1f, 1f);
        rootRt.anchoredPosition = new Vector2(320f, -16f);
        rootRt.sizeDelta = new Vector2(240f, 64f);

        Image bg = rootGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.7f);
        bg.raycastTarget = false;

        CanvasGroup cg = rootGo.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        GameObject titleGo = new GameObject("Title");
        titleGo.transform.SetParent(rootGo.transform, false);
        RectTransform titleRt = titleGo.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.5f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(10f, -2f);
        titleRt.offsetMax = new Vector2(-10f, -6f);

        TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.fontSize = 16f;
        titleTmp.alignment = TextAlignmentOptions.TopLeft;
        titleTmp.text = "Achievement Unlocked";
        titleTmp.color = new Color(1f, 0.9f, 0.6f, 1f);
        titleTmp.raycastTarget = false;

        GameObject descGo = new GameObject("Description");
        descGo.transform.SetParent(rootGo.transform, false);
        RectTransform descRt = descGo.AddComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0f, 0f);
        descRt.anchorMax = new Vector2(1f, 0.5f);
        descRt.offsetMin = new Vector2(10f, 6f);
        descRt.offsetMax = new Vector2(-10f, 2f);

        TextMeshProUGUI descTmp = descGo.AddComponent<TextMeshProUGUI>();
        descTmp.fontSize = 12f;
        descTmp.alignment = TextAlignmentOptions.BottomLeft;
        descTmp.text = "Description";
        descTmp.color = new Color(1f, 1f, 1f, 0.9f);
        descTmp.raycastTarget = false;

        AchievementToastUI ui = rootGo.AddComponent<AchievementToastUI>();
        ui.canvasGroup = cg;
        ui.root = rootRt;
        ui.titleText = titleTmp;
        ui.descriptionText = descTmp;
        ui.shownOffset = new Vector2(-16f, -16f);
        ui.hiddenOffset = new Vector2(320f, -16f);

        Object.DontDestroyOnLoad(canvasGo);
        return ui;
    }
}
