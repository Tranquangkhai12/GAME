using System.Collections;
using UnityEngine;
using Unity.Sentis;

/// <summary>
/// BossMLPController — Điều khiển Boss Abyss Wraith bằng MLP AI.
/// Kế thừa từ BossController và override lại phần ra quyết định.
/// 
/// Setup:
///   1. Copy boss_ai.onnx vào Assets/ML/boss_ai.onnx
///   2. Cài com.unity.sentis từ Package Manager
///   3. Gắn script này vào Boss GameObject
///   4. Kéo file boss_ai.onnx vào slot "Model Asset" trên Inspector
/// </summary>
public class BossMLPController : BossController
{
    // ─────────────────────────────────────────────
    // Inspector Settings
    // ─────────────────────────────────────────────
    [Header("MLP AI Settings")]
    [SerializeField] private ModelAsset modelAsset;

    [Tooltip("Khoảng thời gian giữa mỗi lần ra quyết định (giây)")]
    [SerializeField] private float decisionInterval = 0.2f;

    [Tooltip("Tắt để fallback về FSM gốc khi ONNX load lỗi")]
    [SerializeField] private bool useMLP = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = true;

    // ─────────────────────────────────────────────
    // Private Fields
    // ─────────────────────────────────────────────
    private Worker _worker;
    private float  _decisionTimer;
    private bool   _mlpReady = false;

    // Cache tham chiếu tới Player
    private PlayerController _playerCtrl;
    private Rigidbody2D      _playerRb;

    // Số lượng features và actions
    private const int N_FEATURES = 16;
    private const int N_ACTIONS  = 8;

    // Enum tương ứng với output của model
    private enum BossAction
    {
        Idle         = 0,
        Chase        = 1,
        Retreat      = 2,
        MeleeAttack  = 3,
        ChargeAttack = 4,
        GroundSlam   = 5,
        DodgeBack    = 6,
        Feint        = 7
    }

    // ─────────────────────────────────────────────
    // Unity Lifecycle
    // ─────────────────────────────────────────────
    protected override void Start()
    {
        base.Start();   // Giữ nguyên logic của BossController
        InitMLP();
        CachePlayerRefs();
    }

    protected override void Update()
    {
        if (IsDead) return;

        _decisionTimer -= Time.deltaTime;
        if (_decisionTimer <= 0f)
        {
            _decisionTimer = decisionInterval;

            if (_mlpReady && useMLP)
                MakeMLPDecision();
            else
                base.Update();  // Fallback: dùng FSM gốc
        }
    }

    private void OnDestroy()
    {
        _worker?.Dispose();
    }

    // ─────────────────────────────────────────────
    // Khởi Tạo MLP
    // ─────────────────────────────────────────────
    private void InitMLP()
    {
        if (modelAsset == null)
        {
            Debug.LogWarning("[BossAI] Model Asset chưa gắn vào! Fallback về FSM.");
            _mlpReady = false;
            return;
        }

        try
        {
            var model = ModelLoader.Load(modelAsset);
            _worker   = new Worker(model, BackendType.CPU);
            _mlpReady = true;

            if (showDebugLog)
                Debug.Log("[BossAI] ✅ MLP loaded thành công — Abyss Wraith AI online!");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[BossAI] ❌ Lỗi load ONNX: {e.Message}\n  → Fallback về FSM.");
            _mlpReady = false;
        }
    }

    private void CachePlayerRefs()
    {
        var playerGO = GameObject.FindWithTag("Player");
        if (playerGO != null)
        {
            _playerCtrl = playerGO.GetComponent<PlayerController>();
            _playerRb   = playerGO.GetComponent<Rigidbody2D>();
        }
    }

    // ─────────────────────────────────────────────
    // MLP Decision Making
    // ─────────────────────────────────────────────
    private void MakeMLPDecision()
    {
        float[] stateVector = CollectStateVector();
        if (stateVector == null) return;

        // Tạo input tensor: shape [1, 16]
        using var inputTensor = new Tensor<float>(new TensorShape(1, N_FEATURES), stateVector);

        _worker.Schedule(inputTensor);

        // Lấy output
        var outputTensor = _worker.PeekOutput() as Tensor<float>;
        outputTensor?.ReadbackAndClone();

        // Chọn action có xác suất cao nhất (argmax)
        int bestAction = 0;
        float bestVal  = outputTensor?[0, 0] ?? 0f;

        for (int i = 1; i < N_ACTIONS; i++)
        {
            float val = outputTensor?[0, i] ?? 0f;
            if (val > bestVal)
            {
                bestVal    = val;
                bestAction = i;
            }
        }

        if (showDebugLog)
        {
            string actionName = ((BossAction)bestAction).ToString();
            Debug.Log($"[BossAI] Quyết định: {actionName} (conf={bestVal:F3})");
        }

        ExecuteAction((BossAction)bestAction);
    }

