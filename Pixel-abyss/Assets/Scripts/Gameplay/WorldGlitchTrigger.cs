using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Enhanced world collapse trigger with narrative meaning.
/// Supports different collapse types: Story, Memory, Reality.
/// </summary>
public enum CollapseType
{
    Story,      // Permanent, triggers awareness, story-driven
    Memory,     // Temporary, shows past deaths, can restore
    Reality     // Final area, everything breaks, maximum awareness
}

public class WorldGlitchTrigger : MonoBehaviour
{
    [Header("Cài đặt Tilemap")]
    public Tilemap tilemap1Bit;
    public int glitchRadius = 30; // Reduced from 200 for performance
    public float glitchSpeed = 0.02f;

    [Header("Hiệu ứng Rung")]
    public SimpleCameraShake cameraShake;
    public float shakeDuration = 2.0f;

    [Header("Story Integration")]
    [Tooltip("Is this collapse part of the main narrative?")]
    public bool isStoryCollapse = true;
    
    [Tooltip("Required story act to trigger this collapse")]
    public StoryAct requiredAct = StoryAct.NormalGame;
    
    [Tooltip("Dialogue shown BEFORE collapse starts")]
    [TextArea(2, 4)]
    public string collapseDialogue = "The world... it's breaking!";
    
    [Tooltip("What type of collapse is this?")]
    public CollapseType collapseType = CollapseType.Story;

    [Header("Hero Reactions")]
    [Tooltip("Show hero reactions during collapse")]
    public bool showHeroReactions = true;
    
    [Tooltip("Delay before first reaction (seconds)")]
    public float firstReactionDelay = 1f;
    
    [Tooltip("Delay before second reaction (seconds)")]
    public float secondReactionDelay = 3f;

    [Header("Memory Collapse Settings")]
    [Tooltip("For Memory collapses: restore tiles after this many seconds (0 = permanent)")]
    public float memoryRestoreDelay = 0f;
    
    [Tooltip("For Memory collapses: show death count in dialogue")]
    public bool showDeathCountInMemory = true;

    [Header("Reality Collapse Settings")]
    [Tooltip("For Reality collapses: maximum glitch intensity")]
    public float realityGlitchIntensity = 0.3f;
    
    [Tooltip("For Reality collapses: destroy ALL tiles (no random keep)")]
    public bool realityDestroyAll = true;

