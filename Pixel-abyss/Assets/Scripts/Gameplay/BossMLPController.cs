using System.Collections;
using UnityEngine;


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
    [SerializeField] private Unity.InferenceEngine.ModelAsset modelAsset;

    [Tooltip("Khoảng thời gian giữa mỗi lần ra quyết định (giây)")]
    [SerializeField] private float decisionInterval = 0.2f;

    [Tooltip("Tắt để fallback về FSM gốc khi ONNX load lỗi")]
    [SerializeField] private bool useMLP = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = true;

    // ─────────────────────────────────────────────
    // Private Fields
    // ─────────────────────────────────────────────
    private Unity.InferenceEngine.Worker _worker;
    private float  _decisionTimer;
    private bool   _mlpReady = false;

    // Cache tham chiếu tới Player
    private PlayerController _playerCtrl;
    private Rigidbody2D      _playerRb;

    // Trạng thái AI để Visualize lên màn hình
    private float[] currentProbabilities = new float[N_ACTIONS];
    private string currentDecisionText = "Loading AI...";

    // Số lượng features và actions
    private const int N_FEATURES = 16;
    private const int N_ACTIONS  = 5;

    // Enum tương ứng với output của model
    private enum BossAction
    {
        Idle        = 0,
        WalkTowards = 1,
        RunTowards  = 2,
        RunAway     = 3,
        Attack      = 4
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

        // Bổ sung giảm hồi chiêu cho AI bị IDE ghi đè
        if (attackTimer > 0) attackTimer -= Time.deltaTime;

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
            var model = Unity.InferenceEngine.ModelLoader.Load(modelAsset);
            _worker   = new Unity.InferenceEngine.Worker(model, Unity.InferenceEngine.BackendType.CPU);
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
        using var inputTensor = new Unity.InferenceEngine.Tensor<float>(new Unity.InferenceEngine.TensorShape(1, N_FEATURES), stateVector);

        _worker.Schedule(inputTensor);

        // Lấy output
        var outputTensor = _worker.PeekOutput() as Unity.InferenceEngine.Tensor<float>;
        outputTensor?.ReadbackAndClone();

        // Tính Softmax để ra tỷ lệ phần trăm (Probability) thay vì Raw Logits
        float maxLogit = float.MinValue;
        for (int i = 0; i < N_ACTIONS; i++)
        {
            float val = outputTensor?[0, i] ?? 0f;
            if (val > maxLogit) maxLogit = val;
        }

        float sumExp = 0f;
        for (int i = 0; i < N_ACTIONS; i++)
        {
            float val = outputTensor?[0, i] ?? 0f;
            currentProbabilities[i] = Mathf.Exp(val - maxLogit);
            sumExp += currentProbabilities[i];
        }

        int bestAction = 0;
        float bestProb = 0f;

        for (int i = 0; i < N_ACTIONS; i++)
        {
            currentProbabilities[i] /= sumExp; // Chuẩn hóa về [0, 1]
            if (currentProbabilities[i] > bestProb)
            {
                bestProb = currentProbabilities[i];
                bestAction = i;
            }
        }

        currentDecisionText = $"[AI] {(BossAction)bestAction} ({bestProb * 100f:F1}%)";

        if (showDebugLog)
        {
            Debug.Log(currentDecisionText);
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
        state[7]  = (_playerRb != null && Mathf.Abs(_playerRb.linearVelocity.y) < 0.1f) ? 1f : 0f;
        state[8]  = false ? 1f : 0f;
        state[9]  = false ? 1f : 0f;
        state[10] = false ? 1f : 0f;

        // [11] Attack cooldown (normalized / 2s)
        state[11] = Mathf.Clamp(attackTimer / 2f, 0f, 1f);

        // [12] Player đang nhìn về phía Boss?
        bool playerFacingRight = _playerCtrl.transform.localScale.x > 0;
        bool bossIsOnRight     = playerTf.position.x < transform.position.x;
        state[12] = (playerFacingRight == bossIsOnRight) ? 1f : 0f;

        // [13] Awareness Level (meta-narrative)
        state[13] = Mathf.Clamp(StoryManager.GetAwarenessLevel() / 100f, 0f, 1f);

        // [14] Death count (clamp 0→100)
        int deaths = DialogueManager.Instance?.DeathCount ?? 0;
        state[14] = Mathf.Clamp(deaths / 100f, 0f, 1f);

        // [15] Player đang Berserk?
        state[15] = (StatusEffectManager.Instance?.isBerserk == true) ? 1f : 0f;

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
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                break;

            case BossAction.WalkTowards:
                MoveTowardsAdv(playerTransform.position, 1f);
                break;
                
            case BossAction.RunTowards:
                MoveTowardsAdv(playerTransform.position, 1.5f);
                break;

            case BossAction.RunAway:
                MoveAway(playerTransform.position);
                break;

            case BossAction.Attack:
                if (attackTimer <= 0f)
                {
                    attackTimer = 2f;
                    StartCoroutine(MeleeAttack());
                }
                break;
        }
    }

    private void MoveTowardsAdv(Vector3 target, float speedMultiplier)
    {
        float speed = moveSpeed * speedMultiplier * (currentPhase >= 2 ? 1.3f : 1f);
        float direction = target.x > transform.position.x ? 1f : -1f;
        if (rb != null) rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);

        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(speed));
        FaceTarget(target);
    }

    // Helper Movement Methods
    // ─────────────────────────────────────────────
    private void MoveAway(Vector3 target)
    {
        float direction = target.x > transform.position.x ? -1f : 1f;
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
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

    // ─────────────────────────────────────────────
    // VISUALIZE BẰNG GUI (HIỂN THỊ ĐÁM MÂY SUY NGHĨ CỦA BOSS)
    // ─────────────────────────────────────────────
    private void OnGUI()
    {
        if (!useMLP || !_mlpReady || Camera.main == null) return;

        // Lấy tọa độ Boss chiếu lên màn hình 2D
        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
        if (screenPos.z < 0) return; // Boss quay lưng so với Camera

        float guiY = Screen.height - screenPos.y; 
        
        // 1. VẼ THANH MÁU (HP BAR) PHÍA TRÊN CÙNG
        float hpPercent = HealthPercent;
        Rect hpBg = new Rect(screenPos.x - 70f, guiY - 110f, 140f, 10f);
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.DrawTexture(hpBg, Texture2D.whiteTexture);
        
        Rect hpFg = new Rect(hpBg.x, hpBg.y, hpBg.width * hpPercent, hpBg.height);
        GUI.color = Color.red;
        GUI.DrawTexture(hpFg, Texture2D.whiteTexture);
        
        // Vẽ viền thanh máu
        GUI.color = Color.white;
        GUIStyle hpTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, alignment = TextAnchor.MiddleCenter };
        hpTextStyle.normal.textColor = Color.white;
        GUI.Label(hpBg, $"HP: {hpPercent*100f:F0}%", hpTextStyle);

        // 2. VẼ BẢNG SUY NGHĨ AI (BÊN DƯỚI THANH MÁU)
        Rect rect = new Rect(screenPos.x - 70f, guiY - 95f, 140f, 110f);
        GUI.Box(rect, currentDecisionText);

        Color originalColor = GUI.color;

        // Vẽ từng thanh xác suất
        for (int i = 0; i < N_ACTIONS; i++)
        {
            float prob = currentProbabilities[i];
            float yPos = rect.y + 25f + (i * 16f);

            // Nền đen
            Rect barBg = new Rect(rect.x + 5f, yPos, 130f, 12f);
            GUI.color = new Color(0, 0, 0, 0.5f);
            GUI.DrawTexture(barBg, Texture2D.whiteTexture);

            // Thanh màu sắc (chiếm phần trăm)
            Rect barFg = new Rect(barBg.x, barBg.y, barBg.width * prob, barBg.height);
            GUI.color = prob > 0.5f ? Color.green : (prob > 0.2f ? Color.yellow : Color.red);
            GUI.DrawTexture(barFg, Texture2D.whiteTexture);

            // Chữ Text đè lên
            GUIStyle textStyle = new GUIStyle(GUI.skin.label);
            textStyle.fontSize = 10;
            textStyle.normal.textColor = Color.white;
            textStyle.alignment = TextAnchor.MiddleLeft;

            GUI.Label(new Rect(barBg.x + 2f, barBg.y - 2f, 130f, 15f), 
                $"{(BossAction)i}: {prob * 100f:F0}%", textStyle);
        }

        GUI.color = originalColor;
    }
}
