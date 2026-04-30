using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    // ────────────────────────────────────────────────────────────────
    //  Supported resolutions (descending)
    // ────────────────────────────────────────────────────────────────
    private static readonly Vector2Int[] SupportedResolutions =
    {
        new Vector2Int(2560, 1440),
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
        new Vector2Int(1024, 768),
        new Vector2Int(800, 600)
    };

    private static readonly string[] ResolutionLabels =
    {
        "2560 x 1440",
        "1920 x 1080",
        "1600 x 900",
        "1280 x 720",
        "1024 x 768",
        "800 x 600"
    };

    private static readonly string[] QualityLabels =
    {
        "Low",
        "Medium",
        "High",
        "Ultra"
    };

    // ────────────────────────────────────────────────────────────────
    //  UI References
    // ────────────────────────────────────────────────────────────────
    [Header("UI References")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle vsyncToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Button closeButton;


    // Volume percentage labels
    private TextMeshProUGUI masterVolLabel;
    private TextMeshProUGUI sfxVolLabel;
    private TextMeshProUGUI musicVolLabel;

    // ────────────────────────────────────────────────────────────────
    //  PlayerPrefs keys
    // ────────────────────────────────────────────────────────────────
    private const string KEY_MASTER_VOL = "PA_MASTER_VOLUME";
    private const string KEY_SFX_VOL    = "PA_SFX_VOLUME";
    private const string KEY_MUSIC_VOL  = "PA_MUSIC_VOLUME";
    private const string KEY_FULLSCREEN = "PA_FULLSCREEN";
    private const string KEY_VSYNC      = "PA_VSYNC";
    private const string KEY_RESOLUTION = "PA_RESOLUTION";
    private const string KEY_QUALITY    = "PA_QUALITY";

    private bool closeReturnsToMainMenu;

    // ────────────────────────────────────────────────────────────────
    //  Bootstrap for dedicated Settings scene
    // ────────────────────────────────────────────────────────────────
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapDedicatedSettingsScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != SceneIds.Settings) return;

        EnsureEventSystemExists();

        SettingsUI settingsUI = FindAnyObjectByType<SettingsUI>();
        if (settingsUI == null)
        {
            settingsUI = CreateRuntimeUI();
        }

        if (settingsUI != null)
        {
            settingsUI.ConfigureForScene(activeScene.name);
            settingsUI.Show();
        }
    }

    // ────────────────────────────────────────────────────────────────
    //  Lifecycle
    // ────────────────────────────────────────────────────────────────
    void Start()
    {
        LoadSettings();

        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        if (sfxVolumeSlider != null)    sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        if (musicVolumeSlider != null)  musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        if (fullscreenToggle != null)   fullscreenToggle.onValueChanged.AddListener(OnFullscreenToggled);
        if (vsyncToggle != null)        vsyncToggle.onValueChanged.AddListener(OnVSyncToggled);
        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        if (qualityDropdown != null)    qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        if (closeButton != null)        closeButton.onClick.AddListener(Hide);

        ConfigureForScene(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            Hide();
        }
    }

    // ────────────────────────────────────────────────────────────────
    //  Load / Save / Apply
    // ────────────────────────────────────────────────────────────────
    private void LoadSettings()
    {
        float masterVol = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_MASTER_VOL, 1f));
        float sfxVol    = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_SFX_VOL, 1f));
        float musicVol  = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_MUSIC_VOL, 1f));
        bool fullscreen = PlayerPrefs.GetInt(KEY_FULLSCREEN, 1) == 1;
        bool vsync      = PlayerPrefs.GetInt(KEY_VSYNC, 1) == 1;
        int resolution  = Mathf.Clamp(PlayerPrefs.GetInt(KEY_RESOLUTION, GetDefaultResolutionIndex()), 0, SupportedResolutions.Length - 1);
        int quality     = Mathf.Clamp(PlayerPrefs.GetInt(KEY_QUALITY, QualitySettings.GetQualityLevel()), 0, QualityLabels.Length - 1);

        // Update UI without triggering callbacks
        if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(masterVol);
        if (sfxVolumeSlider != null)    sfxVolumeSlider.SetValueWithoutNotify(sfxVol);
        if (musicVolumeSlider != null)  musicVolumeSlider.SetValueWithoutNotify(musicVol);
        if (fullscreenToggle != null)   fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        if (vsyncToggle != null)        vsyncToggle.SetIsOnWithoutNotify(vsync);
        if (resolutionDropdown != null)
        {
            resolutionDropdown.SetValueWithoutNotify(resolution);
            resolutionDropdown.RefreshShownValue();
        }
        if (qualityDropdown != null)
        {
            qualityDropdown.SetValueWithoutNotify(quality);
            qualityDropdown.RefreshShownValue();
        }

        // Update labels
        UpdateVolumeLabel(masterVolLabel, masterVol);
        UpdateVolumeLabel(sfxVolLabel, sfxVol);
        UpdateVolumeLabel(musicVolLabel, musicVol);

        ApplySettings(masterVol, sfxVol, musicVol, fullscreen, vsync, resolution, quality);
    }

    private void ApplySettings(float master, float sfx, float music, bool fullscreen, bool vsync, int resolution, int quality)
    {
        // Audio
        if (AudioManager.Instance != null)
        {
            AudioManager.SetMasterVolume(master);
            AudioManager.SetSFXVolume(sfx);
            AudioManager.SetMusicVolume(music);
        }
        else
        {
            AudioListener.volume = master;
        }

        // Display
        Screen.fullScreen = fullscreen;
        QualitySettings.vSyncCount = vsync ? 1 : 0;

        int clampedRes = Mathf.Clamp(resolution, 0, SupportedResolutions.Length - 1);
        Vector2Int res = SupportedResolutions[clampedRes];
        Screen.SetResolution(res.x, res.y, fullscreen);

        // Quality
        int clampedQuality = Mathf.Clamp(quality, 0, QualityLabels.Length - 1);
        QualitySettings.SetQualityLevel(clampedQuality, true);
    }

    private static int GetDefaultResolutionIndex()
    {
        int screenW = Screen.currentResolution.width;
        int screenH = Screen.currentResolution.height;
        for (int i = 0; i < SupportedResolutions.Length; i++)
        {
            if (SupportedResolutions[i].x <= screenW && SupportedResolutions[i].y <= screenH)
                return i;
        }
        return 1; // Default to 1920x1080
    }

    // ────────────────────────────────────────────────────────────────
    //  Callbacks
    // ────────────────────────────────────────────────────────────────
    private void OnMasterVolumeChanged(float value)
    {
        AudioManager.SetMasterVolume(value);
        PlayerPrefs.SetFloat(KEY_MASTER_VOL, value);
        UpdateVolumeLabel(masterVolLabel, value);
    }

    private void OnSFXVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(KEY_SFX_VOL, value);
        AudioManager.SetSFXVolume(value);
        UpdateVolumeLabel(sfxVolLabel, value);
    }

    private void OnMusicVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(KEY_MUSIC_VOL, value);
        AudioManager.SetMusicVolume(value);
        UpdateVolumeLabel(musicVolLabel, value);
    }

    private void OnFullscreenToggled(bool isOn)
    {
        PlayerPrefs.SetInt(KEY_FULLSCREEN, isOn ? 1 : 0);
        Screen.fullScreen = isOn;
    }

    private void OnVSyncToggled(bool isOn)
    {
        PlayerPrefs.SetInt(KEY_VSYNC, isOn ? 1 : 0);
        QualitySettings.vSyncCount = isOn ? 1 : 0;
    }

    private void OnResolutionChanged(int index)
    {
        int clampedIndex = Mathf.Clamp(index, 0, SupportedResolutions.Length - 1);
        PlayerPrefs.SetInt(KEY_RESOLUTION, clampedIndex);

        if (resolutionDropdown != null && resolutionDropdown.value != clampedIndex)
        {
            resolutionDropdown.SetValueWithoutNotify(clampedIndex);
            resolutionDropdown.RefreshShownValue();
        }

        Vector2Int resolution = SupportedResolutions[clampedIndex];
        Screen.SetResolution(resolution.x, resolution.y, Screen.fullScreen);
    }

    private void OnQualityChanged(int index)
    {
        int clampedIndex = Mathf.Clamp(index, 0, QualityLabels.Length - 1);
        PlayerPrefs.SetInt(KEY_QUALITY, clampedIndex);
        QualitySettings.SetQualityLevel(clampedIndex, true);
    }

    private void UpdateVolumeLabel(TextMeshProUGUI label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    // ────────────────────────────────────────────────────────────────
    //  Show / Hide
    // ────────────────────────────────────────────────────────────────
    public void Show()
    {
        ConfigureForScene(SceneManager.GetActiveScene().name);
        LoadSettings(); // Refresh UI with latest saved values
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void Hide()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        PlayerPrefs.Save();

        if (closeReturnsToMainMenu && SceneManager.GetActiveScene().name == SceneIds.Settings)
        {
            SceneManager.LoadScene(SceneIds.MainMenu);
        }
    }

    // ────────────────────────────────────────────────────────────────
    //  Runtime UI Construction
    // ────────────────────────────────────────────────────────────────
    public static SettingsUI CreateRuntimeUI()
    {
        EnsureEventSystemExists();

        // === Canvas ===
        GameObject go = new GameObject("SettingsUI");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        // === Main Panel ===
        GameObject panelGo = new GameObject("SettingsPanel");
        panelGo.transform.SetParent(go.transform, false);
        Image panelImage = panelGo.AddComponent<Image>();
        RectTransform panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1280f, 720f);

        Sprite settingsSprite = UIAssetLoader.LoadSprite("custom_setting_panel");
        if (settingsSprite != null)
        {
            panelImage.sprite = settingsSprite;
            panelImage.type = Image.Type.Simple;
            panelImage.preserveAspect = true;
            panelImage.color = Color.white;
        }
        else
        {
            panelImage.color = new Color(0.08f, 0.08f, 0.12f, 0.97f);
        }

        panelGo.AddComponent<UIDraggable>();

        SettingsUI settingsUI = go.AddComponent<SettingsUI>();
        settingsUI.settingsPanel = panelGo;
        panelGo.SetActive(SceneManager.GetActiveScene().name == SceneIds.Settings);

        // === Load sprites ===
        Sprite handleSprite = UIAssetLoader.LoadSprite("custom_slider_handle");

        // === Color palette ===
        Color bgDark        = new Color(0.08f, 0.08f, 0.12f, 1f);
        Color sliderFill    = new Color(0.4f, 0.65f, 1f, 1f);       // Soft blue
        Color sliderBg      = new Color(0.14f, 0.14f, 0.20f, 1f);
        Color toggleBg      = new Color(0.14f, 0.14f, 0.20f, 1f);
        Color checkmarkOn   = new Color(0.35f, 0.85f, 0.55f, 1f);   // Green
        Color dropdownBg    = new Color(0.14f, 0.14f, 0.20f, 1f);
        Color labelColor    = new Color(0.82f, 0.88f, 1f, 1f);
        Color headerColor   = new Color(0.55f, 0.75f, 1f, 1f);
        Color percentColor  = new Color(0.7f, 0.8f, 0.95f, 0.8f);

        // === Layout Y positions (from top to bottom within panel) ===
        float sectionAudioY  = 168f;   // "AUDIO" header
        float masterY        = 133f;
        float sfxY           = 83f;
        float musicY         = 33f;

        float sectionDisplayY = -22f;  // "DISPLAY" header
        float resolutionY     = -57f;
        float qualityY        = -107f;
        float fullscreenY     = -157f;
        float vsyncY          = -197f;

        float buttonsY        = -260f;

        // Layout X positions
        float labelX   = -180f;
        float controlX =  130f;
        float pcntX    =  290f;

        // ───── Helpers ─────

        TextMeshProUGUI CreateLabel(string text, float x, float y, int fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            GameObject labelGo = new GameObject(text + "_Label");
            labelGo.transform.SetParent(panelGo.transform, false);
            RectTransform labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(x, y);
            labelRect.sizeDelta = new Vector2(300f, 30f);
            TextMeshProUGUI tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableAutoSizing = false;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        // ─── Section: AUDIO ───
        CreateLabel("── AUDIO ──", -60f, sectionAudioY, 22, headerColor, TextAlignmentOptions.Center);

        // Master Volume
        CreateLabel("Master Volume", labelX, masterY, 18, labelColor);
        settingsUI.masterVolumeSlider = CreateVolumeSlider("MasterVol", controlX, masterY, sliderBg, sliderFill, handleSprite, panelGo);
        settingsUI.masterVolLabel = CreateLabel("100%", pcntX, masterY, 16, percentColor);

        // SFX Volume
        CreateLabel("SFX Volume", labelX, sfxY, 18, labelColor);
        settingsUI.sfxVolumeSlider = CreateVolumeSlider("SFXVol", controlX, sfxY, sliderBg, sliderFill, handleSprite, panelGo);
        settingsUI.sfxVolLabel = CreateLabel("100%", pcntX, sfxY, 16, percentColor);

        // Music Volume
        CreateLabel("Music Volume", labelX, musicY, 18, labelColor);
        settingsUI.musicVolumeSlider = CreateVolumeSlider("MusicVol", controlX, musicY, sliderBg, sliderFill, handleSprite, panelGo);
        settingsUI.musicVolLabel = CreateLabel("100%", pcntX, musicY, 16, percentColor);

        // ─── Section: DISPLAY ───
        CreateLabel("── DISPLAY ──", -60f, sectionDisplayY, 22, headerColor, TextAlignmentOptions.Center);

        // Resolution
        CreateLabel("Resolution", labelX, resolutionY, 18, labelColor);
        settingsUI.resolutionDropdown = CreateDropdown("Resolution", controlX, resolutionY, dropdownBg, ResolutionLabels, panelGo);

        // Quality
        CreateLabel("Quality", labelX, qualityY, 18, labelColor);
        settingsUI.qualityDropdown = CreateDropdown("Quality", controlX, qualityY, dropdownBg, QualityLabels, panelGo);

        // Fullscreen
        CreateLabel("Fullscreen", labelX, fullscreenY, 18, labelColor);
        settingsUI.fullscreenToggle = CreateToggle("Fullscreen", controlX - 80f, fullscreenY, toggleBg, checkmarkOn, panelGo);

        // VSync
        CreateLabel("VSync", labelX, vsyncY, 18, labelColor);
        settingsUI.vsyncToggle = CreateToggle("VSync", controlX - 80f, vsyncY, toggleBg, checkmarkOn, panelGo);

        // ─── Back button (centered) ───
        Sprite closeSprite = UIAssetLoader.LoadSprite("resumebut");

        GameObject closeButtonGo = new GameObject("CloseButton");
        closeButtonGo.transform.SetParent(panelGo.transform, false);
        RectTransform closeButtonRect = closeButtonGo.AddComponent<RectTransform>();
        closeButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        closeButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        closeButtonRect.pivot = new Vector2(0.5f, 0.5f);
        closeButtonRect.anchoredPosition = new Vector2(0f, buttonsY);
        closeButtonRect.sizeDelta = new Vector2(130f, 38f);

        Image closeImage = closeButtonGo.AddComponent<Image>();
        if (closeSprite != null)
        {
            closeImage.sprite = closeSprite;
            closeImage.type = Image.Type.Simple;
            closeImage.preserveAspect = true;
            closeButtonRect.sizeDelta = new Vector2(130f, 130f * (closeSprite.rect.height / closeSprite.rect.width));
        }
        else
        {
            closeImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            // Add text label as fallback
            GameObject closeLabelGo = new GameObject("CloseLabel");
            closeLabelGo.transform.SetParent(closeButtonGo.transform, false);
            RectTransform closeLabelRect = closeLabelGo.AddComponent<RectTransform>();
            closeLabelRect.anchorMin = Vector2.zero;
            closeLabelRect.anchorMax = Vector2.one;
            closeLabelRect.offsetMin = Vector2.zero;
            closeLabelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI closeTMP = closeLabelGo.AddComponent<TextMeshProUGUI>();
            closeTMP.text = "Back";
            closeTMP.fontSize = 18;
            closeTMP.color = Color.white;
            closeTMP.alignment = TextAlignmentOptions.Center;
        }

        Button closeButton = closeButtonGo.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        settingsUI.closeButton = closeButton;

        DontDestroyOnLoad(go);
        return settingsUI;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Factory: Volume Slider
    // ────────────────────────────────────────────────────────────────
    private static Slider CreateVolumeSlider(string name, float xPos, float yPos, Color bgColor, Color fillColor, Sprite handleSprite, GameObject parent)
    {
        GameObject sliderGo = new GameObject(name + "Slider");
        sliderGo.transform.SetParent(parent.transform, false);
        RectTransform sliderRect = sliderGo.AddComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = new Vector2(xPos, yPos);
        sliderRect.sizeDelta = new Vector2(240f, 26f);

        // Background
        GameObject backgroundGo = new GameObject("Background");
        backgroundGo.transform.SetParent(sliderGo.transform, false);
        Image backgroundImage = backgroundGo.AddComponent<Image>();
        backgroundImage.color = bgColor;
        RectTransform backgroundRect = backgroundGo.GetComponent<RectTransform>();
        backgroundRect.anchorMin = new Vector2(0f, 0.25f);
        backgroundRect.anchorMax = new Vector2(1f, 0.75f);
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        // Fill Area
        GameObject fillAreaGo = new GameObject("Fill Area");
        fillAreaGo.transform.SetParent(sliderGo.transform, false);
        RectTransform fillAreaRect = fillAreaGo.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(5f, 0f);
        fillAreaRect.offsetMax = new Vector2(-15f, 0f);

        // Fill
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(fillAreaGo.transform, false);
        Image fillImage = fillGo.AddComponent<Image>();
        fillImage.color = fillColor;
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        // Handle Slide Area
        GameObject handleAreaGo = new GameObject("Handle Slide Area");
        handleAreaGo.transform.SetParent(sliderGo.transform, false);
        RectTransform handleAreaRect = handleAreaGo.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(10f, 0f);
        handleAreaRect.offsetMax = new Vector2(-10f, 0f);

        // Handle
        GameObject handleGo = new GameObject("Handle");
        handleGo.transform.SetParent(handleAreaGo.transform, false);
        Image handleImage = handleGo.AddComponent<Image>();
        if (handleSprite != null)
        {
            handleImage.sprite = handleSprite;
            handleImage.type = Image.Type.Simple;
            handleImage.preserveAspect = true;
        }
        else
        {
            handleImage.color = Color.white;
        }

        RectTransform handleRect = handleGo.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0f, 0f);
        handleRect.anchorMax = new Vector2(0f, 1f);
        handleRect.offsetMin = new Vector2(-13f, 0f);
        handleRect.offsetMax = new Vector2(13f, 0f);

        Slider slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Factory: Toggle
    // ────────────────────────────────────────────────────────────────
    private static Toggle CreateToggle(string name, float xPos, float yPos, Color bgColor, Color checkColor, GameObject parent)
    {
        GameObject toggleGo = new GameObject(name + "Toggle");
        toggleGo.transform.SetParent(parent.transform, false);
        RectTransform toggleRect = toggleGo.AddComponent<RectTransform>();
        toggleRect.anchorMin = new Vector2(0.5f, 0.5f);
        toggleRect.anchorMax = new Vector2(0.5f, 0.5f);
        toggleRect.pivot = new Vector2(0.5f, 0.5f);
        toggleRect.anchoredPosition = new Vector2(xPos, yPos);
        toggleRect.sizeDelta = new Vector2(30f, 30f);

        Image backgroundImage = toggleGo.AddComponent<Image>();
        backgroundImage.color = bgColor;

        // Checkmark
        GameObject checkmarkGo = new GameObject("Checkmark");
        checkmarkGo.transform.SetParent(toggleGo.transform, false);
        RectTransform checkmarkRect = checkmarkGo.AddComponent<RectTransform>();
        checkmarkRect.anchorMin = new Vector2(0.15f, 0.15f);
        checkmarkRect.anchorMax = new Vector2(0.85f, 0.85f);
        checkmarkRect.offsetMin = Vector2.zero;
        checkmarkRect.offsetMax = Vector2.zero;

        Image checkmarkImage = checkmarkGo.AddComponent<Image>();
        checkmarkImage.color = checkColor;

        Toggle toggle = toggleGo.AddComponent<Toggle>();
        toggle.targetGraphic = backgroundImage;
        toggle.graphic = checkmarkImage;
        return toggle;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Factory: Dropdown
    // ────────────────────────────────────────────────────────────────
    private static TMP_Dropdown CreateDropdown(string name, float xPos, float yPos, Color bgColor, string[] options, GameObject parent)
    {
        GameObject dropdownGo = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        dropdownGo.name = name + "Dropdown";
        dropdownGo.transform.SetParent(parent.transform, false);

        RectTransform dropdownRect = dropdownGo.GetComponent<RectTransform>();
        dropdownRect.anchorMin = new Vector2(0.5f, 0.5f);
        dropdownRect.anchorMax = new Vector2(0.5f, 0.5f);
        dropdownRect.pivot = new Vector2(0.5f, 0.5f);
        dropdownRect.anchoredPosition = new Vector2(xPos, yPos);
        dropdownRect.sizeDelta = new Vector2(240f, 34f);

        Image dropdownBackground = dropdownGo.GetComponent<Image>();
        if (dropdownBackground != null)
            dropdownBackground.color = bgColor;

        TMP_Dropdown dropdown = dropdownGo.GetComponent<TMP_Dropdown>();
        dropdown.options.Clear();
        dropdown.AddOptions(new List<string>(options));

        if (dropdown.captionText != null)
        {
            dropdown.captionText.fontSize = 17;
            dropdown.captionText.color = Color.white;
            dropdown.captionText.alignment = TextAlignmentOptions.Left;
        }

        if (dropdown.itemText != null)
        {
            dropdown.itemText.fontSize = 16;
            dropdown.itemText.color = Color.white;
        }

        // Style arrow
        Transform arrowTransform = dropdownGo.transform.Find("Arrow");
        if (arrowTransform != null)
        {
            Image arrowImage = arrowTransform.GetComponent<Image>();
            if (arrowImage != null)
                arrowImage.color = new Color(0.7f, 0.8f, 1f, 1f);

            GameObject arrowGlyph = new GameObject("Glyph");
            arrowGlyph.transform.SetParent(arrowTransform, false);
            RectTransform arrowGlyphRect = arrowGlyph.AddComponent<RectTransform>();
            arrowGlyphRect.anchorMin = Vector2.zero;
            arrowGlyphRect.anchorMax = Vector2.one;
            arrowGlyphRect.offsetMin = Vector2.zero;
            arrowGlyphRect.offsetMax = Vector2.zero;
            TextMeshProUGUI arrowText = arrowGlyph.AddComponent<TextMeshProUGUI>();
            arrowText.text = "▼";
            arrowText.fontSize = 14;
            arrowText.alignment = TextAlignmentOptions.Center;
            arrowText.color = Color.white;
        }

        // Style template
        if (dropdown.template != null)
        {
            dropdown.template.sizeDelta = new Vector2(0f, options.Length * 32f + 4f);

            Image templateImage = dropdown.template.GetComponent<Image>();
            if (templateImage != null)
                templateImage.color = new Color(0.06f, 0.06f, 0.10f, 0.98f);

            Image viewportImage = dropdown.template.Find("Viewport")?.GetComponent<Image>();
            if (viewportImage != null)
                viewportImage.color = new Color(0.06f, 0.06f, 0.10f, 0.98f);

            Transform item = dropdown.template.Find("Viewport/Content/Item");
            if (item != null)
            {
                RectTransform itemRect = item.GetComponent<RectTransform>();
                if (itemRect != null) itemRect.sizeDelta = new Vector2(0f, 28f);

                Image itemBackground = item.Find("Item Background")?.GetComponent<Image>();
                if (itemBackground != null)
                    itemBackground.color = new Color(0.15f, 0.18f, 0.28f, 1f);

                Image itemCheckmark = item.Find("Item Checkmark")?.GetComponent<Image>();
                if (itemCheckmark != null)
                    itemCheckmark.color = new Color(0.35f, 0.85f, 0.55f, 1f);

                TextMeshProUGUI itemLabel = item.Find("Item Label")?.GetComponent<TextMeshProUGUI>();
                if (itemLabel != null)
                {
                    itemLabel.fontSize = 16;
                    itemLabel.color = Color.white;
                }
            }

            Scrollbar scrollbar = dropdown.template.Find("Scrollbar")?.GetComponent<Scrollbar>();
            if (scrollbar != null)
            {
                Image scrollbarImage = scrollbar.targetGraphic as Image;
                if (scrollbarImage != null)
                    scrollbarImage.color = new Color(0.3f, 0.35f, 0.45f, 1f);
            }
        }

        dropdown.RefreshShownValue();
        return dropdown;
    }

    // ────────────────────────────────────────────────────────────────
    //  UI Factory: Button
    // ────────────────────────────────────────────────────────────────
    private static Button CreateButton(string text, float xPos, float yPos, float width, float height, Color bgColor, Sprite sprite, GameObject parent)
    {
        GameObject buttonGo = new GameObject(text + "Button");
        buttonGo.transform.SetParent(parent.transform, false);
        RectTransform buttonRect = buttonGo.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(xPos, yPos);
        buttonRect.sizeDelta = new Vector2(width, height);

        Image buttonImage = buttonGo.AddComponent<Image>();
        if (sprite != null)
        {
            buttonImage.sprite = sprite;
            buttonImage.type = Image.Type.Simple;
            buttonImage.preserveAspect = true;
            buttonImage.color = Color.white;
        }
        else
        {
            buttonImage.color = bgColor;
        }

        // Text label
        GameObject labelGo = new GameObject("Label");
        labelGo.transform.SetParent(buttonGo.transform, false);
        RectTransform labelRect = labelGo.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 18;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;

        Button button = buttonGo.AddComponent<Button>();
        button.targetGraphic = buttonImage;

        // Hover color tint
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;

        return button;
    }

    // ────────────────────────────────────────────────────────────────
    //  Scene Configuration
    // ────────────────────────────────────────────────────────────────
    private void ConfigureForScene(string sceneName)
    {
        closeReturnsToMainMenu = sceneName == SceneIds.Settings;

        if (settingsPanel != null && closeReturnsToMainMenu)
        {
            settingsPanel.SetActive(true);
        }
    }

    private static void EnsureEventSystemExists()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }
}
