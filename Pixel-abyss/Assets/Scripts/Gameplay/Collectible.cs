using UnityEngine;

/// <summary>
/// Collectible items for Pixel Abyss.
/// Health orbs, awareness fragments, and story items.
/// </summary>
public class Collectible : MonoBehaviour
{
    public enum CollectibleType
    {
        HealthOrb,          // Restore health
        AwarenessFragment,  // Increase awareness
        StoryFragment       // Unlock lore/dialogue
    }

    [Header("Collectible Settings")]
    [SerializeField] private CollectibleType type = CollectibleType.HealthOrb;
    [SerializeField] private int value = 25;
    [SerializeField] private string storyDialogue = "";
    [SerializeField] private float storyDialogueDuration = 3.5f;

    [Header("Visual")]
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bobHeight = 0.3f;
    [SerializeField] private float rotateSpeed = 90f;

    private Vector3 startPosition;
    private bool collected = false;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        startPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Auto-create sprite if missing
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = 5;
        }

        // Removed hardcoded color overrides so custom sprites display their original colors.

        // Ensure trigger collider
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.5f;
        }
        else
        {
            col.isTrigger = true;
        }

        // Scale
        if (transform.localScale == Vector3.one)
        {
            transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        }
    }

    void Update()
    {
        if (collected) return;

        // Bob up and down
        float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);

        // Gentle rotation for awareness fragments
        if (type == CollectibleType.AwarenessFragment)
        {
            transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (!other.CompareTag("Player")) return;

        collected = true;
        Collect(other.gameObject);
    }

    private void Collect(GameObject player)
    {
        switch (type)
        {
            case CollectibleType.HealthOrb:
                CollectHealth(player);
                break;
            case CollectibleType.AwarenessFragment:
                CollectAwareness();
                break;
            case CollectibleType.StoryFragment:
                CollectStory();
                break;
        }

        // Audio feedback
        AudioManager.PlaySFX("achievement");

        // Particle effect
        ParticleEffectsManager.SpawnCollectEffect(transform.position);

        // Destroy
        Destroy(gameObject);
    }

    private void CollectHealth(GameObject player)
    {
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.Heal(value);
        }
    }

    private void CollectAwareness()
    {
        StoryManager.ProgressStory(value, "awareness_fragment");

        // Meta-dialogue about awareness
        int awareness = StoryManager.GetAwarenessLevel();
        if (awareness >= 51 && DialogueManager.Instance?.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(
                "Another fragment of truth. The picture becomes clearer.", 2.5f, true);
        }
    }

    private void CollectStory()
    {
        if (!string.IsNullOrEmpty(storyDialogue) && DialogueManager.Instance?.DialogueUI != null)
        {
            bool useGlitch = StoryManager.GetAwarenessLevel() >= 51;
            DialogueManager.Instance.DialogueUI.ShowLine(storyDialogue, storyDialogueDuration, useGlitch);
        }

        AchievementSystem.Unlock("lore_hunter");
    }

    void OnDrawGizmos()
    {
        switch (type)
        {
            case CollectibleType.HealthOrb:
                Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.5f);
                break;
            case CollectibleType.AwarenessFragment:
                Gizmos.color = new Color(0.5f, 0.2f, 1f, 0.5f);
                break;
            case CollectibleType.StoryFragment:
                Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
                break;
        }
        Gizmos.DrawSphere(transform.position, 0.3f);

#if UNITY_EDITOR
        string label = type.ToString();
        if (type == CollectibleType.HealthOrb) label = $"♥ +{value}";
        else if (type == CollectibleType.AwarenessFragment) label = $"◆ +{value}";
        else label = "📜 Story";
        UnityEditor.Handles.Label(transform.position + Vector3.up, label);
#endif
    }
}
