using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Thanh máu UI - Hiển thị HP của player
/// Tự động tìm PlayerController và cập nhật real-time
/// Cập nhật: Thêm hiệu ứng tụt máu chậm (delayed fill)
/// </summary>
public class HealthBarUI : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Image healthDelayedImage; // Ảnh cho hiệu ứng tụt chậm
    [SerializeField] private Image healthBackgroundImage;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Gradient healthGradient;
    
    [Header("Settings")]
    [SerializeField] private float smoothSpeed = 10f;
    [SerializeField] private float delayedSmoothSpeed = 1.5f; // Chậm hơn để hiệu ứng rõ hơn
    [SerializeField] private bool showText = true;
    
    private PlayerController player;
    private float targetFillAmount = 1f;
    private int cachedMaxHealth = 100;
    
    // Timer để delay việc tụt máu chậm
    private float delayTimer = 0f;
    private float delayDuration = 1.0f; // Tăng lên 1 giây để dễ thấy hơn
    
    public static HealthBarUI Instance { get; private set; }
    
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
        FindPlayer();
        
        // Tạo gradient mặc định nếu chưa có
        if (healthGradient == null || healthGradient.colorKeys.Length == 0)
        {
            healthGradient = new Gradient();
            GradientColorKey[] colorKeys = new GradientColorKey[3];
            colorKeys[0] = new GradientColorKey(Color.red, 0f);
            colorKeys[1] = new GradientColorKey(Color.yellow, 0.5f);
            colorKeys[2] = new GradientColorKey(Color.green, 1f);
            healthGradient.colorKeys = colorKeys;
        }
    }
    
    void Update()
    {
        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }
        
        UpdateHealthBar();
    }
    
    void FindPlayer()
    {
        player = FindAnyObjectByType<PlayerController>();
    }
    
    void UpdateHealthBar()
    {
        int currentHealth = GetPlayerHealth();
        int maxHealth = GetPlayerMaxHealth();
        
        if (maxHealth <= 0) maxHealth = 100;
        cachedMaxHealth = maxHealth;
        
        float healthPercent = (float)currentHealth / maxHealth;
        targetFillAmount = Mathf.Clamp01(healthPercent);
        
        // 1. Update thanh máu chính (nhanh)
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = Mathf.Lerp(
                healthFillImage.fillAmount, 
                targetFillAmount, 
                smoothSpeed * Time.deltaTime
            );
            
            // Gradient color
            if (healthGradient != null)
            {
                healthFillImage.color = healthGradient.Evaluate(healthFillImage.fillAmount);
            }
        }

        // 2. Update thanh máu tụt chậm (hiệu ứng)
        if (healthDelayedImage != null)
        {
            if (healthFillImage != null && healthDelayedImage.fillAmount > healthFillImage.fillAmount)
            {
                // Chỉ bắt đầu tụt sau khi delay xong
                delayTimer -= Time.deltaTime;
                if (delayTimer <= 0)
                {
                    healthDelayedImage.fillAmount = Mathf.Lerp(
                        healthDelayedImage.fillAmount,
                        healthFillImage.fillAmount,
                        delayedSmoothSpeed * Time.deltaTime
                    );
                }
            }
            else
            {
                // Nếu máu tăng, thanh delay tăng theo ngay lập tức
                healthDelayedImage.fillAmount = healthFillImage != null ? healthFillImage.fillAmount : targetFillAmount;
                delayTimer = delayDuration; // Reset timer mỗi khi không cần tụt
            }
        }
        
        // Update text
        if (healthText != null && showText)
        {
            healthText.text = $"{currentHealth} / {maxHealth}";
        }
    }
    
    int GetPlayerHealth()
    {
        if (player == null) return 0;
        return player.CurrentHealth;
    }
    
    int GetPlayerMaxHealth()
    {
        if (player == null) return 100;
        return player.MaxHealth;
    }
    
    public void OnDamage()
    {
        // Reset delay timer khi bị đánh để thanh chậm dừng lại một chút mới tụt tiếp
        delayTimer = delayDuration;
        
        if (healthFillImage != null)
        {
            StartCoroutine(DamageFlash());
        }
    }
    
    System.Collections.IEnumerator DamageFlash()
    {
        if (healthBackgroundImage != null)
        {
            Color original = healthBackgroundImage.color;
            healthBackgroundImage.color = Color.red;
            yield return new WaitForSeconds(0.1f);
            healthBackgroundImage.color = original;
        }
    }
    
    /// <summary>
    /// Tạo HealthBar UI tự động nếu chưa có
    /// </summary>
    /// <summary>
    /// Tạo HealthBar UI tự động - BẮT BUỘC HIỆN
    /// </summary>
    /// <summary>
    /// Tạo HealthBar UI và gắn vào Canvas có sẵn
    /// </summary>
    public static HealthBarUI CreateAttachedToCanvas(Transform parentCanvas)
    {
        // 2. Tạo Health Bar Container
        GameObject healthBarGo = new GameObject("HealthBar");
        healthBarGo.transform.SetParent(parentCanvas, false);
        
        RectTransform healthBarRect = healthBarGo.AddComponent<RectTransform>();
        healthBarRect.anchorMin = new Vector2(0, 1); // Top Left
        healthBarRect.anchorMax = new Vector2(0, 1);
        healthBarRect.pivot = new Vector2(0, 1);
        healthBarRect.anchoredPosition = new Vector2(50, -50);
        healthBarRect.sizeDelta = new Vector2(400, 50);
        
        // 3. Background
        GameObject bgGo = new GameObject("Background");
        bgGo.transform.SetParent(healthBarGo.transform, false);
        Image bgImage = bgGo.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.9f);
        StretchRect(bgGo.GetComponent<RectTransform>());
        
        // 4. Delayed Fill (Vàng cam)
        GameObject delayedGo = new GameObject("DelayedFill");
        delayedGo.transform.SetParent(healthBarGo.transform, false);
        Image delayedImage = delayedGo.AddComponent<Image>();
        delayedImage.color = new Color(1f, 0.7f, 0f, 1f);
        delayedImage.type = Image.Type.Filled;
        delayedImage.fillMethod = Image.FillMethod.Horizontal;
        StretchRect(delayedGo.GetComponent<RectTransform>(), 4, 4);
        
        // 5. Main Fill (Xanh lá)
        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(healthBarGo.transform, false);
        Image fillImage = fillGo.AddComponent<Image>();
        fillImage.color = new Color(0.2f, 0.9f, 0.3f, 1f);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        StretchRect(fillGo.GetComponent<RectTransform>(), 4, 4);
        
        // 6. Text
        GameObject textGo = new GameObject("HealthText");
        textGo.transform.SetParent(healthBarGo.transform, false);
        TextMeshProUGUI healthText = textGo.AddComponent<TextMeshProUGUI>();
        healthText.text = "100 / 100";
        healthText.fontSize = 24;
        healthText.alignment = TextAlignmentOptions.Center;
        healthText.fontStyle = FontStyles.Bold;
        healthText.color = Color.white;
        StretchRect(textGo.GetComponent<RectTransform>());
        
        // 6b. Overlay Frame (custom sprite from sources_ui)
        Sprite hudSprite = UIAssetLoader.LoadSprite("Health Bar HUD");
        if (hudSprite != null)
        {
            GameObject frameGo = new GameObject("Frame");
            frameGo.transform.SetParent(healthBarGo.transform, false);
            Image frameImage = frameGo.AddComponent<Image>();
            frameImage.sprite = hudSprite;
            frameImage.type = Image.Type.Sliced;
            frameImage.color = Color.white;
            frameImage.raycastTarget = false;
            StretchRect(frameGo.GetComponent<RectTransform>(), -2, -2);
        }
        
        // 7. Add Component
        HealthBarUI healthBarUI = healthBarGo.AddComponent<HealthBarUI>();
        healthBarUI.healthFillImage = fillImage;
        healthBarUI.healthDelayedImage = delayedImage;
        healthBarUI.healthBackgroundImage = bgImage;
        healthBarUI.healthText = healthText;
        
        return healthBarUI;
    }

    /// <summary>
    /// Legacy support - Create standalone
    /// </summary>
    public static HealthBarUI CreateRuntimeUI()
    {
        // 1. Luôn tạo Canvas MỚI RIÊNG BIỆT để tránh conflict
        // Kiểm tra xem đã có cái nào tên "HealthBarCanvas" chưa, nếu có thì destroy để tạo lại cho chắc
        GameObject existingCanvas = GameObject.Find("HealthBarCanvas_Standalone");
        if (existingCanvas == null) existingCanvas = GameObject.Find("HealthBarCanvas");
        if (existingCanvas != null) Destroy(existingCanvas);

        GameObject canvasGo = new GameObject("HealthBarCanvas_Standalone");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // Max value để đè lên TẤT CẢ
        
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        
        canvasGo.AddComponent<GraphicRaycaster>();
        DontDestroyOnLoad(canvasGo);
        
        Debug.Log(">>> [HEALTH BAR] Creating NEW Dedicated Canvas!");
        
        // Call the new method to create the health bar elements and attach them to the new canvas
        HealthBarUI healthBarUI = CreateAttachedToCanvas(canvasGo.transform);
        
        Debug.Log("[HealthBarUI] Created successfully.");
        return healthBarUI;
    }
    
    private static void StretchRect(RectTransform rect, float offset = 0)
    {
        StretchRect(rect, offset, offset);
    }

    private static void StretchRect(RectTransform rect, float offsetX, float offsetY)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.offsetMin = new Vector2(offsetX, offsetY);
        rect.offsetMax = new Vector2(-offsetX, -offsetY);
    }
}
