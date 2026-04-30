using UnityEngine;

/// <summary>
/// Environmental hazards for Pixel Abyss.
/// Spikes, void pits, poison zones, and instant-death kill zones.
/// </summary>
public class HazardZone : MonoBehaviour
{
    public enum HazardType
    {
        Spikes,         // Contact damage, pushback
        KillZone,       // Instant death (bottomless pit)
        PoisonZone,     // Continuous damage while inside
        FireZone        // Periodic damage bursts
    }

    [Header("Hazard Settings")]
    [SerializeField] private HazardType hazardType = HazardType.Spikes;
    [SerializeField] private int damage = 20;
    [SerializeField] private float damageCooldown = 0.8f; // Trừ máu liên tục mỗi 0.8s
    
    [Header("Visual")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.2f, 0.2f, 0.3f);

    private float lastDamageTime = -999f;

    void Start()
    {
        // Ensure trigger collider
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            if (hazardType == HazardType.KillZone)
            {
                box.size = new Vector2(100f, 2f);
            }
            else
            {
                box.size = new Vector2(2f, 0.5f);
            }
        }
        else
        {
            col.isTrigger = true;
        }

        // Auto-color sprite
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            switch (hazardType)
            {
                case HazardType.Spikes: 
                    sr.color = Color.white; 
                    // Tự động load lưới chông nếu chưa có hình
                    if (sr.sprite == null) 
                    {
                        // Sẽ để trống cho user kéo thả hình Whisk vào editor
                    }
                    break;
                case HazardType.PoisonZone: sr.color = new Color(0.2f, 0.6f, 0.1f, 0.5f); break;
                case HazardType.FireZone: sr.color = new Color(0.9f, 0.3f, 0.1f, 0.5f); break;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        switch (hazardType)
        {
            case HazardType.KillZone:
                // Instant death
                PlayerController pc = other.GetComponent<PlayerController>();
                if (pc != null) pc.TakeDamage(9999, transform);
                break;

            case HazardType.Spikes:
            case HazardType.PoisonZone:
            case HazardType.FireZone:
                ApplyDamage(other.gameObject);
                break;
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Continuous damage for poison/fire/spikes
        if (hazardType == HazardType.PoisonZone || hazardType == HazardType.FireZone || hazardType == HazardType.Spikes)
        {
            ApplyDamage(other.gameObject);
        }
    }

    private void ApplyDamage(GameObject player)
    {
        if (Time.time - lastDamageTime < damageCooldown) return;
        lastDamageTime = Time.time;

        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null)
        {
            // Sẽ nhận sát thương và tự động bật lùi (Knockback) nhờ hệ thống mới của PlayerController
            pc.TakeDamage(damage, transform);
        }
    }

    void OnDrawGizmos()
    {
        Color color;
        string label;
        switch (hazardType)
        {
            case HazardType.Spikes:
                color = new Color(0.7f, 0.7f, 0.7f, 0.4f);
                label = "▲ Spikes";
                break;
            case HazardType.KillZone:
                color = new Color(1f, 0f, 0f, 0.3f);
                label = "☠ Kill Zone";
                break;
            case HazardType.PoisonZone:
                color = new Color(0.2f, 0.8f, 0.1f, 0.3f);
                label = "☣ Poison";
                break;
            case HazardType.FireZone:
                color = new Color(1f, 0.4f, 0.1f, 0.3f);
                label = "🔥 Fire";
                break;
            default:
                color = gizmoColor;
                label = "Hazard";
                break;
        }

        Gizmos.color = color;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
        else
        {
            Gizmos.DrawCube(transform.position, new Vector3(2f, 0.5f, 0.1f));
        }

#if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up, label);
#endif
    }
}
