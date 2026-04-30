using System.Collections;
using UnityEngine;

/// <summary>
/// Visual effects controller for story acts.
/// Adjusts saturation, glitches, and visual distortion based on awareness level.
/// </summary>
[RequireComponent(typeof(Camera))]
public class StoryVisualEffects : MonoBehaviour
{
    public static StoryVisualEffects Instance { get; private set; }

    [Header("Saturation Control")]
    [SerializeField] private float normalSaturation = 1f;
    [SerializeField] private float firstDoubtSaturation = 0.85f;
    [SerializeField] private float awakeningSaturation = 0.5f;
    [SerializeField] private float finaleSaturation = 0.3f;

    [Header("Glitch Settings")]
    [SerializeField] private float glitchIntensity = 0f;
    [SerializeField] private float glitchFrequency = 0.1f;
    [SerializeField] private float maxGlitchIntensity = 0.15f;

    [Header("UI Glitch")]
    [SerializeField] private CanvasGroup[] uiElementsToGlitch;
    [SerializeField] private float uiGlitchAmount = 0f;

    private Camera mainCamera;
    private Material postProcessMaterial;
    private float currentSaturation = 1f;
    private float targetSaturation = 1f;
    private Coroutine glitchRoutine;
    private Coroutine saturationTransitionRoutine;

    // Shader property IDs (for performance)
    private static readonly int SaturationID = Shader.PropertyToID("_Saturation");
    private static readonly int GlitchID = Shader.PropertyToID("_GlitchAmount");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;

        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<StoryVisualEffects>() == null)
        {
            cam.gameObject.AddComponent<StoryVisualEffects>();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Create simple post-process material (if shader available)
        // For now, we'll use a simple approach with color adjustments
        currentSaturation = normalSaturation;
        targetSaturation = normalSaturation;
    }

    void Start()
    {
        // Find UI elements if not assigned
        if (uiElementsToGlitch == null || uiElementsToGlitch.Length == 0)
        {
            // Try to find common UI elements
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            if (canvases.Length > 0)
            {
                // Could add UI elements here if needed
            }
        }
    }

    void Update()
    {
        // Smooth saturation transition
        if (Mathf.Abs(currentSaturation - targetSaturation) > 0.01f)
        {
            currentSaturation = Mathf.Lerp(currentSaturation, targetSaturation, Time.deltaTime * 2f);
            ApplySaturation();
        }
    }

    /// <summary>
    /// Set visual effects for current act and awareness level.
    /// </summary>
    public void SetAct(StoryAct act, int awarenessLevel)
    {
        // Set target saturation based on act
        switch (act)
        {
            case StoryAct.NormalGame:
                targetSaturation = normalSaturation;
                glitchIntensity = 0f;
                uiGlitchAmount = 0f;
                StopGlitchEffects();
                break;

            case StoryAct.FirstDoubt:
                targetSaturation = firstDoubtSaturation;
                glitchIntensity = 0.02f;
                uiGlitchAmount = 0.01f;
                StartGlitchEffects();
                break;

            case StoryAct.Awakening:
                targetSaturation = awakeningSaturation;
                glitchIntensity = 0.08f;
                uiGlitchAmount = 0.05f;
                StartGlitchEffects();
                break;

            case StoryAct.Acceptance:
                targetSaturation = awakeningSaturation * 0.8f; // Slightly more saturated than awakening
                glitchIntensity = 0.05f;
                uiGlitchAmount = 0.03f;
                StartGlitchEffects();
                break;

            case StoryAct.Rebellion:
                targetSaturation = finaleSaturation;
                glitchIntensity = maxGlitchIntensity;
                uiGlitchAmount = 0.1f;
                StartGlitchEffects();
                break;
        }

        // Scale glitch intensity by awareness (smooth transition)
        float awarenessFactor = awarenessLevel / 100f;
        glitchIntensity = Mathf.Lerp(0f, glitchIntensity, awarenessFactor);
    }

    private void ApplySaturation()
    {
        // Apply saturation via camera color adjustment
        // For 2D games, we can use a simple color filter approach
        if (mainCamera != null)
        {
            // Unity doesn't have built-in saturation for 2D cameras easily
            // This is a placeholder - in production, you'd use:
            // 1. Post-processing volume (URP/HDRP)
            // 2. Custom shader/material
            // 3. Color grading via render texture

            // For now, we'll use a simple approach with color tinting
            // Full implementation would require post-processing setup
        }
    }

    private void StartGlitchEffects()
    {
        if (glitchRoutine != null) return;

        glitchRoutine = StartCoroutine(GlitchEffectRoutine());
        StartCoroutine(UIGlitchRoutine());
    }

    private void StopGlitchEffects()
    {
        if (glitchRoutine != null)
        {
            StopCoroutine(glitchRoutine);
            glitchRoutine = null;
        }
    }

    private IEnumerator GlitchEffectRoutine()
    {
        while (glitchIntensity > 0f)
        {
            // Camera shake/offset glitch
            if (mainCamera != null && glitchIntensity > 0.01f)
            {
                float offsetX = Random.Range(-glitchIntensity, glitchIntensity) * 0.1f;
                float offsetY = Random.Range(-glitchIntensity, glitchIntensity) * 0.1f;
                
                // Apply subtle camera offset (would need camera controller integration)
                // For now, this is a placeholder - integrate with your camera system
            }

            yield return new WaitForSeconds(glitchFrequency);
        }
    }

    private IEnumerator UIGlitchRoutine()
    {
        while (uiGlitchAmount > 0f)
        {
            if (uiElementsToGlitch != null)
            {
                foreach (var uiElement in uiElementsToGlitch)
                {
                    if (uiElement != null)
                    {
                        // Random position offset for UI glitch
                        RectTransform rt = uiElement.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            Vector2 originalPos = rt.anchoredPosition;
                            rt.anchoredPosition = originalPos + Random.insideUnitCircle * uiGlitchAmount * 10f;
                            
                            yield return null;
                            
                            rt.anchoredPosition = originalPos;
                        }
                    }
                }
            }

            yield return new WaitForSeconds(glitchFrequency * 2f);
        }
    }

    /// <summary>
    /// Trigger a one-time visual glitch (for dramatic moments).
    /// </summary>
    public void TriggerGlitchBurst(float intensity, float duration)
    {
        StartCoroutine(GlitchBurstRoutine(intensity, duration));
    }

    private IEnumerator GlitchBurstRoutine(float intensity, float duration)
    {
        float originalIntensity = glitchIntensity;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            glitchIntensity = Mathf.Lerp(intensity, originalIntensity, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        glitchIntensity = originalIntensity;
    }

    // ============================================================
    // Public API for external systems
    // ============================================================

    /// <summary>
    /// Get current saturation level (0-1).
    /// </summary>
    public float GetCurrentSaturation()
    {
        return currentSaturation;
    }

    /// <summary>
    /// Get current glitch intensity (0-1).
    /// </summary>
    public float GetGlitchIntensity()
    {
        return glitchIntensity;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        StopGlitchEffects();
    }
}
