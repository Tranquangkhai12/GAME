using UnityEngine;

/// <summary>
/// Hạt sáng EXP bay về phía người chơi khi quái chết.
/// Tạo hiệu ứng trực quan cho việc nhận kinh nghiệm.
/// Gọi EXPOrbDrop.Spawn(position, amount) để tạo orb.
/// </summary>
public class EXPOrbDrop : MonoBehaviour
{
    [Header("Cài đặt")]
    private int expAmount = 10;
    private float moveSpeed = 8f;
    private float maxLifetime = 5f;
    private float attractRadius = 4f;
    private float collectRadius = 0.5f;

    private Transform target;
    private float lifetime;
    private SpriteRenderer sr;
    private bool collected = false;

    // Hiệu ứng bay lên ban đầu
    private Vector2 launchVelocity;
    private float launchTime = 0.4f;
    private float launchTimer;
    private bool launching = true;

    void Awake()
    {
        // Tạo sprite hình tròn sáng (chỉ một lần)
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = CreateCircleSprite();
        sr.color = new Color(0.2f, 0.9f, 1f, 0.95f); // Xanh cyan sáng
        sr.sortingOrder = 10;
        transform.localScale = new Vector3(0.25f, 0.25f, 1f);

        // Collider trigger vô hình (chỉ một lần)
        CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = collectRadius / 0.25f; // Chỉnh theo scale
    }

    void OnEnable()
    {
        lifetime = maxLifetime;
        collected = false;
        launching = true;

        // Reset scale in case it was modified
        transform.localScale = new Vector3(0.25f, 0.25f, 1f);

        // Tìm player
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) target = player.transform;

        // Bay lên ngẫu nhiên
        launchVelocity = new Vector2(Random.Range(-3f, 3f), Random.Range(4f, 7f));
        launchTimer = launchTime;
    }

    void Update()
    {
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f || collected)
        {
            SimpleObjectPool.Return("EXPOrb", gameObject);
            return;
        }

        // Giai đoạn 1: Bay tung lên
        if (launching)
        {
            launchTimer -= Time.deltaTime;
            launchVelocity.y -= 15f * Time.deltaTime; // Trọng lực
            transform.position += (Vector3)launchVelocity * Time.deltaTime;

            if (launchTimer <= 0f) launching = false;
            return;
        }

        // Giai đoạn 2: Bay về phía player
        if (target != null)
        {
            float dist = Vector2.Distance(transform.position, target.position);

            if (dist < attractRadius)
            {
                // Tăng tốc khi gần
                float speed = moveSpeed * (1f + (attractRadius - dist) / attractRadius * 3f);
                transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
            }

            // Thu thập khi chạm player
            if (dist < collectRadius)
            {
                CollectOrb();
            }
        }

        // Nhấp nháy
        if (sr != null)
        {
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 8f);
            sr.color = new Color(0.2f, 0.9f, 1f, pulse);
        }

        // Xoay nhẹ
        transform.Rotate(0, 0, 180f * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !collected)
        {
            CollectOrb();
        }
    }

    private void CollectOrb()
    {
        if (collected) return;
        collected = true;

        // Cộng EXP cho player
        PlayerController pc = target?.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.GainEXP(expAmount);
        }

        // Hiệu ứng âm thanh thu thập
        AudioManager.PlaySFX("achievement");

        SimpleObjectPool.Return("EXPOrb", gameObject);
    }

    /// <summary>
    /// Gọi hàm này để tạo các hạt EXP từ vị trí quái chết.
    /// orbCount: Số hạt rơi ra (mỗi hạt chứa expPerOrb EXP)
    /// </summary>
    public static void Spawn(Vector3 position, int totalExp, int orbCount = 5)
    {
        if (orbCount <= 0) orbCount = 1;
        int expPerOrb = Mathf.Max(1, totalExp / orbCount);
        int remainder = totalExp - expPerOrb * orbCount;

        for (int i = 0; i < orbCount; i++)
        {
            GameObject orb = SimpleObjectPool.Get("EXPOrb", () =>
            {
                GameObject newOrb = new GameObject($"EXPOrb");
                newOrb.SetActive(false);
                newOrb.AddComponent<EXPOrbDrop>();
                return newOrb;
            });

            orb.transform.position = position;
            orb.layer = LayerMask.NameToLayer("Default");

            EXPOrbDrop drop = orb.GetComponent<EXPOrbDrop>();
            drop.expAmount = expPerOrb + (i == 0 ? remainder : 0);
            
            orb.SetActive(true);
        }
    }

    /// <summary>
    /// Tạo sprite hình tròn đơn giản bằng code (không cần asset).
    /// </summary>
    private static Sprite CreateCircleSprite()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float center = size / 2f;
        float radius = size / 2f;

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist < radius * 0.5f)
                    tex.SetPixel(x, y, Color.white); // Lõi sáng
                else if (dist < radius)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 1f - (dist - radius * 0.5f) / (radius * 0.5f))); // Viền mờ
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
