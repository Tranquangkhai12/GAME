using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Checkpoint & respawn system for Pixel Abyss.
/// Saves player position at checkpoints and handles respawn on death.
/// </summary>
public class CheckpointSystem : MonoBehaviour
{
    public static CheckpointSystem Instance { get; private set; }

    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 0.8f;
    [SerializeField] private float respawnFadeDuration = 0.2f;

    // Current checkpoint data
    private Vector3 checkpointPosition;
    private string checkpointScene;
    private bool hasCheckpoint = false;

    // Default spawn per scene (set by SpawnPoint objects)
    private Vector3 defaultSpawnPosition = new Vector3(0f, 2f, 0f);

    // Bootstrap removed — now handled by GameCoreBootstrapper

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // GameCoreBootstrapper handles DontDestroyOnLoad

        SceneManager.sceneLoaded += OnSceneLoaded;
        LoadCheckpoint();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Find default spawn point in new scene
        GameObject spawnPoint = GameObject.Find("SpawnPoint");
        if (spawnPoint != null)
        {
            defaultSpawnPosition = spawnPoint.transform.position;
        }
        else
        {
            defaultSpawnPosition = new Vector3(0f, 2f, 0f); // Fallback
        }

        // Auto move player if they just transitioned scenes
        // Only if they already have an active player instance and aren't respawning
        PlayerController player = GameObject.FindWithTag("Player")?.GetComponent<PlayerController>();
        if (player != null && !player.IsDead)
        {
            // If they have a valid checkpoint for this exact scene, use it
            // Otherwise use the scene's default spawn point
            if (hasCheckpoint && checkpointScene == scene.name)
            {
                player.transform.position = checkpointPosition;
            }
            else
            {
                player.transform.position = defaultSpawnPosition;
            }
        }
    }

    // ============================================================
    // Public API
    // ============================================================

    /// <summary>
    /// Set a new checkpoint.
    /// </summary>
    public void SetCheckpoint(Vector3 position)
    {
        checkpointPosition = position;
        checkpointScene = SceneManager.GetActiveScene().name;
        hasCheckpoint = true;

        SaveCheckpoint();

        // Optional: Show UI hint
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine("Checkpoint Reached", 2f, false);
        }

        // Optional: Play SFX
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFXByName("checkpoint");
        }
    }

    /// <summary>
    /// Triggered by PlayerController when health reaches 0.
    /// </summary>
    public void TriggerRespawn(PlayerController player)
    {
        StartCoroutine(RespawnRoutine(player));
    }

    /// <summary>
    /// Force a respawn sequence, optionally from an external source (like a hazard).
    /// </summary>
    public void ForceRespawn()
    {
        PlayerController player = GameObject.FindWithTag("Player")?.GetComponent<PlayerController>();
        if (player != null)
        {
            StartCoroutine(RespawnRoutine(player));
        }
    }

    private IEnumerator RespawnRoutine(PlayerController player)
    {
        // Brief wait for death animation
        yield return new WaitForSeconds(respawnDelay);

        // Record stats first
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.RecordDeath();
        if (StoryManager.Instance != null)
            StoryManager.OnPlayerDeath();
        if (StatusEffectManager.Instance != null)
            StatusEffectManager.Instance.ClearAllEffects();

        // Check if we need to load a different scene
        if (hasCheckpoint && checkpointScene != SceneManager.GetActiveScene().name)
        {
            player.ResetPlayer();
            if (SceneTransitionEffect.Instance != null)
                SceneTransitionEffect.Instance.LoadSceneWithScreen(checkpointScene);
            else
                SceneManager.LoadScene(checkpointScene);
            yield break;
        }

        // Same scene — quick fade respawn
        if (SceneTransitionEffect.Instance != null)
        {
            SceneTransitionEffect.Instance.FadeOut(respawnFadeDuration);
            yield return new WaitForSeconds(respawnFadeDuration + 0.05f);
        }

        // Reset player
        player.ResetPlayer();

        // Move to correct position
        if (hasCheckpoint)
            player.transform.position = checkpointPosition;
        else
            player.transform.position = defaultSpawnPosition;

        // Ensure physics resolve before fading in
        yield return new WaitForFixedUpdate();

        // Fade in
        if (SceneTransitionEffect.Instance != null)
            SceneTransitionEffect.Instance.FadeIn(respawnFadeDuration);
    }

    // ============================================================
    // Save/Load
    // ============================================================

    private const string PREF_HAS_CP = "PA_CP_HAS";
    private const string PREF_CP_X = "PA_CP_X";
    private const string PREF_CP_Y = "PA_CP_Y";
    private const string PREF_CP_Z = "PA_CP_Z";
    private const string PREF_CP_SCENE = "PA_CP_SCENE";

    private void SaveCheckpoint()
    {
        PlayerPrefs.SetInt(PREF_HAS_CP, hasCheckpoint ? 1 : 0);
        PlayerPrefs.SetFloat(PREF_CP_X, checkpointPosition.x);
        PlayerPrefs.SetFloat(PREF_CP_Y, checkpointPosition.y);
        PlayerPrefs.SetFloat(PREF_CP_Z, checkpointPosition.z);
        PlayerPrefs.SetString(PREF_CP_SCENE, checkpointScene);
        PlayerPrefs.Save();
    }

    private void LoadCheckpoint()
    {
        hasCheckpoint = PlayerPrefs.GetInt(PREF_HAS_CP, 0) == 1;
        if (hasCheckpoint)
        {
            checkpointPosition = new Vector3(
                PlayerPrefs.GetFloat(PREF_CP_X, 0f),
                PlayerPrefs.GetFloat(PREF_CP_Y, 0f),
                PlayerPrefs.GetFloat(PREF_CP_Z, 0f)
            );
            checkpointScene = PlayerPrefs.GetString(PREF_CP_SCENE, SceneManager.GetActiveScene().name);
        }
    }

    public void ClearCheckpoint()
    {
        hasCheckpoint = false;
        PlayerPrefs.DeleteKey(PREF_HAS_CP);
        PlayerPrefs.DeleteKey(PREF_CP_X);
        PlayerPrefs.DeleteKey(PREF_CP_Y);
        PlayerPrefs.DeleteKey(PREF_CP_Z);
        PlayerPrefs.DeleteKey(PREF_CP_SCENE);
        PlayerPrefs.Save();
    }

    // Support dev operations
    public void ForceTeleportToCheckpoint()
    {
        if (hasCheckpoint)
        {
            PlayerController player = GameObject.FindWithTag("Player")?.GetComponent<PlayerController>();
            if (player != null)
            {
                if (checkpointScene != SceneManager.GetActiveScene().name)
                {
                    SceneManager.LoadScene(checkpointScene);
                }
                else
                {
                    player.transform.position = checkpointPosition;
                }
            }
        }
    }
}
