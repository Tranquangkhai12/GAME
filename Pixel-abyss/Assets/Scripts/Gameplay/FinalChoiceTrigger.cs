using System.Collections;
using UnityEngine;

/// <summary>
/// Trigger for the final choice area.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class FinalChoiceTrigger : MonoBehaviour
{
    [SerializeField] private bool onlyOnce = true;
    [SerializeField] private string requiredTag = "Player";

    [Header("Dialogue Before Choice")]
    [SerializeField] private DialogueData preChoiceDialogue;
    [SerializeField] private float dialogueDelay = 0.2f;

    private bool hasTriggered = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (onlyOnce && hasTriggered) return;
        if (!other.CompareTag(requiredTag)) return;

        hasTriggered = true;
        StartCoroutine(TriggerSequence());
    }

    private IEnumerator TriggerSequence()
    {
        if (preChoiceDialogue != null && DialogueManager.Instance != null)
        {
            string triggerId = string.IsNullOrEmpty(preChoiceDialogue.triggerId) ? "final_choice_pre" : preChoiceDialogue.triggerId;
            DialogueManager.Instance.RequestDialogue(preChoiceDialogue, triggerId);
        }

        if (dialogueDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(dialogueDelay);
        }

        // Avoid overlapping the final choice UI with an active dialogue line.
        float timeout = Time.unscaledTime + 10f;
        while (DialogueManager.Instance != null &&
               DialogueManager.Instance.DialogueUI != null &&
               DialogueManager.Instance.DialogueUI.IsShowing &&
               Time.unscaledTime < timeout)
        {
            yield return null;
        }

        if (EndingManager.Instance != null && !EndingManager.Instance.TriggerFinalChoice())
        {
            hasTriggered = false;
        }
    }
}
