using UnityEngine;
using System.Collections;
using System;

public class EnemyController : MonoBehaviour
{
    [Header("1. CHỈ SỐ")]
    public float moveSpeed = 2f;
    public int maxHealth = 100;
    public int damageToPlayer = 20;
    public float attackCooldown = 1.5f;
    public float attackRange = 3.5f; // Tầm đánh (đã tăng lên để dễ trúng)
    public int expReward = 50; // Lượng điểm kinh nghiệm rớt ra khi chết
    private int currentHealth;

    [Header("2. CẢM BIẾN")]
    public Transform groundCheck;
    public Transform wallCheck;
    public float checkRadius = 0.4f;
    public LayerMask terrainLayer;
    public LayerMask enemyLayer; // ✅ ADD: layer của enemy

    private Rigidbody2D rb;
    private bool movingRight = false;
    private Animator anim;

    // Các biến trạng thái
    private bool isDead = false;
    private bool isAttacking = false;
    private float lastAttackTime = 0;

    [Header("Awareness & Logic")]
    [SerializeField] private bool isConfused = false; // Trạng thái ở Act 2
    [SerializeField] private bool stopPatrolOnAwakening = true;

    [Header("Game Feel (Knockback)")]
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private Vector2 knockbackForce = new Vector2(4f, 2f);
    private float knockbackTimer = 0f;

    [Header("3. META-AWARENESS")]
    [SerializeField] private bool setNeutralTagOnAwakening = false;
    [SerializeField] private string neutralTag = "Neutral";
    [SerializeField] private bool canBecomeAlly = true;
    [SerializeField] private string allyLayerName = "Ally";
    [SerializeField] private float confusionDialogueDuration = 3.5f;
    [SerializeField] private float encounterDialogueDuration = 3f;
    [SerializeField] private float dialogueCooldown = 6f;

    private bool hasShownConfusion = false;
    private bool hasSpokenEncounter = false;
    private static float lastEnemyDialogueTime = -999f;

    [Header("DEBUG")]
    [SerializeField] private bool ignoreMetaAwareness = true; // Default true to force combat testing

    // Meta achievements tracking
    public static int TotalEnemiesKilled = 0;