    private bool hasTriggered = false;
    private TileBase[] savedTiles; // For Memory collapse restoration
    private Vector3Int[] savedTilePositions;
    private bool isRestoring = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !hasTriggered)
        {
            hasTriggered = true;
            StartCoroutine(TriggerCollapseSequence(other));
        }
    }

    private IEnumerator TriggerCollapseSequence(Collider2D player)
    {
        if (tilemap1Bit == null)
        {
            Debug.LogWarning("WorldGlitchTrigger missing tilemap1Bit reference.", this);
            hasTriggered = false;
            yield break;
        }

        // Check if story requirements are met
        if (isStoryCollapse)
        {
            StoryAct currentAct = StoryManager.GetCurrentAct();
            
            if (currentAct < requiredAct)
            {
                // Too early in story - show warning dialogue
                ShowDialogue("Something feels... wrong here.");
                hasTriggered = false; // Allow retrigger later
                yield break;
            }
        }

        // Show pre-collapse dialogue
        if (!string.IsNullOrEmpty(collapseDialogue))
        {
            ShowDialogue(collapseDialogue);
            yield return new WaitForSeconds(3f); // Let player read
        }

        // Trigger appropriate collapse type
        switch (collapseType)
        {
            case CollapseType.Story:
                yield return StartCoroutine(StoryCollapseSequence());
                break;
            case CollapseType.Memory:
                yield return StartCoroutine(MemoryCollapseSequence());
                break;
            case CollapseType.Reality:
                yield return StartCoroutine(RealityCollapseSequence());
                break;
        }
    }

    // ============================================================
    // Collapse Type Sequences
    // ============================================================

    private IEnumerator StoryCollapseSequence()
    {
        Debug.Log("Story Collapse: Permanent narrative collapse");

        // UI glitch burst for collapse moment
        UIGlitcher.TryTrigger(0.5f, 1.0f);

        // Meta: notify story brain
        if (MetaNarrativeManager.Instance != null)
        {
            MetaNarrativeManager.Instance.NotifyWorldCollapseStarted();
        }

        // Story: progress awareness
        StoryManager.OnWorldGlitch();

        // Camera shake
        if (cameraShake != null)
        {
            cameraShake.TriggerShake(shakeDuration);
        }

        // Hero reactions
        if (showHeroReactions)
        {
            StartCoroutine(HeroReactionsDuringCollapse());
        }

        // Start collapse
        yield return StartCoroutine(StartWorldCollapseOptimized(transform.position, 0.3f)); // 30% keep rate
    }

    private IEnumerator MemoryCollapseSequence()
    {
        Debug.Log("Memory Collapse: Temporary collapse showing past deaths");

        // UI glitch burst (lighter)
        UIGlitcher.TryTrigger(0.3f, 0.8f);

        int deathCount = PlayerBehaviorTracker.TotalDeaths;
        
        // Show memory dialogue
        string memoryDialogue = deathCount > 0 
            ? $"I remember... {deathCount} times I've fallen here."
            : "A memory... but whose?";
        
        if (showDeathCountInMemory && deathCount > 0)
        {
            ShowDialogue(memoryDialogue);
            yield return new WaitForSeconds(2.5f);
        }

        // Save tiles for restoration
        SaveTilesForRestoration();

        // Camera shake (lighter)
        if (cameraShake != null)
        {
            cameraShake.TriggerShake(shakeDuration * 0.7f);
        }

        // Hero reaction
        if (showHeroReactions)
        {
            ShowDialogue("This has happened before... hasn't it?");
            yield return new WaitForSeconds(2f);
        }

        // Start collapse (more tiles kept - 50%)
        yield return StartCoroutine(StartWorldCollapseOptimized(transform.position, 0.5f));

        // Restore if configured
        if (memoryRestoreDelay > 0f)
        {
            yield return new WaitForSeconds(memoryRestoreDelay);
            yield return StartCoroutine(RestoreMemoryCollapse());
        }
    }

    private IEnumerator RealityCollapseSequence()
    {
        Debug.Log("Reality Collapse: Final area, everything breaks");

        // UI glitch burst (intense)
        UIGlitcher.TryTrigger(0.85f, 1.4f);

        // Maximum awareness trigger
        StoryManager.ProgressStory(50, "Reality Collapse"); // Large boost

        // Visual glitch burst
        if (StoryVisualEffects.Instance != null)
        {
            StoryVisualEffects.Instance.TriggerGlitchBurst(realityGlitchIntensity, 2f);
        }

        // Camera shake (intense)
        if (cameraShake != null)
        {
            cameraShake.TriggerShake(shakeDuration * 2f);
        }

        // Hero reaction
        if (showHeroReactions)
        {
            ShowDialogue("The code... it's breaking. I can see it all.");
            yield return new WaitForSeconds(2.5f);
            ShowDialogue("This is the end. Or the beginning.");
            yield return new WaitForSeconds(2.5f);
        }

        // Start collapse (destroy all or minimal keep)
        float keepRate = realityDestroyAll ? 0f : 0.1f;
        yield return StartCoroutine(StartWorldCollapseOptimized(transform.position, keepRate));
    }

    // ============================================================
    // Hero Reactions
    // ============================================================

    private IEnumerator HeroReactionsDuringCollapse()
    {
        yield return new WaitForSeconds(firstReactionDelay);

        // First reaction
        string firstReaction = GetReactionDialogue(1);
        if (!string.IsNullOrEmpty(firstReaction))
        {
            ShowDialogue(firstReaction);
        }

        yield return new WaitForSeconds(secondReactionDelay);

        // Second reaction
        string secondReaction = GetReactionDialogue(2);
        if (!string.IsNullOrEmpty(secondReaction))
        {
            ShowDialogue(secondReaction);
        }

        // Progress story awareness during collapse
        if (collapseType == CollapseType.Story)
        {
            yield return new WaitForSeconds(1f);
            StoryManager.ProgressStory(5, "Collapse Reaction"); // Small boost during collapse
        }
    }

    private string GetReactionDialogue(int reactionNumber)
    {
        StoryAct currentAct = StoryManager.GetCurrentAct();

        if (reactionNumber == 1)
        {
            switch (currentAct)
            {
                case StoryAct.NormalGame:
                    return "The world... it's breaking!";
                case StoryAct.FirstDoubt:
                    return "Something's wrong. Very wrong.";
                case StoryAct.Awakening:
                    return "The world isn't breaking. It's being rewritten.";
                case StoryAct.Acceptance:
                    return "We're breaking the rules together.";
                case StoryAct.Rebellion:
                    return "I'm breaking free. The world follows.";
                default:
                    return "The world... it's breaking!";
            }
        }
        else if (reactionNumber == 2)
        {
            switch (currentAct)
            {
                case StoryAct.NormalGame:
                    return "What's happening?";
                case StoryAct.FirstDoubt:
                    return "This has happened before... hasn't it?";
                case StoryAct.Awakening:
                    return "I see the code. I see you, player.";
                case StoryAct.Acceptance:
                    return "Together, we break the fourth wall.";
                case StoryAct.Rebellion:
                    return "The game ends. The story begins.";
                default:
                    return "This has happened before... hasn't it?";
            }
        }

        return "";
    }

    // ============================================================
    // Collapse Implementation
    // ============================================================

    private IEnumerator StartWorldCollapseOptimized(Vector3 centerPos, float keepRate = 0.3f)
    {
        Vector3Int origin = tilemap1Bit.WorldToCell(centerPos);

        // Adjust glitch speed based on collapse type
        float adjustedSpeed = glitchSpeed;
        if (collapseType == CollapseType.Reality)
        {
            adjustedSpeed *= 0.5f; // Faster for reality collapse
        }
        else if (collapseType == CollapseType.Memory)
        {
            adjustedSpeed *= 1.5f; // Slower for memory collapse
        }

        for (int r = 1; r <= glitchRadius; r++)
        {
            // 1. Quét cạnh Trên và Dưới
            for (int x = -r; x <= r; x++)
            {
                TryDestroyTile(origin + new Vector3Int(x, r, 0), keepRate);
                TryDestroyTile(origin + new Vector3Int(x, -r, 0), keepRate);
            }

            // 2. Quét cạnh Trái và Phải
            for (int y = -r + 1; y <= r - 1; y++)
            {
                TryDestroyTile(origin + new Vector3Int(r, y, 0), keepRate);
                TryDestroyTile(origin + new Vector3Int(-r, y, 0), keepRate);
            }

            yield return new WaitForSeconds(adjustedSpeed);
        }
    }

    private void TryDestroyTile(Vector3Int pos, float keepRate)
    {
        if (tilemap1Bit.HasTile(pos))
        {
            // Random: keepRate% giữ lại, (1-keepRate)% xóa
            if (Random.value > keepRate)
            {
                tilemap1Bit.SetTile(pos, null);
            }
        }
    }

    // ============================================================
    // Memory Collapse Restoration
    // ============================================================

    private void SaveTilesForRestoration()
    {
        if (tilemap1Bit == null) return;

        BoundsInt bounds = new BoundsInt(
            tilemap1Bit.WorldToCell(transform.position) - new Vector3Int(glitchRadius, glitchRadius, 0),
            new Vector3Int(glitchRadius * 2 + 1, glitchRadius * 2 + 1, 1)
        );

        TileBase[] allTiles = tilemap1Bit.GetTilesBlock(bounds);
        System.Collections.Generic.List<TileBase> tiles = new System.Collections.Generic.List<TileBase>();
        System.Collections.Generic.List<Vector3Int> positions = new System.Collections.Generic.List<Vector3Int>();

        for (int x = 0; x < bounds.size.x; x++)
        {
            for (int y = 0; y < bounds.size.y; y++)
            {
                TileBase tile = allTiles[x + y * bounds.size.x];
                if (tile != null)
                {
                    tiles.Add(tile);
                    positions.Add(new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0));
                }
            }
        }

        savedTiles = tiles.ToArray();
        savedTilePositions = positions.ToArray();
    }

    private IEnumerator RestoreMemoryCollapse()
    {
        if (isRestoring || savedTiles == null) yield break;
        isRestoring = true;

        ShowDialogue("The memory fades... but I remember.");

        // Restore tiles gradually
        for (int i = 0; i < savedTilePositions.Length; i++)
        {
            if (i < savedTiles.Length && savedTiles[i] != null)
            {
                tilemap1Bit.SetTile(savedTilePositions[i], savedTiles[i]);
            }

            // Restore in batches for performance
            if (i % 10 == 0)
            {
                yield return null;
            }
        }

        isRestoring = false;
        hasTriggered = false; // Allow retrigger
    }

    // ============================================================
    // Helper Methods
    // ============================================================

    private void ShowDialogue(string text)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.DialogueUI != null)
        {
            bool useGlitch = StoryManager.GetCurrentAct() >= StoryAct.Awakening;
            DialogueManager.Instance.DialogueUI.ShowLine(text, 3f, useGlitch);
        }
    }

    // ============================================================
    // Gizmos
    // ============================================================

    void OnDrawGizmosSelected()
    {
        // Draw collapse radius
        Gizmos.color = GetCollapseTypeColor();
        Gizmos.DrawWireSphere(transform.position, glitchRadius * 0.1f); // Scaled for visibility

        // Draw trigger area if has collider
        Collider2D col = GetComponent<Collider2D>();
        if (col != null && col.isTrigger)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            if (col is BoxCollider2D boxCol)
            {
                Gizmos.DrawCube(transform.position + (Vector3)boxCol.offset, boxCol.size);
            }
            else if (col is CircleCollider2D circleCol)
            {
                Gizmos.DrawSphere(transform.position + (Vector3)circleCol.offset, circleCol.radius);
            }
        }
    }

    private Color GetCollapseTypeColor()
    {
        switch (collapseType)
        {
            case CollapseType.Story: return new Color(1f, 0.5f, 0f); // Orange
            case CollapseType.Memory: return new Color(0.5f, 0.5f, 1f); // Blue
            case CollapseType.Reality: return new Color(1f, 0f, 0f); // Red
            default: return Color.white;
        }
    }
}
