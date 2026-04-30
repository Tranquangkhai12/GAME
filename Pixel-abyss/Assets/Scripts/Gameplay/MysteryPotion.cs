using UnityEngine;

/// <summary>
/// Lọ thuốc Thần Bí rớt ra từ quái vật (Gacha).
/// Nổi bồng bềnh và nhấp nháy, khi chạm vào sẽ gọi StatusEffectManager.
/// </summary>
public class MysteryPotion : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bobHeight = 0.3f;
    
    [Header("Manual Setup (Kéo thả ảnh vào đây)")]
    [Tooltip("Kéo thả 8 kiểu lọ thuốc bạn muốn vào danh sách này trên Inspector")]
    [SerializeField] private Sprite[] possibleSprites;
    
    private Vector3 startPosition;
    private bool collected = false;
    private Renderer visualRenderer; // Dùng Renderer chung thay vì SpriteRenderer
    private SpriteRenderer sr;

    void Awake()
    {
        visualRenderer = GetComponent<Renderer>();
        sr = GetComponent<SpriteRenderer>();

        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.6f;
        }
        else
        {
            col.isTrigger = true;
        }

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f; 
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    public void Init(Vector3 pos)
    {
        transform.position = pos;
        startPosition = pos;
        collected = false;

        if (sr != null && possibleSprites != null && possibleSprites.Length > 0)
        {
            int randomIndex = Random.Range(0, possibleSprites.Length);
            sr.sprite = possibleSprites[randomIndex];
            sr.color = Color.white;
        }
    }

    void Update()
    {
        if (collected) return;

        // Bob up and down (lững lờ trôi)
        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);

        // Nhấp nháy màu để biểu thị tính chất "Thần Bí"
        if (visualRenderer != null && visualRenderer.material != null && (possibleSprites == null || possibleSprites.Length == 0))
        {
            // Chỉ nhấp nháy màu tím nếu KHÔNG thiết lập ảnh manual (dùng ảnh trắng mặc định)
            visualRenderer.material.color = Color.Lerp(
                Color.white, 
                new Color(1f, 0.5f, 1f), 
                Mathf.PingPong(Time.time * 2f, 1f)
            );
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (!other.CompareTag("Player")) return;

        collected = true;

        // Âm thanh
        AudioManager.PlaySFX("achievement");
        
        // Gọi Vòng quay nhân phẩm
        if (StatusEffectManager.Instance != null)
        {
            StatusEffectManager.Instance.RollRandomPotion();
        }
        else
        {
            Debug.LogWarning("[MysteryPotion] Thiếu StatusEffectManager trên Player. Hiệu ứng không được áp dụng.");
        }

        // Particle effect
        ParticleEffectsManager.SpawnCollectEffect(transform.position);

        SimpleObjectPool.Return("MysteryPotion", gameObject);
    }

    /// <summary>
    /// Tạo một Lọ Thuốc tại vị trí chỉ định. 
    /// Dùng Sprite 2D (phù hợp game 2D) thay vì 3D Sphere.
    /// </summary>
    public static GameObject Spawn(Vector3 position)
    {
        GameObject obj = SimpleObjectPool.Get("MysteryPotion", () =>
        {
            // 1. Thử load Prefab từ thư mục Resources
            GameObject prefab = Resources.Load<GameObject>("MysteryPotion");
            if (prefab != null)
            {
                GameObject inst = Object.Instantiate(prefab);
                inst.SetActive(false); // Ngăn Awake/Start chạy sớm
                return inst;
            }

            // 2. Fallback: tạo GameObject 2D thuần code
            GameObject newObj = new GameObject("MysteryPotion_Drop");
            newObj.SetActive(false); // Ngăn Awake/Start chạy sớm
            newObj.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

            // Tạo SpriteRenderer
            SpriteRenderer sr = newObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            // Thử load tất cả hình ảnh các lọ thuốc từ Resources
            Sprite[] potionSprites = Resources.LoadAll<Sprite>("Potions/MysteryPotions");

            if (potionSprites != null && potionSprites.Length > 0)
            {
                // Chọn ngẫu nhiên 1 kiểu lọ thuốc từ danh sách
                int randomIndex = Random.Range(0, potionSprites.Length);
                sr.sprite = potionSprites[randomIndex];
                sr.color = Color.white; 
                newObj.transform.localScale = new Vector3(0.5f, 0.5f, 1f); // Giảm kích thước xuống khoảng 1/4 người chơi
            }
            else
            {
                // Fallback: nếu không tìm thấy file ảnh, vẫn vẽ hình tròn
                sr.sprite = MakeCircleSprite();
                sr.color = new Color(0.9f, 0.3f, 1f); // Tím sáng dễ nhìn
            }
            
            // Thêm MysteryPotion script
            newObj.AddComponent<MysteryPotion>();

            return newObj;
        });

        // Initialize and setup the pooled object
        MysteryPotion potion = obj.GetComponent<MysteryPotion>();
        if (potion != null)
        {
            potion.Init(position);
        }
        else
        {
            obj.transform.position = position;
        }
        
        obj.SetActive(true);
        return obj;
    }

    /// <summary>
    /// Tạo một Sprite hình tròn đơn giản bằng code (không cần asset ngoài).
    /// </summary>
    private static Sprite MakeCircleSprite()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float center = size / 2f;
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (dist < radius)
                    tex.SetPixel(x, y, Color.white);
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
