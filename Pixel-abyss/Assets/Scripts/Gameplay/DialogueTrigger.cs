using UnityEngine;

/// <summary>
/// Component for world objects that trigger context-aware dialogues.
/// Attach to GameObjects with Collider2D (set as Trigger).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class DialogueTrigger : MonoBehaviour
{
    [Header("Dialogue Data")]
    [Tooltip("The dialogue ScriptableObject asset")]
    [SerializeField] private DialogueData dialogueData;

    [Header("Trigger Settings")]
    [Tooltip("Only trigger when player enters (OnTriggerEnter2D)")]
    [SerializeField] private bool triggerOnEnter = true;

    [Tooltip("Only trigger when player exits (OnTriggerExit2D)")]
    [SerializeField] private bool triggerOnExit = false;

    [Tooltip("Require specific tag (default: Player)")]
    [SerializeField] private string requiredTag = "Player";

    [Tooltip("Cooldown between triggers (seconds)")]
    [SerializeField] private float cooldownSeconds = 2f;

    [Header("Area Time Tracking")]
    [Tooltip("Track time spent in this area for dialogue conditions")]
    [SerializeField] private bool trackAreaTime = false;

    private float lastTriggerTime = -999f;
    private float areaEnterTime = -999f;
    private bool playerInArea = false;
    private float timeInArea = 0f;

    public float TimeInArea => timeInArea;

    void Start()
    {
        // Ensure collider is a trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            Debug.LogWarning($"DialogueTrigger on {gameObject.name}: Collider2D should be set as Trigger!", this);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggerOnEnter) return;
        if (!other.CompareTag(requiredTag)) return;
        if (dialogueData == null) return;

        // Cooldown check
        if (Time.time < lastTriggerTime + cooldownSeconds) return;

        playerInArea = true;
        areaEnterTime = Time.unscaledTime;

        TriggerDialogue();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;

        playerInArea = false;

        if (triggerOnExit)
        {
            if (dialogueData == null) return;
            if (Time.time < lastTriggerTime + cooldownSeconds) return;

            TriggerDialogue();
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!trackAreaTime || !playerInArea) return;
        if (!other.CompareTag(requiredTag)) return;
        if (DialogueManager.Instance == null) return;

        timeInArea = DialogueManager.Instance.GetTimeInArea(areaEnterTime);
    }

    private void TriggerDialogue()
    {
        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("DialogueManager not found! Dialogue will not play.", this);
            return;
        }

        // Use triggerId from dialogueData, or fallback to GameObject name
        string triggerId = string.IsNullOrEmpty(dialogueData.triggerId) 
            ? gameObject.name 
            : dialogueData.triggerId;

        DialogueManager.Instance.RequestDialogue(dialogueData, triggerId);
        lastTriggerTime = Time.time;
    }

    // Public method for manual triggering (e.g., from other scripts)
    public void ManualTrigger()
    {
        if (dialogueData == null) return;
        TriggerDialogue();
    }

    // Gizmo visualization in Scene view
    void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        
        if (col is BoxCollider2D boxCol)
        {
            Gizmos.DrawCube(transform.position + (Vector3)boxCol.offset, boxCol.size);
        }
        else if (col is CircleCollider2D circleCol)
        {
            Gizmos.DrawSphere(transform.position + (Vector3)circleCol.offset, circleCol.radius);
        }
        else if (col is CapsuleCollider2D capsuleCol)
        {
            Gizmos.DrawCube(transform.position + (Vector3)capsuleCol.offset, capsuleCol.size);
        }
    }
}
