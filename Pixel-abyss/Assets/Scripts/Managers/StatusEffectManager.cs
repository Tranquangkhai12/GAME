using UnityEngine;
using System.Collections;

public enum StatusEffect
{
    Heal,          // 0: Hồi máu
    Berserk,       // 1: Cuồng Nộ (Tăng DMG)
    Haste,         // 2: Thần Hành (Tăng MS, AS)
    Dizziness,     // 3: Chóng Mặt (Cam rung)
    Burn,          // 4: Bỏng (Mất máu)
    Vulnerability, // 5: Yếu Đuối (Nhận x2 DMG)
    Sluggish,      // 6: Lề Mề (Khóa Lướt, đi lùi, giảm DMG)
    DoomCurse      // 7: Lời Nguyền Tử Thần (1 hit chết, cần giết 3 quái)
}

public class StatusEffectManager : MonoBehaviour
{
    public static StatusEffectManager Instance { get; private set; }
    private PlayerController player;

    [Header("Timers & States (Read Only)")]
    public bool isBerserk = false;        // x1.5 sát thương đánh ra
    public bool isHaste = false;          // x1.5 tốc chạy & đánh
    public bool isDizzy = false;          // Rung camera
    public bool isVulnerable = false;     // x2 sát thương nhận vào
    public bool isSluggish = false;       // Reverse control & Disable Dash
    public bool isDoomCursed = false;     // 1 hit chết

    public int doomCurseKillsLeft = 0;

    void Awake()
    {
        if (Instance != null && Instance != this) 
        { 
            // Only destroy the component, not the GameObject (in case it's still attached to the Player prefab)
            Destroy(this); 
            return; 
        }
        Instance = this;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        FindPlayer();
    }

    private void FindPlayer()
    {
        player = FindAnyObjectByType<PlayerController>();
    }

    void Start()
    {
        FindPlayer();
    }

    public void RollRandomPotion()
    {
        int randomId = Random.Range(0, 8); // 0 to 7
        StatusEffect effect = (StatusEffect)randomId;

        string title = "MYSTERY POTION DRUNK";
        string desc = "";
        Color color = Color.white;

        switch (effect)
        {
            case StatusEffect.Heal:
                title = "YOU DRANK: ELIXIR";
                desc = "Feeling unusually refreshed.\nRecovered 25% of Max Health!";
                color = new Color(0.2f, 1f, 0.4f); // Xanh lá
                break;
            case StatusEffect.Berserk:
                title = "YOU DRANK: BERSERK";
                desc = "Your eyes turn red.\nOutgoing damage increased by 50% for 45s.";
                color = new Color(1f, 0.5f, 0f); // Cam
                break;
            case StatusEffect.Haste:
                title = "YOU DRANK: HASTE";
                desc = "Your body feels light.\nMovement and Attack Speed increased by 50% for 30s.";
                color = new Color(0.2f, 0.8f, 1f); // Xanh biển
                break;
            case StatusEffect.Dizziness:
                title = "YOU DRANK: DIZZINESS";
                desc = "The world is spinning...\nVision blurry and camera shakes for 35s.";
                color = new Color(0.8f, 0.2f, 0.8f); // Tím
                break;
            case StatusEffect.Burn:
                title = "YOU DRANK: LAVA";
                desc = "Your body is on fire!\nTake continuous burn damage for 5 seconds.";
                color = new Color(1f, 0.2f, 0.2f); // Đỏ
                break;
            case StatusEffect.Vulnerability:
                title = "YOU DRANK: FRAGILITY";
                desc = "Your flesh softens.\nReceive double (x2) damage for 2 minutes.";
                color = new Color(0.6f, 0.6f, 0.6f); // Xám
                break;
            case StatusEffect.Sluggish:
                title = "YOU DRANK: CONFUSION";
                desc = "Brain malfunction.\nCONTROLS REVERSED, 50% less damage, Dash disabled for 20s.";
                color = new Color(0.4f, 0.3f, 0.1f); // Nâu
                break;
            case StatusEffect.DoomCurse:
                title = "💀 CURSE OF DOOM 💀";
                desc = "DEATH IS IMMINENT.\nTaking any damage will KILL YOU INSTANTLY.\n(To lift the curse: Kill 3 enemies)";
                color = new Color(0.8f, 0f, 0f); // Đỏ thẫm
                break;
        }

        // Show Dead Cells Popup, then Apply Buff
        PotionPopupUI.Show(title, desc, color, () => {
            ApplyEffect(effect);
        });
    }

    private void ApplyEffect(StatusEffect effect)
    {
        switch (effect)
        {
            case StatusEffect.Heal:
                if (player != null) player.Heal(player.MaxHealth / 4); // 25% máu
                break;
            case StatusEffect.Berserk:
                StartCoroutine(EffectTimer(45f, () => isBerserk = true, () => isBerserk = false));
                break;
            case StatusEffect.Haste:
                StartCoroutine(EffectTimer(30f, () => isHaste = true, () => isHaste = false));
                break;
            case StatusEffect.Dizziness:
                StartCoroutine(EffectTimer(35f, () => isDizzy = true, () => isDizzy = false));
                break;
            case StatusEffect.Burn:
                StartCoroutine(BurnRoutine(5f));
                break;
            case StatusEffect.Vulnerability:
                StartCoroutine(EffectTimer(120f, () => isVulnerable = true, () => isVulnerable = false));
                break;
            case StatusEffect.Sluggish:
                StartCoroutine(EffectTimer(20f, () => isSluggish = true, () => isSluggish = false));
                break;
            case StatusEffect.DoomCurse:
                isDoomCursed = true;
                doomCurseKillsLeft = 3;
                break;
        }
    }

    private IEnumerator EffectTimer(float duration, System.Action onApply, System.Action onRemove)
    {
        onApply?.Invoke();
        yield return new WaitForSeconds(duration);
        onRemove?.Invoke();
    }

    private IEnumerator BurnRoutine(float duration)
    {
        float timer = 0f;
        while (timer < duration)
        {
            yield return new WaitForSeconds(1f);
            if (player != null && player.CurrentHealth > 0)
            {
                // Bỏng 5 máu xuyên sát thương mỗi giây (Không tính khi đang I-Frames để tránh lỗi knockback liên tục)
                player.TakeDamage(5); 
            }
            timer += 1f;
        }
    }

    // Được gọi khi bốc dính Lời nguyền và đi chém quái
    public void ReportEnemyKilled()
    {
        if (isDoomCursed)
        {
            doomCurseKillsLeft--;
            // Tạm in ra log. Có thể thêm Text trôi nổi sau.
            Debug.Log($"[Curse] Đã giết quái! Cần giết thêm {doomCurseKillsLeft} con nữa để giải bùa.");
            
            if (doomCurseKillsLeft <= 0)
            {
                isDoomCursed = false;
                PotionPopupUI.Show("CURSE LIFTED", "You have bathed in the blood of 3 enemies.\nThe mark of death fades away.", Color.green, null);
            }
        }
    }

    public void ClearAllEffects()
    {
        StopAllCoroutines();
        isBerserk = false;
        isHaste = false;
        isDizzy = false;
        isVulnerable = false;
        isSluggish = false;
        isDoomCursed = false;
        doomCurseKillsLeft = 0;
    }

    void Update()
    {
        if (isDizzy && GameFeelManager.Instance != null && Time.timeScale > 0)
        {
            // Dizziness effect: Shake màn hình liên tục một lực vừa đủ làm phiền người chơi
            GameFeelManager.Instance.ShakeScreen(0.05f, 0.1f);
        }
    }
}
