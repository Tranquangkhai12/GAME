using UnityEngine;

/// <summary>
/// Trigger for area completion. Unlocks "speedrunner" if completed fast enough.
/// </summary>
public class AreaCompletionTrigger : MonoBehaviour
{
    [SerializeField] private float speedrunTimeSeconds = 120f;
    [SerializeField] private string achievementId = "speedrunner";
    [SerializeField] private bool onlyOnce = true;

    private bool hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (onlyOnce && hasTriggered) return;
        if (!other.CompareTag("Player")) return;

        hasTriggered = true;

        float elapsed = Time.timeSinceLevelLoad;
        if (elapsed <= speedrunTimeSeconds)
        {
            AchievementSystem.Unlock(achievementId);
        }
    }
}
