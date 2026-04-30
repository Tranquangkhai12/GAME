using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Scene transition trigger. Place at the end of a level.
/// When the player enters, loads the specified next scene.
/// Supports both specific scene names and sequential level progression.
/// </summary>
public class LevelTransitionTrigger : MonoBehaviour
{
    [Header("Transition Settings")]
    [SerializeField] private string nextSceneName = "";
    [SerializeField] private bool useSequentialOrder = true;
    [SerializeField] private float transitionDelay = 0.1f;
    
    [Header("Visual")]
    [SerializeField] private Color gizmoColor = new Color(0f, 1f, 0.5f, 0.3f);

    private bool triggered = false;

    // Sequential level order
    private static readonly string[] LEVEL_ORDER = SceneIds.SequentialGameplayScenes;

    void Awake()
    {
        // Ensure we have a trigger collider
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
        {
            BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2f, 5f);
        }
        else
        {
            col.isTrigger = true;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;

        triggered = true;

        // Save progress
        GameDataManager.Save();

        string target = GetNextScene();
        if (!string.IsNullOrEmpty(target))
        {
            Debug.Log($"[LevelTransition] Loading: {target}");
            
            if (transitionDelay > 0f)
            {
                Invoke(nameof(DoTransition), transitionDelay);
            }
            else
            {
                DoTransition();
            }
        }
        else
        {
            Debug.LogWarning("[LevelTransition] No next scene found!");
            triggered = false;
        }
    }

    private void DoTransition()
    {
        StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        string target = GetNextScene();

        // Use async loading screen for smooth transition
        if (SceneTransitionEffect.Instance != null)
        {
            SceneTransitionEffect.Instance.LoadSceneWithScreen(target);
        }
        else
        {
            // Fallback to synchronous load
            SceneManager.LoadScene(target);
        }

        yield break;
    }

    private string GetNextScene()
    {
        // If specific scene name is set, use that
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            return nextSceneName;
        }

        // Auto-determine next scene from level order
        if (useSequentialOrder)
        {
            string currentScene = SceneManager.GetActiveScene().name;
            for (int i = 0; i < LEVEL_ORDER.Length - 1; i++)
            {
                if (LEVEL_ORDER[i] == currentScene)
                {
                    return LEVEL_ORDER[i + 1];
                }
            }

            // If we're on the last level, go to credits
            if (currentScene == LEVEL_ORDER[LEVEL_ORDER.Length - 1])
            {
                return SceneIds.Credits;
            }
        }

        return nextSceneName;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
        else
        {
            Gizmos.DrawCube(transform.position, new Vector3(2f, 5f, 0.1f));
        }

#if UNITY_EDITOR
        // Draw label
        string label = string.IsNullOrEmpty(nextSceneName) ? "→ Auto Next" : $"→ {nextSceneName}";
        UnityEditor.Handles.Label(transform.position + Vector3.up * 3f, label);
#endif
    }
}
