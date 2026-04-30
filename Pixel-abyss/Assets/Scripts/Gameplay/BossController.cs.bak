using UnityEngine;
using System.Collections;

/// <summary>
/// Boss enemy controller for Pixel Abyss.
/// Multi-phase boss fights with awareness integration and unique attack patterns.
/// </summary>
public class BossController : MonoBehaviour
{
    public enum BossType
    {
        ForestGuardian,   // Level 05 - slow, heavy hits
        AbyssWraith       // Level 09 - fast, teleporting
    }

    [Header("Boss Settings")]
    [SerializeField] private BossType bossType = BossType.ForestGuardian;
    [SerializeField] private string bossName = "Forest Guardian";
    [SerializeField] private int maxHealth = 500;
    [SerializeField] private int contactDamage = 25;
    [SerializeField] private float contactDamageCooldown = 0.75f;
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float attackRange = 3f;
    [SerializeField] protected float moveSpeed = 3f;

    [Header("Phase Thresholds (HP %)")]
    [SerializeField] private float phase2Threshold = 0.6f;
    [SerializeField] private float phase3Threshold = 0.3f;

    [Header("Attack Settings")]
    [SerializeField] private float attackCooldown = 2f;
    [SerializeField] private int attackDamage = 20;
    [SerializeField] protected float chargeSpeed = 8f;
    [SerializeField] private float chargeDuration = 0.5f;

    [Header("Awareness Integration")]
    [SerializeField] private int awarenessOnDefeat = 15;

    // Runtime state
    private int currentHealth;
    protected int currentPhase = 1;
    private bool isDead = false;
    private bool isAttacking = false;
    private bool isFacingRight = false;
    protected float attackTimer;
    private float lastContactDamageTime = -999f;
    protected Transform playerTransform;
    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer spriteRenderer;

    // Boss health bar
    private HealthBarUI bossHealthBar;

    public float HealthPercent => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    public string BossName => bossName;
    public bool IsDead => isDead;

