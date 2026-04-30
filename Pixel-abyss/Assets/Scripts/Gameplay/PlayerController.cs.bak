using UnityEngine;
using System.Collections;
using System;

public class PlayerController : MonoBehaviour
{
    [Header("=== CŨ: DI CHUYỂN & VẬT LÝ ===")]
    [SerializeField] private float moveSpeed = 11f;
    [SerializeField] private float jumpForce = 21f;
    [SerializeField] private float fallMultiplier = 4f;
    [SerializeField] private float lowJumpMultiplier = 3f;
    [SerializeField] private float dashSpeed = 28f;
    [SerializeField] private float dashTime = 0.2f;
    [SerializeField] private float dashCooldown = 0.5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [SerializeField] private int maxJumps = 2;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask whatIsGround;

    // ============================================================
    //                  PHẦN MỚI UPDATE (COMBAT & HEALTH)
    // ============================================================

    [Header("5. HỆ THỐNG TẤN CÔNG (MELEE)")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 0.5f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private int attackDamage = 20;
    [SerializeField] private float attackRate = 2f;
    private float nextAttackTime = 0f;

    [Header("6. HỆ THỐNG PHÉP THUẬT (CAST)")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject spellPrefab;
    [SerializeField] private float castCooldown = 1f;
    private float nextCastTime = 0f;

    [Header("7. SỨC KHỎE (NEW)")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;
    
    // Public properties cho UI
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public float HealthPercent => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
    public bool IsDead => currentHealth <= 0;
    
    // AI / ML Properties
    public bool IsGrounded => isGrounded;
    public bool IsDashing => isDashing;
    public bool IsInvincible => invincibilityTimer > 0;
    public bool IsFacingRight => isFacingRight;
    public bool IsAttacking => Time.time < nextAttackTime;

    // Cooldown Properties for UI
    public float DashCooldownMax => dashCooldown;
    public float DashCooldownRemaining { get; private set; } = 0f;
    public float AttackCooldownMax => 1f / attackRate;
    public float AttackCooldownRemaining => Mathf.Max(0, nextAttackTime - Time.time);
    public float CastCooldownMax => castCooldown;
    public float CastCooldownRemaining => Mathf.Max(0, nextCastTime - Time.time);

    [Header("8. HỆ THỐNG CẤP ĐỘ KỸ NĂNG (NEW)")]
    // Lưu tạm các chỉ số gốc để cộng dồn khi học kỹ năng mới
    private int baseAttackDamage;
    private float baseDashCooldown;
    private int baseMaxHealth;
    private float baseMoveSpeed;
    private int defenseBonus = 0;

    [Header("9. CƠ CHẾ COMBAT MỞ RỘNG (I-FRAMES & KNOCKBACK)")]
    [SerializeField] private float invincibilityDuration = 1.0f;
    private float invincibilityTimer = 0f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private Vector2 knockbackForce = new Vector2(8f, 5f);
    private float knockbackTimer = 0f;
    private SpriteRenderer sr;

    // --- Biến nội bộ cũ ---
    private Rigidbody2D rb;
    private Animator anim;
    private float moveInput;
    private bool isFacingRight = true;
    private bool isGrounded;
    private bool canDash = true;
    private bool isDashing;
    private float coyoteTimeCounter;
    private float jumpBufferCounter;
    private int jumpsLeft;

    // Meta achievements tracking
    public static bool HasTakenDamage = false;
    private static int totalJumps = 0;

    void Start()
    {
        // --- AUTO-FIX: TAG ---
        if (!CompareTag("Player"))
        {
            gameObject.tag = "Player";
            Debug.Log("[PlayerController] Auto-assigned 'Player' tag.");
        }
        // ---------------------

        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogError("PlayerController requires a Rigidbody2D.", this);
            enabled = false;
            return;
        }
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        jumpsLeft = maxJumps;
        
        // --- UI AUTO-CREATE FIX ---
        // Sử dụng GameHUD để quản lý tập trung
        GameHUD.Initialize();
        
        // --- CAMERA AUTO-FIX ---
        SetupCameraFollow();
        // --------------------------

        AutoAssignReferences();
        
        // --- AUTO-FIX: SPELL PREFAB ---
        if (spellPrefab == null)
        {
             // Try load from Resources first
             spellPrefab = Resources.Load<GameObject>("SpellProjectile");
             if (spellPrefab == null)
             {
                 // Fallback: create runtime prefab
                 spellPrefab = SpellProjectile.CreateRuntimePrefab();
             }
        }
        // -----------------------------

        // Lưu lại các chỉ số nền tảng của nhân vật
        baseMaxHealth = maxHealth;
        baseAttackDamage = attackDamage;
        baseDashCooldown = dashCooldown;
        baseMoveSpeed = moveSpeed;

        // Áp dụng kỹ năng người chơi đã mở khóa trong GameDataManager
        ApplySkills();

        // StatusEffectManager is now initialized by GameCoreBootstrapper globally

        // Khởi tạo máu khi bắt đầu game
        currentHealth = maxHealth;

        // Initialize behavior tracker session
        PlayerBehaviorTracker.ResetSession();

        // Sync jump count from dialogue stats if available
        if (totalJumps == 0 && DialogueManager.Instance != null)
        {
            totalJumps = DialogueManager.Instance.TotalJumpCount;
        }

        if (groundCheck == null)
        {
            Debug.LogWarning("PlayerController missing groundCheck reference.", this);
        }
        if (attackPoint == null)
        {
            Debug.LogWarning("PlayerController missing attackPoint reference.", this);
        }
        if (firePoint == null)
        {
            Debug.LogWarning("PlayerController missing firePoint reference.", this);
        }
        if (spellPrefab == null)
        {
            Debug.LogWarning("PlayerController missing spellPrefab reference.", this);
        }
        if (whatIsGround == 0)
        {
            Debug.LogWarning("PlayerController whatIsGround LayerMask is empty.", this);
        }
        if (enemyLayers == 0)
        {
            Debug.LogWarning("PlayerController enemyLayers LayerMask is empty.", this);
        }
    }

    void Update()
    {
        if (isDashing) return;

        // Xử lý đếm ngược trạng thái bất tử và chớp nháy
        if (invincibilityTimer > 0)
        {
            invincibilityTimer -= Time.deltaTime;
            if (sr != null)
            {
                // Nhấp nháy tàng hình (Flicker)
                sr.enabled = (Mathf.FloorToInt(invincibilityTimer * 10f) % 2 == 0) || invincibilityTimer <= 0;
            }
        }
        else if (sr != null && !sr.enabled)
        {
            sr.enabled = true; // Chắc chắn hiển thị lại
        }

        if (knockbackTimer > 0)
        {
            knockbackTimer -= Time.deltaTime;
            return; // Khóa Input khi đang bị văng
        }

        // --- INPUT DI CHUYỂN ---
        moveInput = Input.GetAxisRaw("Horizontal");
#if UNITY_ANDROID || UNITY_IOS
        bool touchHasInput = false;
        float touchMoveInput = 0f;
        if (TouchControlsUI.Instance != null)
        {
            touchMoveInput = TouchControlsUI.Instance.JoystickInput.x;
            touchHasInput = TouchControlsUI.Instance.HasAnyInput;
            moveInput = touchHasInput ? touchMoveInput : moveInput;

            if (TouchControlsUI.Instance.ConsumeJumpPressed()) jumpBufferCounter = jumpBufferTime;
            if (TouchControlsUI.Instance.ConsumeDashPressed() && canDash) StartCoroutine(Dash());

            if (TouchControlsUI.Instance.ConsumeAttackPressed() && Time.time >= nextAttackTime)
            {
                Attack();
                nextAttackTime = Time.time + 1f / attackRate;
            }

            if (TouchControlsUI.Instance.ConsumeMagicPressed() && Time.time >= nextCastTime)
            {
                CastSpell();
                nextCastTime = Time.time + castCooldown;
            }
        }
#endif

        // Meta-awareness: Track input for AFK detection
        bool hasInput = Mathf.Abs(moveInput) > 0.01f || Input.GetButtonDown("Jump") || 
                        Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0) || 
                        Input.GetKeyDown(KeyCode.K) || Input.GetMouseButtonDown(1) ||
                        Input.GetKeyDown(KeyCode.LeftShift);

        // --- GAME FEEL: Yếu đuối & Lề mề (Đi lùi) ---
        if (StatusEffectManager.Instance != null && StatusEffectManager.Instance.isSluggish)
        {
            moveInput *= -1f; // Đảo ngược nút điều hướng
        }
#if UNITY_ANDROID || UNITY_IOS
        hasInput = hasInput || touchHasInput;
#endif

        // Update behavior tracker
        Vector2 velocity = rb != null ? rb.linearVelocity : Vector2.zero;
        PlayerBehaviorTracker.UpdateTracking(transform.position, velocity, hasInput);

        if (anim != null)
        {
            // 1. Animation Chạy
            anim.SetFloat("Speed", Mathf.Abs(moveInput));

            // 2. Animation Nhảy/Rơi (MỚI THÊM)
            // Gửi vận tốc trục Y để Animator biết chuyển sang Jump hoặc Fall
            anim.SetFloat("YVelocity", rb.linearVelocity.y);
        }

        if (Input.GetButtonDown("Jump")) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.LeftShift) && canDash)
        {
            if (StatusEffectManager.Instance == null || !StatusEffectManager.Instance.isSluggish)
            {
                StartCoroutine(Dash());
            }
        }