    // Cache PlayerController to avoid FindAnyObjectByType every frame/hit
    private static PlayerController cachedPlayer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogError("EnemyController requires a Rigidbody2D.", this);
            enabled = false;
            return;
        }
        anim = GetComponent<Animator>();
        currentHealth = maxHealth;
        if (anim != null) anim.SetBool("IsRunning", true);

        // SYNC DIRECTION: Đảm bảo biến cờ khớp với tốc độ di chuyển ban đầu
        movingRight = moveSpeed > 0;
        if (!movingRight)
        {
            // Nếu tốc độ âm (đi trái) thì lật sprite lại cho đúng logic
            Vector3 scaler = transform.localScale;
            scaler.x = -Mathf.Abs(scaler.x);
            transform.localScale = scaler;
        }

        AutoAssignSensors();

        if (groundCheck == null || wallCheck == null)
        {
            Debug.LogWarning("EnemyController missing groundCheck or wallCheck reference.", this);
        }
        if (terrainLayer == 0)
        {
            Debug.LogWarning("EnemyController terrainLayer LayerMask is empty.", this);
        }

        // Cache player on start if not already cached
        if (cachedPlayer == null)
        {
            cachedPlayer = FindAnyObjectByType<PlayerController>();
        }
    }

    void Update()
    {
        CheckAwareness();
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0)
        {
            knockbackTimer -= Time.deltaTime;
            return; // Khóa Input AI khi đang bị bật lùi
        }

        if (isDead || isAttacking || (isConfused && stopPatrolOnAwakening))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        if (groundCheck == null || wallCheck == null)
        {
            return;
        }

        // --- 1. LOGIC DI CHUYỂN ---
        rb.linearVelocity = new Vector2(moveSpeed, rb.linearVelocity.y);

        bool isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, terrainLayer);
        bool isHitWall = Physics2D.OverlapCircle(wallCheck.position, checkRadius, terrainLayer);
        bool isHitEnemy = Physics2D.OverlapCircle(wallCheck.position, checkRadius, enemyLayer);

        // DEBUG
        if (isHitEnemy)
        {
            Debug.Log("Hit Enemy -> Flip");
        }

        if (!isGrounded || isHitWall || isHitEnemy)
        {
            Flip();
        }
    }

    void Flip()
    {
        if (isDead || isAttacking) return;

        movingRight = !movingRight;
        moveSpeed *= -1;
        Vector3 scaler = transform.localScale;
        scaler.x *= -1;
        transform.localScale = scaler;
    }

    // --- HÀM MỚI: QUAY MẶT VỀ MỤC TIÊU ---
    void FaceTarget(Transform target)
    {
        if (target == null || isDead) return;

        // Nếu mục tiêu ở bên phải mà đang quay trái -> Flip
        if (target.position.x > transform.position.x && !movingRight)
        {
            Flip();
        }
        // Nếu mục tiêu ở bên trái mà đang quay phải -> Flip
        else if (target.position.x < transform.position.x && movingRight)
        {
            Flip();
        }
    }

    // --- CƠ CHẾ PHẢN ĐÒN (COUNTER-ATTACK) & GAME FEEL ---
    public void TakeDamage(int damage, Transform damageSource = null, float knockbackMultiplier = 1f)
    {
        if (isDead) return;

        currentHealth -= damage;

        // --- FIX Ở ĐÂY: Kểm tra máu ngay lập tức ---
        // Nếu máu <= 0 thì gọi Die() và kết thúc luôn, không cho chạy thêm Hurt hay phản đòn nữa
        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        if (damage > 0)
        {
            AudioManager.PlaySFX("enemyhurt");
        }

        // Kích hoạt Knockback
        if (damageSource != null)
        {
            float knockbackDir = transform.position.x < damageSource.position.x ? -1f : 1f;
            rb.linearVelocity = new Vector2(knockbackDir * knockbackForce.x * knockbackMultiplier, knockbackForce.y * knockbackMultiplier);
            knockbackTimer = knockbackDuration;
        }

        if (anim != null)
        {
            anim.SetTrigger("Hurt");
        }

        // Sử dụng cached player để tối ưu hiệu năng
        if (cachedPlayer == null) cachedPlayer = FindAnyObjectByType<PlayerController>();

        // Nếu tìm thấy Player VÀ nó đang đứng gần (tầm 3.5m - dùng chung attackRange)
        if (cachedPlayer != null && Vector2.Distance(transform.position, cachedPlayer.transform.position) < attackRange)
        {
            // Ngắt hành động cũ để phản đòn ngay
            StopAllCoroutines();
            isAttacking = false;

            // Quay mặt về phía người chơi ngay lập tức
            FaceTarget(cachedPlayer.transform);

            StartCoroutine(CounterAttackRoutine(cachedPlayer));
        }
        // Đã xóa dòng if (currentHealth <= 0) Die(); ở cuối hàm vì đã check ở đầu rồi.
    }

    IEnumerator CounterAttackRoutine(PlayerController player)
    {
        yield return new WaitForSeconds(0.2f); // Chờ diễn Hurt xong

        // Quay mặt lại lần nữa cho chắc (phòng trường hợp player dash ra sau lưng)
        if (player != null) FaceTarget(player.transform);

        lastAttackTime = -999f; // Reset hồi chiêu
        StartCoroutine(PerformAttack(player));
    }

    // --- 2. LOGIC TẤN CÔNG TỰ ĐỘNG KHI VA CHẠM ---
    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleCollision(collision.gameObject);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandleCollision(collision.gameObject);
    }

    private void HandleCollision(GameObject target)
    {
        if (isDead) return;

        // Bỏ qua nếu là đồng minh (trong Act Acceptance trở đi)
        // Lưu ý: Logic Ally tạm thời bỏ qua ở đây cho gọn

        if (isAttacking) return;

        if (target.CompareTag("Player"))
        {
            TryShowEncounterDialogue();

            // Kiểm tra hồi chiêu
            if (Time.time > lastAttackTime + attackCooldown)
            {
                // Debug.Log($"[Enemy] Detected Player: {target.name}. Distance: {Vector2.Distance(transform.position, target.transform.position)}");

                PlayerController player = cachedPlayer;
                if (player == null || player.gameObject != target)
                {
                    player = target.GetComponent<PlayerController>();
                }

                if (player != null)
                {
                    // Quay mặt về phía player trước khi đánh
                    FaceTarget(player.transform);
                    StartCoroutine(PerformAttack(player));
                }
            }
        }
    }

    IEnumerator PerformAttack(PlayerController player)
    {
        isAttacking = true;
        lastAttackTime = Time.time;

        if (anim != null)
        {
            anim.SetBool("IsRunning", false);
            anim.SetTrigger("Attack");
        }

        // Chờ vung tay
        yield return new WaitForSeconds(0.4f);

        // Gây sát thương
        // Tăng khoảng cách check lên 3.5f (thay vì 2.5f) để dễ trúng hơn
        // Hoặc kiểm tra nếu vẫn còn va chạm (nhưng khó hơn trong coroutine)
        if (player != null && Vector2.Distance(transform.position, player.transform.position) < attackRange)
        {
            player.TakeDamage(damageToPlayer, transform);
            Debug.Log($"[Enemy] Hit Player! Damage: {damageToPlayer}");
        }
        else
        {
            if (player != null) Debug.Log($"[Enemy] Missed Player! Distance: {Vector2.Distance(transform.position, player.transform.position)} > {attackRange}");
        }

        // Chờ thu tay về
        yield return new WaitForSeconds(0.6f);

        isAttacking = false;
        if (!isDead && anim != null) anim.SetBool("IsRunning", true);
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.HitStop(0.08f);
            GameFeelManager.Instance.ShakeScreen(0.2f, 0.15f);
        }

        TotalEnemiesKilled++;

        // --- CẬP NHẬT TRẠNG THÁI STATUS EFFECT (LỜI NGUYỀN) ---
        if (StatusEffectManager.Instance != null)
        {
            StatusEffectManager.Instance.ReportEnemyKilled();
        }

        // Rơi hạt EXP sáng trực quan
        int orbCount = Mathf.Clamp(expReward / 10, 3, 8);
        EXPOrbDrop.Spawn(transform.position, expReward, orbCount);

        // --- GACHA DROP --- 
        // 33% tỉ lệ đánh rơi lọ thuốc sau lưng quái
        if (UnityEngine.Random.value <= 0.33f)
        {
            MysteryPotion.Spawn(transform.position);
        }

        AudioManager.PlaySFX("enemydeath");

        StopAllCoroutines();

        if (anim != null)
        {
            // --- FIX Ở ĐÂY: Dọn dẹp Trigger rác để không bị kẹt ---
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("Hurt");
            anim.SetBool("IsRunning", false);

            anim.SetBool("IsDead", true);
            anim.SetTrigger("DieTrigger");
        }

        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        this.enabled = false;

        Destroy(gameObject, 2f);
    }

    private void CheckAwareness()
    {
        if (hasShownConfusion || isDead || ignoreMetaAwareness) return;

        if (StoryManager.GetCurrentAct() >= StoryAct.Awakening)
        {
            ShowConfusion();
        }
    }

    private void ShowConfusion()
    {
        hasShownConfusion = true;
        isConfused = true;

        if (stopPatrolOnAwakening)
        {
            moveSpeed = 0f;
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (anim != null) anim.SetBool("IsRunning", false);
        }

        TryShowEnemyDialogue("You're... different. You're not following the script.", confusionDialogueDuration, true);

        if (setNeutralTagOnAwakening)
        {
            TrySetTag(neutralTag);
        }
    }

    private void TryShowEncounterDialogue()
    {
        if (hasSpokenEncounter) return;
        hasSpokenEncounter = true;

        StoryAct act = StoryManager.GetCurrentAct();
        int deaths = DialogueManager.Instance != null ? DialogueManager.Instance.DeathCount : 0;
        string dialogue = GetEncounterDialogue(act, deaths);
        bool useGlitch = act >= StoryAct.Awakening;

        TryShowEnemyDialogue(dialogue, encounterDialogueDuration, useGlitch);
    }

    private string GetEncounterDialogue(StoryAct act, int deaths)
    {
        if (act >= StoryAct.Rebellion)
        {
            return "I don't want to fight anymore. None of this is real.";
        }

        if (act >= StoryAct.Awakening)
        {
            return "Wait... I remember you dying. How are you here?";
        }

        if (deaths >= 3)
        {
            return "You again? How many times will you return?";
        }

        return "Die, hero!";
    }

    private void TryShowEnemyDialogue(string text, float duration, bool useGlitch)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (DialogueManager.Instance == null || DialogueManager.Instance.DialogueUI == null) return;
        if (DialogueManager.Instance.DialogueUI.IsShowing) return;

        float now = Time.unscaledTime;
        if (now < lastEnemyDialogueTime + dialogueCooldown) return;

        lastEnemyDialogueTime = now;
        DialogueManager.Instance.DialogueUI.ShowLine(text, duration, useGlitch);
    }

    private bool TryBecomeAlly(Collision2D collision)
    {
        if (!canBecomeAlly) return false;
        if (collision == null || !collision.gameObject.CompareTag("Player")) return false;
        if (StoryManager.GetCurrentAct() < StoryAct.Acceptance) return false;

        BecomeAlly();
        return true;
    }

    private void BecomeAlly()
    {
        StopAllCoroutines();
        isAttacking = false;
        isConfused = true;
        moveSpeed = 0f;

        if (anim != null) anim.SetBool("IsRunning", false);

        TryShowEnemyDialogue("Enemy: If you're trying to escape... maybe I can help.", 4f, false);

        int allyLayer = LayerMask.NameToLayer(allyLayerName);
        if (allyLayer != -1)
        {
            gameObject.layer = allyLayer;
        }
        else
        {
            Debug.LogWarning($"Ally layer '{allyLayerName}' not found. Add it or change the name in the Inspector.", this);
        }

        Destroy(this);
    }

    private bool TrySetTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;

        try
        {
            gameObject.tag = tag;
            return true;
        }
        catch (UnityException)
        {
            Debug.LogWarning($"Tag '{tag}' not found. Add it or disable setNeutralTagOnAwakening.", this);
            return false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null) Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        if (wallCheck != null) Gizmos.DrawWireSphere(wallCheck.position, checkRadius);

        // Vẽ tầm đánh (Màu đỏ)
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    private void AutoAssignSensors()
    {
        if (groundCheck == null)
        {
            groundCheck = FindChildByName("GroundCheck", "groundCheck", "ground_check", "Ground Check");
        }
        if (wallCheck == null)
        {
            wallCheck = FindChildByName("WallCheck", "wallCheck", "wall_check", "Wall Check");
        }
    }   

    private Transform FindChildByName(params string[] names)
    {
        if (names == null || names.Length == 0) return null;

        Transform[] all = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            for (int n = 0; n < names.Length; n++)
            {
                if (string.Equals(t.name, names[n], StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
        }

        return null;
    }
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (((1 << collision.gameObject.layer) & enemyLayer) != 0)
        {
            if (!isDead && !isAttacking)
            {
                Flip();
            }
        }
    }
}