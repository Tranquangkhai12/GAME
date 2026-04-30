using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Giao diện dừng thời gian thông báo Bùa Lợi / Lời Nguyền (Dead Cells Style)
/// </summary>
public class PotionPopupUI : MonoBehaviour
{
    private static PotionPopupUI instance;

    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    private System.Action onPopupClosed;

    public static void Show(string title, string description, Color color, System.Action onClose)
    {
        if (instance == null)
        {
            instance = CreateRuntimeUI();
        }
        instance.ShowPopup(title, description, color, onClose);
    }

    private void ShowPopup(string title, string description, Color color, System.Action onClose)
    {
        titleText.text = title;
        titleText.color = color;
        descriptionText.text = description;
        onPopupClosed = onClose;
        
        panel.SetActive(true);
        Time.timeScale = 0f; // Khựng game
    }

    private void ClosePopup()
    {
        if (panel != null && panel.activeSelf)
        {
            panel.SetActive(false);
            if (Time.timeScale == 0f) Time.timeScale = 1f; // Tiếp tục
            onPopupClosed?.Invoke();
        }
    }

    private void Update()
    {
        if (panel == null || !panel.activeSelf) return;
        
        // Nhấn chuột, phím trắng, ESC, hoặc Enter để tắt bảng
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePopup();
        }
    }

    private static PotionPopupUI CreateRuntimeUI()
    {
        // 1. Thử load Prefab từ thư mục Resources
        GameObject prefab = Resources.Load<GameObject>("PotionPopupUI");
        if (prefab != null)
        {
            GameObject go = Instantiate(prefab);
            DontDestroyOnLoad(go);
            return go.GetComponent<PotionPopupUI>();
        }

        // 2. Nếu không có Prefab (chưa bấm nút Generate), tạo UI cơ bản
        GameObject canvasGO = new GameObject("PotionPopup_Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGO.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasGO);

        GameObject panelGO = new GameObject("BackgroundPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);
        Image bg = panelGO.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;

        Button btn = panelGO.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        
        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI txtTitle = titleGO.AddComponent<TextMeshProUGUI>();
        txtTitle.fontStyle = FontStyles.Bold;
        txtTitle.alignment = TextAlignmentOptions.Center;
        txtTitle.fontSize = 60;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.6f); titleRect.anchorMax = new Vector2(0.9f, 0.8f);
        titleRect.offsetMin = Vector2.zero; titleRect.offsetMax = Vector2.zero;

        GameObject descGO = new GameObject("DescriptionText");
        descGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI txtDesc = descGO.AddComponent<TextMeshProUGUI>();
        txtDesc.alignment = TextAlignmentOptions.Center;
        txtDesc.fontSize = 35;
        txtDesc.color = Color.white;
        RectTransform descRect = descGO.GetComponent<RectTransform>();
        descRect.anchorMin = new Vector2(0.1f, 0.3f); descRect.anchorMax = new Vector2(0.9f, 0.5f);
        descRect.offsetMin = Vector2.zero; descRect.offsetMax = Vector2.zero;

        GameObject hintGO = new GameObject("HintText");
        hintGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI txtHint = hintGO.AddComponent<TextMeshProUGUI>();
        txtHint.text = "- Click to continue -";
        txtHint.fontStyle = FontStyles.Italic;
        txtHint.alignment = TextAlignmentOptions.Center;
        txtHint.fontSize = 24;
        txtHint.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        RectTransform hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.1f, 0.1f); hintRect.anchorMax = new Vector2(0.9f, 0.2f);
        hintRect.offsetMin = Vector2.zero; hintRect.offsetMax = Vector2.zero;

        PotionPopupUI ui = canvasGO.AddComponent<PotionPopupUI>();
        
        // Gán Reflection vì các biến panel, titleText đang bị private SerializeField
        ui.panel = panelGO;
        ui.titleText = txtTitle;
        ui.descriptionText = txtDesc;

        btn.onClick.AddListener(ui.ClosePopup);
        panelGO.SetActive(false);

        return ui;
    }
}
