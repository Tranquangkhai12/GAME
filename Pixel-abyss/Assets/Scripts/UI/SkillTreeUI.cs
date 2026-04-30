using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Màn hình Cây Kỹ Năng runtime. Tự dựng Canvas hoàn chỉnh khi khởi động.
/// Bấm Tab để mở/đóng. Mỗi 2 level nhận 1 SP. Bấm vào ô Hex để nâng cấp.
/// 4 hàng (Sát Thương, Máu, Tốc Độ, Phòng Thủ), mỗi hàng 7 bậc.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    public static SkillTreeUI Instance { get; private set; }

    // ============================================================
    // CONFIG
    // ============================================================
    private const int TIERS_PER_ROW = 7;
    private const float NODE_SIZE = 64f;
    private const float NODE_SPACING = 12f;
    private const float ROW_SPACING = 16f;

    // Skill row definitions: id prefix, display name, description per tier
    private static readonly string[] ROW_IDS = { "dmg", "hp", "spd", "def" };
    private static readonly string[] ROW_NAMES = { "Sát Thương", "Máu Tối Đa", "Tốc Độ", "Phòng Thủ" };
    private static readonly string[] ROW_ICONS = { "⚔", "♥", "⚡", "🛡" };
    private static readonly Color[] ROW_COLORS =
    {
        new Color(0.90f, 0.30f, 0.30f), // Đỏ - Sát thương
        new Color(0.30f, 0.90f, 0.45f), // Xanh lá - Máu
        new Color(0.30f, 0.70f, 0.95f), // Xanh dương - Tốc độ
        new Color(0.85f, 0.75f, 0.25f), // Vàng - Phòng thủ
    };

    // Skill bonuses per tier
    private static readonly int[] DMG_BONUS = { 5, 5, 8, 8, 10, 12, 15 };
    private static readonly int[] HP_BONUS  = { 10, 15, 15, 20, 25, 25, 30 };
    private static readonly float[] SPD_BONUS = { 0.5f, 0.5f, 0.8f, 0.8f, 1f, 1f, 1.5f };
    private static readonly int[] DEF_BONUS = { 2, 3, 3, 4, 5, 5, 7 };

    // ============================================================
    // RUNTIME REFS
    // ============================================================
    private GameObject screenRoot;
    private Canvas canvas;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI spText;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI expText;
    private Image expBarFill;
    private Button closeButton;

    private List<SkillNodeButton> allNodes = new List<SkillNodeButton>();
    private PlayerController player;
    private bool isOpen = false;

    // ============================================================
    // BOOTSTRAP
    // ============================================================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        // Chỉ tạo trong scene Gameplay
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!SceneIds.IsGameplayScene(sceneName)) return;

        GameObject go = new GameObject("SkillTreeUI");
        go.AddComponent<SkillTreeUI>();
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
        screenRoot.SetActive(false);
        player = FindAnyObjectByType<PlayerController>();
    }

    void Update()
    {
        // Tab để mở/đóng
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleScreen();
        }

        if (isOpen)
        {
            RefreshStats();
        }
    }

    // ============================================================
    // PUBLIC API
    // ============================================================
    public void ToggleScreen()
    {
        isOpen = !isOpen;
        screenRoot.SetActive(isOpen);

        if (isOpen)
        {
            Time.timeScale = 0f; // Dừng game khi mở
            player = FindAnyObjectByType<PlayerController>();
            RefreshAll();
        }
        else
        {
            Time.timeScale = 1f; // Tiếp tục game khi đóng
        }
    }

    public void CloseScreen()
    {
        if (!isOpen) return;
        isOpen = false;
        screenRoot.SetActive(false);
        Time.timeScale = 1f;
    }

    // ============================================================
    // UI BUILDER
    // ============================================================
    private void BuildUI()
    {
        // Canvas
        screenRoot = new GameObject("SkillTreeScreen");
        screenRoot.transform.SetParent(transform, false);
        canvas = screenRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = screenRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        screenRoot.AddComponent<GraphicRaycaster>();

        // EventSystem
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ── BACKGROUND (tối mờ) ──
        Image bg = CreateImage(screenRoot.transform, "BG", new Color(0.02f, 0.04f, 0.08f, 0.92f));
        Stretch(bg.rectTransform);

        // ── MAIN PANEL ──
        Image panel = CreateImage(screenRoot.transform, "Panel", new Color(0.06f, 0.10f, 0.16f, 0.96f));
        RectTransform panelRT = panel.rectTransform;
        panelRT.anchorMin = new Vector2(0.5f, 0.5f);
        panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.pivot = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(820f, 560f);

        // Border glow
        Outline panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0f, 0.85f, 0.95f, 0.35f);
        panelOutline.effectDistance = new Vector2(2, -2);

        // ── TITLE ──
        titleText = CreateTMP(panelRT, "Title", "CÂY KỸ NĂNG", 28, TextAlignmentOptions.Center, Color.white);
        titleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        titleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
        titleText.rectTransform.anchoredPosition = new Vector2(0, -12f);
        titleText.rectTransform.sizeDelta = new Vector2(400, 40);
        titleText.fontStyle = FontStyles.Bold;

        // ── STATS BAR (top-right) ──
        float statsY = -15f;
        levelText = CreateTMP(panelRT, "LevelText", "", 20, TextAlignmentOptions.Right, new Color(0.7f, 0.9f, 1f));
        SetAnchored(levelText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-15f, statsY), new Vector2(200, 30));

        spText = CreateTMP(panelRT, "SPText", "", 20, TextAlignmentOptions.Right, new Color(0f, 0.95f, 0.85f));
        SetAnchored(spText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-15f, statsY - 28f), new Vector2(200, 30));

        // ── EXP BAR ──
        // Background bar
        Image expBg = CreateImage(panelRT, "ExpBG", new Color(0.12f, 0.15f, 0.22f, 1f));
        SetAnchored(expBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -55f), new Vector2(16f, 380f));

        // Fill bar
        expBarFill = CreateImage(expBg.rectTransform, "ExpFill", new Color(0f, 0.85f, 0.95f, 1f));
        expBarFill.rectTransform.anchorMin = new Vector2(0, 0);
        expBarFill.rectTransform.anchorMax = new Vector2(1, 0);
        expBarFill.rectTransform.pivot = new Vector2(0.5f, 0);
        expBarFill.rectTransform.offsetMin = Vector2.zero;
        expBarFill.rectTransform.offsetMax = Vector2.zero;
        expBarFill.rectTransform.sizeDelta = new Vector2(0, 380f);

        // EXP text (vertical aside the bar)
        expText = CreateTMP(panelRT, "ExpText", "", 14, TextAlignmentOptions.Left, new Color(0.6f, 0.8f, 0.9f));
        SetAnchored(expText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -55f), new Vector2(100, 30));

        // ── SKILL NODES GRID ──
        float gridStartX = 80f;
        float gridStartY = -100f;

        for (int row = 0; row < 4; row++)
        {
            float rowBaseY = gridStartY - row * (NODE_SIZE + ROW_SPACING);

            // Row label
            TextMeshProUGUI rowLabel = CreateTMP(panelRT, $"RowLabel{row}", ROW_NAMES[row], 14, TextAlignmentOptions.Left, ROW_COLORS[row]);
            SetAnchored(rowLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(gridStartX, rowBaseY + 14f), new Vector2(120, 20));

            // Connecting line behind the nodes
            Image line = CreateImage(panelRT, $"Line{row}", new Color(ROW_COLORS[row].r, ROW_COLORS[row].g, ROW_COLORS[row].b, 0.2f));
            float lineWidth = (TIERS_PER_ROW - 1) * (NODE_SIZE + NODE_SPACING);
            SetAnchored(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(gridStartX + NODE_SIZE * 0.5f, rowBaseY - NODE_SIZE * 0.5f + 1.5f), new Vector2(lineWidth, 3f));

            for (int tier = 0; tier < TIERS_PER_ROW; tier++)
            {
                float nodeX = gridStartX + tier * (NODE_SIZE + NODE_SPACING);
                float nodeY = rowBaseY;

                string skillId = $"{ROW_IDS[row]}_{tier + 1}";
                string tooltip = GetSkillTooltip(row, tier);

                SkillNodeButton node = CreateSkillNode(panelRT, skillId, ROW_ICONS[row], ROW_COLORS[row],
                    new Vector2(nodeX, nodeY), tooltip, tier + 1);
                allNodes.Add(node);
            }
        }

        // ── CLOSE BUTTON ──
        closeButton = CreateButtonObj(panelRT, "Đóng [Tab]", new Vector2(0f, 20f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(180, 40), CloseScreen);

        RefreshAll();
    }

    // ============================================================
    // SKILL NODE
    // ============================================================
    private SkillNodeButton CreateSkillNode(RectTransform parent, string skillId, string icon, Color color, Vector2 pos, string tooltip, int tierNum)
    {
        // Container
        GameObject go = new GameObject(skillId);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        SetAnchored(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(NODE_SIZE, NODE_SIZE));

        // Hex background
        Image bgImg = go.AddComponent<Image>();
        bgImg.color = new Color(0.10f, 0.14f, 0.20f, 0.95f);

        // Outline
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(color.r, color.g, color.b, 0.4f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Button
        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.10f, 0.14f, 0.20f, 0.95f);
        cb.highlightedColor = new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, 1f);
        cb.pressedColor = new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, 1f);
        cb.selectedColor = cb.highlightedColor;
        cb.disabledColor = new Color(0.06f, 0.08f, 0.12f, 0.7f);
        btn.colors = cb;
        btn.targetGraphic = bgImg;

        // Icon text
        TextMeshProUGUI iconTMP = CreateTMP(rt, "Icon", icon, 26, TextAlignmentOptions.Center, new Color(0.5f, 0.55f, 0.65f));
        Stretch(iconTMP.rectTransform);

        // Tier number (bottom-right)
        TextMeshProUGUI tierTMP = CreateTMP(rt, "Tier", tierNum.ToString(), 12, TextAlignmentOptions.BottomRight, new Color(0.4f, 0.45f, 0.5f));
        tierTMP.rectTransform.anchorMin = Vector2.zero;
        tierTMP.rectTransform.anchorMax = Vector2.one;
        tierTMP.rectTransform.offsetMin = new Vector2(2, 2);
        tierTMP.rectTransform.offsetMax = new Vector2(-4, -2);

        SkillNodeButton node = new SkillNodeButton
        {
            skillId = skillId,
            button = btn,
            background = bgImg,
            iconText = iconTMP,
            tierText = tierTMP,
            rowColor = color,
            outline = outline,
            tooltip = tooltip
        };

        btn.onClick.AddListener(() => OnNodeClicked(node));

        return node;
    }

    // ============================================================
    // NODE CLICK
    // ============================================================
    private void OnNodeClicked(SkillNodeButton node)
    {
        // Kiểm tra đã mở khoá chưa
        if (GameDataManager.unlockedSkills.Contains(node.skillId))
        {
            return; // Đã nâng rồi
        }

        // Kiểm tra tier trước phải đã mở khoá (trừ tier 1)
        string prerequisite = GetPrerequisiteId(node.skillId);
        if (prerequisite != null && !GameDataManager.unlockedSkills.Contains(prerequisite))
        {
            Debug.Log($"Cần mở khoá '{prerequisite}' trước!");
            return;
        }

        // Kiểm tra SP
        if (GameDataManager.skillPoints < 1)
        {
            Debug.Log("Không đủ điểm kỹ năng!");
            return;
        }

        // Mở khoá!
        GameDataManager.UnlockSkill(node.skillId, 1);
        AudioManager.PlaySFX("levelup");

        // Áp dụng lên Player
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player != null) player.ApplySkills();

        RefreshAll();
    }

    private string GetPrerequisiteId(string skillId)
    {
        // Parse: "dmg_3" -> prerequisite is "dmg_2"
        string[] parts = skillId.Split('_');
        if (parts.Length != 2) return null;
        if (int.TryParse(parts[1], out int tier))
        {
            if (tier <= 1) return null; // Tier 1 không cần
            return $"{parts[0]}_{tier - 1}";
        }
        return null;
    }

    // ============================================================
    // REFRESH
    // ============================================================
    private void RefreshAll()
    {
        RefreshStats();
        RefreshNodes();
    }

    private void RefreshStats()
    {
        if (levelText != null) levelText.text = $"Level: {GameDataManager.currentLevel}";
        if (spText != null) spText.text = $"Điểm kỹ năng: {GameDataManager.skillPoints}";

        if (expText != null)
        {
            int needed = 100 * GameDataManager.currentLevel;
            expText.text = $"{GameDataManager.currentEXP}/{needed}";
        }

        if (expBarFill != null)
        {
            int needed = 100 * GameDataManager.currentLevel;
            float pct = needed > 0 ? (float)GameDataManager.currentEXP / needed : 0f;
            expBarFill.rectTransform.sizeDelta = new Vector2(0, 380f * Mathf.Clamp01(pct));
        }
    }

    private void RefreshNodes()
    {
        foreach (var node in allNodes)
        {
            bool isUnlocked = GameDataManager.unlockedSkills.Contains(node.skillId);
            string prereq = GetPrerequisiteId(node.skillId);
            bool prereqMet = prereq == null || GameDataManager.unlockedSkills.Contains(prereq);
            bool canAfford = GameDataManager.skillPoints >= 1;
            bool canBuy = !isUnlocked && prereqMet && canAfford;

            if (isUnlocked)
            {
                // Đã nâng cấp: sáng
                node.background.color = new Color(node.rowColor.r * 0.7f, node.rowColor.g * 0.7f, node.rowColor.b * 0.7f, 1f);
                node.iconText.color = Color.white;
                node.outline.effectColor = new Color(node.rowColor.r, node.rowColor.g, node.rowColor.b, 0.9f);
                node.button.interactable = false;
            }
            else if (canBuy)
            {
                // Có thể mua: nhấp nháy nhẹ
                node.background.color = new Color(0.12f, 0.18f, 0.26f, 0.95f);
                node.iconText.color = new Color(node.rowColor.r, node.rowColor.g, node.rowColor.b, 0.85f);
                node.outline.effectColor = new Color(node.rowColor.r, node.rowColor.g, node.rowColor.b, 0.6f);
                node.button.interactable = true;
            }
            else
            {
                // Khóa: tối
                node.background.color = new Color(0.07f, 0.09f, 0.14f, 0.8f);
                node.iconText.color = new Color(0.3f, 0.35f, 0.4f, 0.5f);
                node.outline.effectColor = new Color(0.2f, 0.25f, 0.3f, 0.3f);
                node.button.interactable = false;
            }
        }
    }

    // ============================================================
    // TOOLTIP
    // ============================================================
    private string GetSkillTooltip(int row, int tier)
    {
        switch (row)
        {
            case 0: return $"Sát thương +{DMG_BONUS[tier]}";
            case 1: return $"Máu tối đa +{HP_BONUS[tier]}";
            case 2: return $"Tốc độ +{SPD_BONUS[tier]:F1}";
            case 3: return $"Phòng thủ +{DEF_BONUS[tier]}";
            default: return "";
        }
    }

    // ============================================================
    // UI HELPERS
    // ============================================================
    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CreateTMP(Transform parent, string name, string text, float fontSize, TextAlignmentOptions alignment, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private Button CreateButtonObj(RectTransform parent, string label, Vector2 pos,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        Image btnBg = CreateImage(parent, label.Replace(" ", ""), new Color(0.15f, 0.20f, 0.30f, 1f));
        SetAnchored(btnBg.rectTransform, anchorMin, anchorMax, pivot, pos, size);

        Outline btnOutline = btnBg.gameObject.AddComponent<Outline>();
        btnOutline.effectColor = new Color(0f, 0.85f, 0.95f, 0.4f);
        btnOutline.effectDistance = new Vector2(1, -1);

        Button btn = btnBg.gameObject.AddComponent<Button>();
        btn.targetGraphic = btnBg;
        btn.onClick.AddListener(onClick);

        TextMeshProUGUI btnText = CreateTMP(btnBg.rectTransform, "Label", label, 18, TextAlignmentOptions.Center, Color.white);
        Stretch(btnText.rectTransform);

        return btn;
    }

    // ============================================================
    // DATA CLASS
    // ============================================================
    private class SkillNodeButton
    {
        public string skillId;
        public Button button;
        public Image background;
        public TextMeshProUGUI iconText;
        public TextMeshProUGUI tierText;
        public Color rowColor;
        public Outline outline;
        public string tooltip;
    }
}
