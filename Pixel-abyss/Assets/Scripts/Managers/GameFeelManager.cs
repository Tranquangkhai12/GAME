using UnityEngine;
using System.Collections;

/// <summary>
/// Quản lý tổng hợp các hiệu ứng "Juice" cốt lõi của Game Feel.
/// Bao gồm Hit-Stop (dừng hình khi chém trúng) và Screen Shake (rung màn hình).
/// </summary>
public class GameFeelManager : MonoBehaviour
{
    public static GameFeelManager Instance { get; private set; }

    private bool isHitStopping = false;
    private float defaultTimeScale = 1f;

    // Shake variables
    private float shakeTimer = 0f;
    private float shakeIntensity = 0f;
    private Vector3 cameraInitialLocalPos;
    private Transform cameraTransform;

    // Bootstrap removed — now handled by GameCoreBootstrapper

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
            cameraInitialLocalPos = cameraTransform.localPosition;
        }
    }

    void Update()
    {
        // Xử lý Rung màn hình (Screen Shake)
        if (shakeTimer > 0)
        {
            shakeTimer -= Time.unscaledDeltaTime; // Dùng unscaled để không bị HitStop làm chậm
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                // Tạo độ rung nhiễu ngẫu nhiên
                cameraTransform.localPosition = cameraInitialLocalPos + (Vector3)Random.insideUnitCircle * shakeIntensity;
            }
        }
        else if (shakeTimer <= 0 && cameraTransform != null && cameraTransform.localPosition != cameraInitialLocalPos)
        {
            // Trả Camera về vị trí gốc
            cameraTransform.localPosition = cameraInitialLocalPos;
        }
    }

    /// <summary>
    /// Giật màn hình với cường độ và thời gian nhất định. 
    /// </summary>
    public void ShakeScreen(float intensity, float duration)
    {
        // Ghi đè chỉ khi lực rung mới mạnh hơn hoặc nếu hết rung
        if (intensity >= shakeIntensity || shakeTimer <= 0)
        {
            shakeIntensity = intensity;
            shakeTimer = duration;
            if (cameraTransform != null && cameraTransform.localPosition == cameraInitialLocalPos)
            {
                cameraInitialLocalPos = cameraTransform.localPosition; // Lưu vị trí chuẩn bị rung
            }
        }
    }

    /// <summary>
    /// Dừng hình (Time Freeze) trong khoảng thời gian siêu ngắn, tạo cảm giác đòn chém nặng nề.
    /// Thời gian game sẽ trở về chuẩn sau đó.
    /// </summary>
    public void HitStop(float duration = 0.05f)
    {
        if (isHitStopping) return; // Tránh gọi đè
        StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        isHitStopping = true;
        
        // Không dùng HitStop nếu game đang bị Pause (PauseMenu/SkillTree)
        if (Time.timeScale > 0)
        {
            defaultTimeScale = Time.timeScale;
            Time.timeScale = 0.01f; // Dừng hình gần như tuyệt đối (tránh lỗi bug vật lý nếu = 0)
            
            yield return new WaitForSecondsRealtime(duration);
            
            // Xong khôi phục lại timeScale
            Time.timeScale = defaultTimeScale;
        }

        isHitStopping = false;
    }
}
