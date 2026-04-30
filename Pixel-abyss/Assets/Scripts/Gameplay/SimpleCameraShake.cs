using UnityEngine;
using System.Collections;

public class SimpleCameraShake : MonoBehaviour
{
    // Độ mạnh của cú lắc
    public float shakeMagnitude = 0.3f;

    // Tốc độ tắt dần của độ rung (càng cao tắt càng nhanh)
    public float dampingSpeed = 1.0f;

    Vector3 initialPosition;

    void OnEnable()
    {
        initialPosition = transform.localPosition;
    }

    // Hàm này để các script khác gọi vào
    public void TriggerShake(float duration)
    {
        StartCoroutine(Shake(duration));
    }

    IEnumerator Shake(float duration)
    {
        float elapsed = 0.0f;
        // Lưu lại vị trí gốc để tí còn trả về, không camera bay mất tích
        Vector3 originalPos = transform.localPosition;

        while (elapsed < duration)
        {
            // Tạo toạ độ ngẫu nhiên xung quanh vị trí gốc
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;

            // Gán vị trí mới (giữ nguyên Z)
            transform.localPosition = new Vector3(originalPos.x + x, originalPos.y + y, originalPos.z);

            elapsed += Time.deltaTime;
            yield return null; // Chờ đến frame tiếp theo
        }

        // Hết giờ thì trả camera về chỗ cũ
        transform.localPosition = originalPos;
    }
}