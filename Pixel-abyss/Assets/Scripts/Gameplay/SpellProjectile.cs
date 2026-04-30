using UnityEngine;

/// <summary>
/// Spell projectile behavior. Moves forward, damages enemies, and self-destructs.
/// Used by PlayerController.CastSpell() via spellPrefab.
/// </summary>
public class SpellProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private int damage = 15;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private LayerMask enemyLayers;

    private Rigidbody2D rb;
    private float direction = 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (GetComponent<Collider2D>() == null)
        {
            CircleCollider2D col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.15f;
            col.isTrigger = true;
        }

        if (GetComponent<SpriteRenderer>() == null)
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.3f, 0.8f, 1f, 0.9f); // Cyan glow
            sr.sortingOrder = 5;
        }
    }

    void Start()
    {
        // Determine direction from parent scale (player flips via localScale.x)
        if (transform.lossyScale.x < 0) direction = -1f;
        
        // Detach from parent
        transform.SetParent(null);

        Destroy(gameObject, lifetime);
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(direction * speed, 0f);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Hit enemy
        EnemyController enemy = other.GetComponent<EnemyController>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage, transform, 0.5f); // Văng cực nhẹ
            AudioManager.PlaySFX("enemyhurt");
            
            // --- GAME FEEL JUICE cho Phép thuật ---
            if (GameFeelManager.Instance != null)
            {
                GameFeelManager.Instance.HitStop(0.02f); 
                GameFeelManager.Instance.ShakeScreen(0.08f, 0.1f); 
            }
            ParticleEffectsManager.SpawnHitEffect(enemy.transform.position);

            Destroy(gameObject);
            return;
        }

        // Hit ground/walls (but not player or triggers)
        if (!other.CompareTag("Player") && !other.isTrigger)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Create a spell prefab at runtime if none exists.
    /// Called by PlayerController as a fallback.
    /// </summary>
    public static GameObject CreateRuntimePrefab()
    {
        GameObject prefab = new GameObject("SpellProjectile_Prefab");
        SpellProjectile spell = prefab.AddComponent<SpellProjectile>();
        prefab.SetActive(false); // Hide template
        return prefab;
    }
}
