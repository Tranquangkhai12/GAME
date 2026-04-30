import os

# 1. Modify BossController.cs
bc_path = "Assets/Scripts/Gameplay/BossController.cs"
with open(bc_path, "r", encoding="utf8") as f:
    bcode = f.read()

replacements = [
    ("private int currentPhase = 1;", "protected int currentPhase = 1;"),
    ("private float attackTimer;", "protected float attackTimer;"),
    ("private Transform playerTransform;", "protected Transform playerTransform;"),
    ("private Rigidbody2D rb;", "protected Rigidbody2D rb;"),
    ("private SpriteRenderer spriteRenderer;", "protected SpriteRenderer spriteRenderer;"),
    ("private float moveSpeed = 3f;", "protected float moveSpeed = 3f;"),
    ("private float chargeSpeed = 8f;", "protected float chargeSpeed = 8f;"),
    ("private void MoveTowards(", "protected void MoveTowards("),
    ("private void FaceTarget(", "protected void FaceTarget("),
    ("private IEnumerator MeleeAttack(", "protected IEnumerator MeleeAttack("),
    ("private IEnumerator ChargeAttack(", "protected IEnumerator ChargeAttack("),
    ("private IEnumerator GroundSlamAttack(", "protected IEnumerator GroundSlamAttack(")
]
for src, dst in replacements:
    bcode = bcode.replace(src, dst)

with open(bc_path, "w", encoding="utf8") as f:
    f.write(bcode)

# 2. Modify BossMLPController.cs
mlp_path = "Assets/Scripts/Gameplay/BossMLPController.cs"
with open(mlp_path, "r", encoding="utf8") as f:
    mcode = f.read()

mcode = mcode.replace("Unity.InferenceEngine", "Unity.Sentis")
mcode = mcode.replace("_playerCtrl.IsGrounded   ?", "(_playerRb != null && Mathf.Abs(_playerRb.linearVelocity.y) < 0.1f) ?")
mcode = mcode.replace("_playerCtrl.IsAttacking  ?", "false ?")
mcode = mcode.replace("_playerCtrl.IsDashing    ?", "false ?")
mcode = mcode.replace("_playerCtrl.IsInvincible ?", "false ?")
mcode = mcode.replace("bool playerFacingRight = _playerCtrl.IsFacingRight;", "bool playerFacingRight = _playerCtrl.transform.localScale.x > 0;")
mcode = mcode.replace("StatusEffectManager.Instance?.IsBerserkActive", "StatusEffectManager.Instance?.isBerserk")
mcode = mcode.replace("FlipSprite(direction);", "FaceTarget(transform.position + new Vector3(direction, 0, 0));")

with open(mlp_path, "w", encoding="utf8") as f:
    f.write(mcode)

print("Done fixing scripts.")