    protected virtual void Start()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 4f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.color = new Color(0.8f, 0.2f, 0.2f);
        }

        // Ensure collider
        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 2f);
        }

        // Set tag và layer tự động để kiếm chém trúng
        gameObject.tag = "Enemy";
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer > -1) gameObject.layer = enemyLayer;

        // Scale up for boss feel
        if (transform.localScale.x < 1.5f)
        {
            transform.localScale = new Vector3(2f, 2f, 1f);
        }

        // Find player
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) playerTransform = player.transform;

        attackTimer = attackCooldown;

        // Show boss intro dialogue
        ShowBossDialogue();
    }

    protected virtual void Update()
    {
        if (isDead || isAttacking) return;

        // Try to find player if lost
        if (playerTransform == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) playerTransform = player.transform;
            else return;
        }

        float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        // Face player
        FaceTarget(playerTransform.position);

        // Attack cooldown
        attackTimer -= Time.deltaTime;

        if (distToPlayer <= attackRange && attackTimer <= 0f)
        {
            // Attack
            StartCoroutine(PerformAttack());
        }
        else if (distToPlayer <= detectionRange && distToPlayer > attackRange)
        {
            // Chase player
            MoveTowards(playerTransform.position);
        }
        else
        {
            // Idle
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    protected void MoveTowards(Vector3 target)
    {
        float speed = moveSpeed * (currentPhase >= 2 ? 1.3f : 1f);
        float direction = target.x > transform.position.x ? 1f : -1f;
        if (rb != null) rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);

        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(speed));
    }

    protected void FaceTarget(Vector3 target)
    {
        bool shouldFaceRight = target.x > transform.position.x;
        if (shouldFaceRight != isFacingRight)
        {
            isFacingRight = shouldFaceRight;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (isFacingRight ? 1f : -1f);
            transform.localScale = scale;
        }
    }

    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown * (currentPhase >= 3 ? 0.6f : 1f);

        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        // Choose attack based on phase and boss type
        int attackType = currentPhase >= 2 ? Random.Range(0, 3) : Random.Range(0, 2);

        switch (attackType)
        {
            case 0: yield return StartCoroutine(MeleeAttack()); break;
            case 1: yield return StartCoroutine(ChargeAttack()); break;
            case 2: yield return StartCoroutine(GroundSlamAttack()); break;
        }

        isAttacking = false;
    }

    protected IEnumerator MeleeAttack()
    {
        if (anim != null) anim.SetTrigger("Attack");
        AudioManager.PlaySFX("attack");

        yield return new WaitForSeconds(0.3f);

        // Damage player if in range
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= attackRange * 1.2f)
            {
                PlayerController pc = playerTransform.GetComponent<PlayerController>();
                if (pc != null) pc.TakeDamage(attackDamage, transform);
            }
        }

        yield return new WaitForSeconds(0.3f);
    }

    protected IEnumerator ChargeAttack()
    {
        // Warn with color flash
        if (spriteRenderer != null) spriteRenderer.color = Color.yellow;
        yield return new WaitForSeconds(0.5f);
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.8f, 0.2f, 0.2f);

        // Charge towards player
        if (playerTransform != null)
        {
            float direction = playerTransform.position.x > transform.position.x ? 1f : -1f;
            float speed = chargeSpeed * (currentPhase >= 3 ? 1.5f : 1f);

            float elapsed = 0f;
            while (elapsed < chargeDuration)
            {
                if (rb != null) rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        yield return new WaitForSeconds(0.5f);
    }

    protected IEnumerator GroundSlamAttack()
    {
        // Jump up
        if (rb != null) rb.linearVelocity = new Vector2(0f, 15f);
        yield return new WaitForSeconds(0.5f);

        // Slam down
        if (rb != null) rb.linearVelocity = new Vector2(0f, -25f);
        yield return new WaitForSeconds(0.3f);

        // Camera shake on impact
        SimpleCameraShake shaker = Camera.main?.GetComponent<SimpleCameraShake>();
        if (shaker != null) shaker.TriggerShake(0.5f);

        AudioManager.PlaySFX("attack");

        // Damage nearby player
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= attackRange * 2f)
            {
                PlayerController pc = playerTransform.GetComponent<PlayerController>();
                if (pc != null) pc.TakeDamage(attackDamage * 2, transform);
            }
        }

        yield return new WaitForSeconds(0.8f);
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        AudioManager.PlaySFX("enemyhurt");

        // Flash red
        StartCoroutine(DamageFlash());

        // Spawn hit particles
        ParticleEffectsManager.SpawnHitEffect(transform.position);

        // Check phase transition
        float hpPercent = HealthPercent;
        if (hpPercent <= phase3Threshold && currentPhase < 3)
        {
            currentPhase = 3;
            OnPhaseChanged(3);
        }
        else if (hpPercent <= phase2Threshold && currentPhase < 2)
        {
            currentPhase = 2;
            OnPhaseChanged(2);
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private IEnumerator DamageFlash()
    {
        if (spriteRenderer != null)
        {
            Color orig = spriteRenderer.color;
            spriteRenderer.color = Color.white;
            yield return new WaitForSeconds(0.1f);
            spriteRenderer.color = orig;
        }
    }

    private void OnPhaseChanged(int newPhase)
    {
        Debug.Log($"[Boss] {bossName} entered Phase {newPhase}!");

        // Camera shake on phase transition
        SimpleCameraShake shaker = Camera.main?.GetComponent<SimpleCameraShake>();
        if (shaker != null) shaker.TriggerShake(0.5f);

        // Phase dialogue
        string dialogue = GetPhaseDialogue(newPhase);
        if (!string.IsNullOrEmpty(dialogue) && DialogueManager.Instance?.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 3f, true);
        }

        // Visual intensity
        if (spriteRenderer != null)
        {
            spriteRenderer.color = newPhase >= 3 ? new Color(1f, 0.1f, 0.1f) : new Color(0.9f, 0.4f, 0.1f);
        }

        // Glitch burst on phase change
        StoryVisualEffects vfx = Object.FindAnyObjectByType<StoryVisualEffects>();
        if (vfx != null) vfx.TriggerGlitchBurst(0.8f, 1f);
    }

    private void Die()
    {
        isDead = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (anim != null) anim.SetTrigger("Death");

        // --- GAME FEEL MẠNH CHO BOSS CHẾT ---
        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.HitStop(0.15f); // Khựng khung hình siêu lâu
            GameFeelManager.Instance.ShakeScreen(0.5f, 1.5f); // Rung màn hình cực mạnh
        }

        // Awareness reward
        StoryManager.ProgressStory(awarenessOnDefeat, "boss_defeat");

        // EXP reward — Boss cho gấp 10 lần quái thường
        EXPOrbDrop.Spawn(transform.position, 500, 15);

        // Achievement
        AchievementSystem.Unlock("boss_slayer");

        // Death particles
        ParticleEffectsManager.SpawnDeathEffect(transform.position);

        // Boss defeat dialogue
        string defeatDialogue = GetDefeatDialogue();
        if (!string.IsNullOrEmpty(defeatDialogue) && DialogueManager.Instance?.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(defeatDialogue, 4f, true);
        }

        // Disable collision
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Destroy after delay
        Destroy(gameObject, 3f);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead) return;
        if (collision.gameObject.CompareTag("Player"))
        {
            if (Time.time < lastContactDamageTime + contactDamageCooldown) return;

            PlayerController pc = collision.gameObject.GetComponent<PlayerController>();
            if (pc != null)
            {
                pc.TakeDamage(contactDamage, transform);
                lastContactDamageTime = Time.time;
            }
        }
    }

    private void ShowBossDialogue()
    {
        int awareness = StoryManager.GetAwarenessLevel();
        string dialogue;

        if (awareness >= 76)
        {
            dialogue = bossType == BossType.AbyssWraith
                ? "The final guardian... just more code standing between us and the truth."
                : "Another boss fight. The developers really love their patterns.";
        }
        else if (awareness >= 51)
        {
            dialogue = "Something powerful blocks the way. But who placed it here?";
        }
        else
        {
            dialogue = $"A powerful {bossName} blocks your path!";
        }

        if (DialogueManager.Instance?.DialogueUI != null)
        {
            DialogueManager.Instance.DialogueUI.ShowLine(dialogue, 3.5f, awareness >= 51);
        }
    }

    private string GetPhaseDialogue(int phase)
    {
        int awareness = StoryManager.GetAwarenessLevel();

        if (phase == 2)
        {
            if (awareness >= 76) return "It's getting desperate. The algorithm is adjusting.";
            return $"{bossName} grows more aggressive!";
        }
        else if (phase == 3)
        {
            if (awareness >= 76) return "Final phase. The code is breaking. Keep going!";
            return $"{bossName} is enraged!";
        }
        return "";
    }

    private string GetDefeatDialogue()
    {
        int awareness = StoryManager.GetAwarenessLevel();

        if (awareness >= 76)
        {
            return bossType == BossType.AbyssWraith
                ? "The last barrier falls. The truth lies beyond."
                : "Another guardian destroyed. Were they trying to protect us... or stop us?";
        }
        return $"{bossName} has been defeated!";
    }

    void OnDrawGizmosSelected()
    {
        // Detection range
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Attack range
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