        HandleJump();
        ApplyVariableGravity();
        FlipController();

        // ========================================================
        //                  LOGIC COMBAT
        // ========================================================

        // Tính toán tốc đánh tạm thời
        float currentAttackRate = attackRate;
        if (StatusEffectManager.Instance != null && StatusEffectManager.Instance.isHaste) currentAttackRate *= 1.5f;

        // Xử lý Đánh thường (Phím J hoặc Chuột trái)
        if (Time.time >= nextAttackTime)
        {
            if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
            {
                Attack();
                nextAttackTime = Time.time + 1f / currentAttackRate;
            }
        }

        // Xử lý Chưởng phép (Phím K hoặc Chuột phải)
        if (Time.time >= nextCastTime)
        {
            if (Input.GetKeyDown(KeyCode.K) || Input.GetMouseButtonDown(1))
            {
                CastSpell();
                nextCastTime = Time.time + castCooldown;
            }
        }
    }

    void FixedUpdate()
    {
        if (isDashing) return;
        if (knockbackTimer > 0) return; // Giữ nguyên quán tính bật lùi
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);
        }
        else
        {
            isGrounded = false;
        }

        if (isGrounded && rb.linearVelocity.y <= 0)
        {
            coyoteTimeCounter = coyoteTime;
            jumpsLeft = maxJumps;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        float currentSpeed = moveSpeed;
        if (StatusEffectManager.Instance != null && StatusEffectManager.Instance.isHaste) currentSpeed *= 1.5f;

        rb.linearVelocity = new Vector2(moveInput * currentSpeed, rb.linearVelocity.y);

        // Meta-awareness: Track movement for speedrun/circle detection
        if (Mathf.Abs(moveInput) > 0.01f)
        {
            PlayerBehaviorTracker.OnMovement(rb.linearVelocity);
        }
    }

    // --- CÁC HÀM XỬ LÝ DI CHUYỂN ---
    void HandleJump()
    {
        if (jumpBufferCounter > 0)
        {
            if (coyoteTimeCounter > 0 || (jumpsLeft > 0 && jumpsLeft < maxJumps))
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                jumpBufferCounter = 0;
                coyoteTimeCounter = 0;
                jumpsLeft--;

                AudioManager.PlaySFX("jump");

                // Meta: player successfully jumped
                if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyJump();
                
                // Dialogue: track jump count
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.RecordJump();
                    totalJumps = DialogueManager.Instance.TotalJumpCount;
                }
                else
                {
                    totalJumps++;
                }

                if (totalJumps >= 1000)
                {
                    AchievementSystem.Unlock("jump_master");
                }

                // Meta-awareness: Track jump for spam detection
                PlayerBehaviorTracker.OnJump();
            }
        }
    }

    void ApplyVariableGravity()
    {
        if (rb.linearVelocity.y < 0) rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.deltaTime;
        else if (rb.linearVelocity.y > 0 && !Input.GetButton("Jump")) rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;
    }

    private IEnumerator Dash()
    {
        canDash = false; isDashing = true;

        // Meta: dash used
        if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyDash();

        AudioManager.PlaySFX("dash");

        // Bất tử trong thời gian lướt (Dash I-Frames)
        invincibilityTimer = Mathf.Max(invincibilityTimer, dashTime);

        // Dash particle effect
        ParticleEffectsManager.SpawnDashEffect(transform.position, isFacingRight);

        // --- BỎ QUA VA CHẠM VỚI TẤT CẢ QUÁI + BOSS (tag "Enemy") ---
        Collider2D myCol = GetComponent<Collider2D>();
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            Collider2D enemyCol = enemy.GetComponent<Collider2D>();
            if (myCol != null && enemyCol != null)
            {
                Physics2D.IgnoreCollision(myCol, enemyCol, true);
            }
        }

        float originalGravity = rb.gravityScale; rb.gravityScale = 0f;
        float dashDirection = isFacingRight ? 1f : -1f;
        if (moveInput != 0) dashDirection = moveInput;
        rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        
        yield return new WaitForSeconds(dashTime);
        
        rb.gravityScale = originalGravity; isDashing = false;
        
        // --- KHÔI PHỤC VA CHẠM VỚI TẤT CẢ QUÁI + BOSS ---
        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue; // Quái có thể đã chết
            Collider2D enemyCol = enemy.GetComponent<Collider2D>();
            if (myCol != null && enemyCol != null)
            {
                Physics2D.IgnoreCollision(myCol, enemyCol, false);
            }
        }

        // Start cooldown tracking
        DashCooldownRemaining = dashCooldown;
        while (DashCooldownRemaining > 0)
        {
            DashCooldownRemaining -= Time.deltaTime;
            yield return null;
        }
        DashCooldownRemaining = 0;
        canDash = true;
    }

    void FlipController()
    {
        if (moveInput > 0 && !isFacingRight) Flip();
        else if (moveInput < 0 && isFacingRight) Flip();
    }

    void Flip()
    {
        isFacingRight = !isFacingRight;
        Vector3 scaler = transform.localScale;
        scaler.x *= -1;
        transform.localScale = scaler;
    }

    // ========================================================
    //                  HÀM CHIẾN ĐẤU & TRẠNG THÁI
    // ========================================================

    void Attack()
    {
        // Meta: melee usage signal
        if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyMeleeAttack();

        AudioManager.PlaySFX("attack");

        // 1. Chạy Animation
        if (anim != null) anim.SetTrigger("Attack");

        // 2. Phát hiện kẻ địch
        if (attackPoint == null) return;
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayers);

        int finalDamage = attackDamage;
        if (StatusEffectManager.Instance != null)
        {
            if (StatusEffectManager.Instance.isBerserk) finalDamage = Mathf.RoundToInt(finalDamage * 1.5f);
            if (StatusEffectManager.Instance.isSluggish) finalDamage = Mathf.RoundToInt(finalDamage * 0.5f);
        }

        // 3. Gây sát thương
        bool hitEnemy = false;
        foreach (Collider2D enemy in hitEnemies)
        {
            bool damaged = false;

            // 1. Quái nhỏ
            EnemyController enemyScript = enemy.GetComponent<EnemyController>();
            if (enemyScript != null)
            {
                enemyScript.TakeDamage(finalDamage, transform, 1.2f);
                damaged = true;
            }

            // 2. Boss (Vì Boss viết code riêng chứ không kế thừa)
            BossController bossScript = enemy.GetComponent<BossController>();
            if (bossScript != null)
            {
                bossScript.TakeDamage(finalDamage);
                damaged = true;
            }

            if (damaged)
            {
                hitEnemy = true;
                
                // --- GAME FEEL JUICE ---
                if (GameFeelManager.Instance != null)
                {
                    GameFeelManager.Instance.HitStop(0.05f); 
                    GameFeelManager.Instance.ShakeScreen(0.15f, 0.1f); 
                }
                ParticleEffectsManager.SpawnHitEffect(enemy.bounds.center);
            }
        }

        // Meta-awareness: Track attack for spam detection (attacking empty air)
        PlayerBehaviorTracker.OnAttack(hitEnemy);
    }

    // Placeholder cho hàm bắn phép (Bạn có thể code chi tiết sau)
    void CastSpell()
    {
        // Meta: magic usage signal
        if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyMagicCast();

        AudioManager.PlaySFX("magic");

        if (anim != null) anim.SetTrigger("Attack"); // Hoặc trigger "Cast" nếu có

        if (spellPrefab != null && firePoint != null)
        {
            GameObject spawnedSpell = Instantiate(spellPrefab, firePoint.position, firePoint.rotation);
            if (spawnedSpell != null && !spawnedSpell.activeSelf)
            {
                // Runtime fallback template can be inactive. Ensure spawned projectile is active.
                spawnedSpell.SetActive(true);
            }
        }
    }

    // --- HÀM MỚI: BỊ ĐÁNH (Gọi từ Enemy / Hazard) ---
    public void TakeDamage(int damage, Transform damageSource = null)
    {
        if (damage <= 0) return;
        if (currentHealth <= 0) return;
        if (invincibilityTimer > 0) return; // I-Frames (Bất tử tạm thời)

        if (StatusEffectManager.Instance != null)
        {
            if (StatusEffectManager.Instance.isDoomCursed) damage = 9999; // Chết ngay
            else if (StatusEffectManager.Instance.isVulnerable) damage *= 2; // Nhận máu độc
        }

        // Áp dụng Phòng thủ (Giảm sát thương nhận vào, tối thiểu nhận 1 sát thương)
        int actualDamage = Mathf.Max(1, damage - defenseBonus);

        if (actualDamage > 0)
        {
            HasTakenDamage = true;
            AudioManager.PlaySFX("hurt");
        }

        currentHealth = Mathf.Max(0, currentHealth - actualDamage);
        
        // Kích hoạt I-Frames chung
        invincibilityTimer = invincibilityDuration;

        // Kích hoạt Knockback bật lùi
        knockbackTimer = knockbackDuration;
        if (damageSource != null)
        {
            float dirX = transform.position.x < damageSource.position.x ? -1f : 1f;
            rb.linearVelocity = new Vector2(dirX * knockbackForce.x, knockbackForce.y);
        }
        else
        {
            float dirX = isFacingRight ? -1f : 1f; // Bị rơi bẫy thì bật lùi sau lưng
            rb.linearVelocity = new Vector2(dirX * knockbackForce.x, knockbackForce.y);
        }

        // Dialogue: track damage taken
        if (DialogueManager.Instance != null) DialogueManager.Instance.RecordDamage(actualDamage);

        // Meta: low health awareness
        if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyPlayerHurt(currentHealth, maxHealth);

        // Meta-awareness: Track damage for impossible survival detection
        PlayerBehaviorTracker.OnDamageTaken();

        // Chạy animation bị đau
        if (anim != null) anim.SetTrigger("Hurt");
        
        // Trigger health bar animation
        if (HealthBarUI.Instance != null) HealthBarUI.Instance.OnDamage();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Heal the player by the given amount. Used by Collectible and CheckpointSystem.
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        // HealthBarUI auto-updates from HealthPercent in its Update()
        ParticleEffectsManager.SpawnHealEffect(transform.position);
    }

    // --- HÀM MỚI: CHẾT ---
    void Die()
    {
        Debug.Log("Player đã chết!");

        AudioManager.PlaySFX("death");

        // Death particle effect
        ParticleEffectsManager.SpawnDeathEffect(transform.position);

        // Meta: death progression
        if (MetaNarrativeManager.Instance != null) MetaNarrativeManager.Instance.NotifyPlayerDeath();
        
        // Dialogue: record death
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.RecordDeath();

            int deaths = DialogueManager.Instance.DeathCount;
            if (deaths == 10) AchievementSystem.Unlock("persistent");
            if (deaths == 50) AchievementSystem.Unlock("determination");
            if (deaths == 100) AchievementSystem.Unlock("masochist");
        }

        // Meta-awareness: Track death for milestone dialogues
        PlayerBehaviorTracker.OnDeath();

        // Story: progress awareness on death
        StoryManager.OnPlayerDeath();

        // Persist meta-narrative data immediately on death
        GameDataManager.Save();

        // Chạy animation chết
        if (anim != null) anim.SetBool("IsDead", true);

        // Vô hiệu hóa script này để không di chuyển được nữa
        this.enabled = false;

        // Tắt va chạm (để kẻ địch không đánh vào xác nữa)
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Dừng nhân vật lại
        rb.linearVelocity = Vector2.zero;

        // Respawn via checkpoint system
        if (CheckpointSystem.Instance != null)
        {
            CheckpointSystem.Instance.TriggerRespawn(this);
        }
    }

    /// <summary>
    /// Called by CheckpointSystem after respawn to reset player to a playable state.
    /// </summary>
    public void ResetPlayer()
    {
        currentHealth = maxHealth;
        this.enabled = true;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = true;
        
        isDashing = false;
        canDash = true;
        knockbackTimer = 0f;
        invincibilityTimer = 0f;
        DashCooldownRemaining = 0f;

        // --- KHÔI PHỤC VA CHẠM VỚI TẤT CẢ QUÁI + BOSS (PREVENT BUGS) ---
        Collider2D myCol = GetComponent<Collider2D>();
        if (myCol != null)
        {
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
            foreach (GameObject enemy in enemies)
            {
                if (enemy == null) continue;
                Collider2D enemyCol = enemy.GetComponent<Collider2D>();
                if (enemyCol != null)
                {
                    Physics2D.IgnoreCollision(myCol, enemyCol, false);
                }
            }
        }

        if (anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
            anim.SetBool("IsDead", false);
            anim.SetBool("IsHurt", false);
        }

        if (rb != null) rb.linearVelocity = Vector2.zero;
    }

    // Vẽ gizmos để dễ chỉnh Attack Range trong Editor
    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }

    private void AutoAssignReferences()
    {
        if (groundCheck == null)
        {
            groundCheck = FindChildByName("GroundCheck", "groundCheck", "ground_check", "Ground Check");
            if (groundCheck == null) CreateChild("GroundCheck", new Vector2(0, -0.5f));
        }
        if (attackPoint == null)
        {
            attackPoint = FindChildByName("AttackPoint", "attackPoint", "attack_point", "Attack Point");
            if (attackPoint == null) CreateChild("AttackPoint", new Vector2(0.5f, 0));
        }
        if (firePoint == null)
        {
            firePoint = FindChildByName("FirePoint", "firePoint", "fire_point", "Fire Point", "CastPoint", "SpellPoint");
            if (firePoint == null) CreateChild("FirePoint", new Vector2(0.5f, 0));
        }
    }

    private void CreateChild(string name, Vector2 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        
        if (name == "GroundCheck") groundCheck = go.transform;
        else if (name == "AttackPoint") attackPoint = go.transform;
        else if (name == "FirePoint") firePoint = go.transform;
        
        Debug.Log($"[PlayerController] Auto-created missing transform: {name}");
    }

    private void SetupCameraFollow()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        // 1. Kiểm tra Cinemachine (Xung đột với CameraFollow)
        // Nếu có CinemachineBrain, chúng ta cần gán Follow/LookAt cho các Virtual Cameras
        var brain = mainCam.GetComponent("CinemachineBrain");
        if (brain != null)
        {
            Debug.Log("[PlayerController] Cinemachine detected. Setting targets...");
            MonoBehaviour[] allScripts = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var s in allScripts)
            {
                string typeName = s.GetType().Name;
                // Hỗ trợ cả CinemachineVirtualCamera (3.x trở về trước) và CinemachineCamera (4.x/2024+)
                if (typeName == "CinemachineVirtualCamera" || typeName == "CinemachineCamera")
                {
                    // Sử dụng reflection để set Follow và LookAt mà không cần add reference namespace
                    var followProp = s.GetType().GetProperty("Follow");
                    var lookAtProp = s.GetType().GetProperty("LookAt");

                    if (followProp != null) followProp.SetValue(s, transform);
                    if (lookAtProp != null) lookAtProp.SetValue(s, transform);
                    
                    // Trường hợp là Field thay vì Property (tùy version)
                    if (followProp == null) s.GetType().GetField("Follow")?.SetValue(s, transform);
                    if (lookAtProp == null) s.GetType().GetField("LookAt")?.SetValue(s, transform);
                    
                    Debug.Log($"[PlayerController] Assigned player to {typeName}: {s.gameObject.name}");
                }
            }
            return; // Nếu đã dùng Cinemachine thì không cần CameraFollow nữa
        }

        // 2. Nếu không có Cinemachine, dùng script CameraFollow truyền thống
        CameraFollow follow = mainCam.GetComponent<CameraFollow>();
        if (follow == null)
        {
            follow = mainCam.gameObject.AddComponent<CameraFollow>();
            Debug.Log("[PlayerController] Added CameraFollow component to " + mainCam.name);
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

    // ========================================================
    //                  LEVEL UP & SKILL SYSTEM
    // ========================================================

    public void GainEXP(int amount)
    {
        if (amount <= 0) return;
        GameDataManager.AddEXP(amount);
        
        Debug.Log($"Nhận {amount} EXP! Hiện tại: {GameDataManager.currentEXP}/{ExpNeededForNextLevel()}");

        CheckLevelUp();
    }

    private void CheckLevelUp()
    {
        bool leveledUp = false;
        while (GameDataManager.currentEXP >= ExpNeededForNextLevel())
        {
            GameDataManager.currentEXP -= ExpNeededForNextLevel();
            GameDataManager.currentLevel++;
            // Cứ mỗi 2 level mới được 1 điểm kỹ năng (level chẵn: 2, 4, 6, 8...)
            if (GameDataManager.currentLevel % 2 == 0)
            {
                GameDataManager.skillPoints++;
            }
            leveledUp = true;
        }

        if (leveledUp)
        {
            OnLevelUp();
            GameDataManager.Save();
        }
    }

    public int ExpNeededForNextLevel()
    {
        // Công thức đơn giản: Cấp n cần 100 * n EXP để lên cấp n+1.
        return 100 * GameDataManager.currentLevel;
    }

    private void OnLevelUp()
    {
        // Play SFX/VFX
        AudioManager.PlaySFX("levelup"); 
        ParticleEffectsManager.SpawnHealEffect(transform.position); 
        
        // Khi lên cấp sẽ hồi lại toàn bộ máu
        currentHealth = maxHealth;
        
        Debug.Log($"Level Up! Đạt cấp độ {GameDataManager.currentLevel}. Điểm kỹ năng SP: {GameDataManager.skillPoints}");
    }

    public void ApplySkills()
    {
        if (GameDataManager.unlockedSkills == null) return;

        // Reset về gốc trước khi cộng
        maxHealth = baseMaxHealth;
        attackDamage = baseAttackDamage;
        dashCooldown = baseDashCooldown;
        moveSpeed = baseMoveSpeed;
        defenseBonus = 0;

        // Bonus mỗi bậc (7 bậc cho mỗi hàng)
        int[] dmgBonus = { 5, 5, 8, 8, 10, 12, 15 };
        int[] hpBonus  = { 10, 15, 15, 20, 25, 25, 30 };
        float[] spdBonus = { 0.5f, 0.5f, 0.8f, 0.8f, 1f, 1f, 1.5f };
        int[] defBonus = { 2, 3, 3, 4, 5, 5, 7 };

        for (int i = 0; i < 7; i++)
        {
            int tier = i + 1;
            if (GameDataManager.unlockedSkills.Contains($"dmg_{tier}")) attackDamage += dmgBonus[i];
            if (GameDataManager.unlockedSkills.Contains($"hp_{tier}"))  maxHealth += hpBonus[i];
            if (GameDataManager.unlockedSkills.Contains($"spd_{tier}")) moveSpeed += spdBonus[i];
            if (GameDataManager.unlockedSkills.Contains($"def_{tier}")) defenseBonus += defBonus[i];
        }

        // Đảm bảo HP không vượt quá tỷ lệ mới
        if (currentHealth > maxHealth) currentHealth = maxHealth;
    }
}