    // ─────────────────────────────────────────────
    // Thu Thập State Vector (16 features)
    // ─────────────────────────────────────────────
    private float[] CollectStateVector()
    {
        if (_playerCtrl == null)
        {
            CachePlayerRefs();
            if (_playerCtrl == null) return null;
        }

        Transform playerTf  = _playerCtrl.transform;
        Vector2   playerVel = _playerRb != null ? _playerRb.linearVelocity : Vector2.zero;

        float[] state = new float[N_FEATURES];

        // [0] dist_x: (Player.x - Boss.x) / 100   →  [-1, 1]
        state[0] = Mathf.Clamp(
            (playerTf.position.x - transform.position.x) / 100f, -1f, 1f);

        // [1] dist_y: (Player.y - Boss.y) / 20     →  [-1, 1]
        state[1] = Mathf.Clamp(
            (playerTf.position.y - transform.position.y) / 20f, -1f, 1f);

        // [2-3] Player velocity normalized
        state[2] = Mathf.Clamp(playerVel.x / 28f, -1f, 1f);
        state[3] = Mathf.Clamp(playerVel.y / 25f, -1f, 1f);

        // [4] Player HP %
        state[4] = _playerCtrl != null ? _playerCtrl.HealthPercent : 1f;

        // [5] Boss HP %
        state[5] = HealthPercent;

        // [6] Boss Phase / 3
        state[6] = currentPhase / 3f;

        // [7-10] Player states (cần expose từ PlayerController)
        state[7]  = _playerCtrl.IsGrounded   ? 1f : 0f;
        state[8]  = _playerCtrl.IsAttacking  ? 1f : 0f;
        state[9]  = _playerCtrl.IsDashing    ? 1f : 0f;
        state[10] = _playerCtrl.IsInvincible ? 1f : 0f;

        // [11] Attack cooldown (normalized / 2s)
        state[11] = Mathf.Clamp(attackTimer / 2f, 0f, 1f);

        // [12] Player đang nhìn về phía Boss?
        bool playerFacingRight = _playerCtrl.IsFacingRight;
        bool bossIsOnRight     = playerTf.position.x < transform.position.x;
        state[12] = (playerFacingRight == bossIsOnRight) ? 1f : 0f;

        // [13] Awareness Level (meta-narrative)
        state[13] = Mathf.Clamp(StoryManager.GetAwarenessLevel() / 100f, 0f, 1f);

        // [14] Death count (clamp 0→100)
        int deaths = DialogueManager.Instance?.DeathCount ?? 0;
        state[14] = Mathf.Clamp(deaths / 100f, 0f, 1f);

        // [15] Player đang Berserk?
        state[15] = (StatusEffectManager.Instance?.IsBerserkActive == true) ? 1f : 0f;

        return state;
    }

    // ─────────────────────────────────────────────
    // Thực Thi Actions
    // ─────────────────────────────────────────────
    private void ExecuteAction(BossAction action)
    {
        switch (action)
        {
            case BossAction.Idle:
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                break;

            case BossAction.Chase:
                MoveTowards(playerTransform.position);
                break;

            case BossAction.Retreat:
                MoveAway(playerTransform.position);
                break;

            case BossAction.MeleeAttack:
                if (attackTimer <= 0f)
                    StartCoroutine(MeleeAttack());
                break;

            case BossAction.ChargeAttack:
                if (attackTimer <= 0f)
                    StartCoroutine(ChargeAttack());
                break;

            case BossAction.GroundSlam:
                if (attackTimer <= 0f)
                    StartCoroutine(GroundSlamAttack());
                break;

            case BossAction.DodgeBack:
                DodgeBackward();
                break;

            case BossAction.Feint:
                StartCoroutine(FeintAttack());
                break;
        }
    }

    // ─────────────────────────────────────────────
    // Helper Movement Methods
    // ─────────────────────────────────────────────
    private void MoveAway(Vector3 target)
    {
        float direction = target.x > transform.position.x ? -1f : 1f;
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
        FlipSprite(direction);
    }

    private void DodgeBackward()
    {
        float dir = playerTransform.position.x > transform.position.x ? -1f : 1f;
        rb.linearVelocity = new Vector2(dir * chargeSpeed * 0.8f, 5f);
    }

    // ─────────────────────────────────────────────
    // Coroutine: Feint Attack
    // ─────────────────────────────────────────────
    private IEnumerator FeintAttack()
    {
        // Bước 1: Nhấp nháy vàng — báo hiệu giả
        spriteRenderer.color = Color.yellow;
        yield return new WaitForSeconds(0.25f);

        // Bước 2: Lao về phía trước nhẹ
        float chargeDir = playerTransform.position.x > transform.position.x ? 1f : -1f;
        rb.linearVelocity = new Vector2(chargeDir * chargeSpeed * 0.6f, rb.linearVelocity.y);
        yield return new WaitForSeconds(0.15f);

        // Bước 3: Rút ngược lại
        spriteRenderer.color = GetPhaseColor();
        DodgeBackward();
        yield return new WaitForSeconds(0.4f);
    }

    // ─────────────────────────────────────────────
    // Utilities
    // ─────────────────────────────────────────────
    private Color GetPhaseColor()
    {
        return currentPhase switch
        {
            1 => Color.white,
            2 => new Color(1f, 0.6f, 0f),      // Orange
            3 => new Color(0.8f, 0.1f, 0.1f),  // Red
            _ => Color.white
        };
    }
}
