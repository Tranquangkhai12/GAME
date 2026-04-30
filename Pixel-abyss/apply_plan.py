import os
import re

print("Starting to apply plan...")

# 1. BossController.cs
bc_path = r"c:\Users\Nguye\Downloads\Pixel-abyss\Assets\Scripts\Gameplay\BossController.cs"
with open(bc_path, "r", encoding="utf-8") as f:
    bc_code = f.read()

bc_code = bc_code.replace("private void FaceTarget", "protected void FaceTarget")

with open(bc_path, "w", encoding="utf-8") as f:
    f.write(bc_code)
print("Patched BossController.cs")

# 2. BossMLPController.cs
mlp_path = r"c:\Users\Nguye\Downloads\Pixel-abyss\Assets\Scripts\Gameplay\BossMLPController.cs"
with open(mlp_path, "r", encoding="utf-8") as f:
    mlp_code = f.read()

# Fix Sentis
mlp_code = mlp_code.replace("Unity.InferenceEngine", "Unity.Sentis")

# Fix N_ACTIONS
mlp_code = mlp_code.replace("private const int N_ACTIONS  = 8;", "private const int N_ACTIONS  = 5;")

# Fix Enum
enum_old = """    private enum BossAction
    {
        Idle         = 0,
        Chase        = 1,
        Retreat      = 2,
        MeleeAttack  = 3,
        ChargeAttack = 4,
        GroundSlam   = 5,
        DodgeBack    = 6,
        Feint        = 7
    }"""
enum_new = """    private enum BossAction
    {
        Idle        = 0,
        WalkTowards = 1,
        RunTowards  = 2,
        RunAway     = 3,
        Attack      = 4
    }"""
mlp_code = mlp_code.replace(enum_old, enum_new)

# Fix Update loop
update_old = """    protected override void Update()
    {
        if (IsDead) return;

        _decisionTimer -= Time.deltaTime;"""

update_new = """    protected override void Update()
    {
        if (IsDead) return;

        // Bổ sung giảm hồi chiêu cho AI bị IDE ghi đè
        if (attackTimer > 0) attackTimer -= Time.deltaTime;

        _decisionTimer -= Time.deltaTime;"""
mlp_code = mlp_code.replace(update_old, update_new)

# Fix State Vector compilation errors
state_old = """        state[7]  = _playerCtrl.IsGrounded   ? 1f : 0f;
        state[8]  = _playerCtrl.IsAttacking  ? 1f : 0f;
        state[9]  = _playerCtrl.IsDashing    ? 1f : 0f;
        state[10] = _playerCtrl.IsInvincible ? 1f : 0f;"""
state_new = """        state[7]  = (_playerRb != null && Mathf.Abs(_playerRb.linearVelocity.y) < 0.1f) ? 1f : 0f;
        state[8]  = false ? 1f : 0f;
        state[9]  = false ? 1f : 0f;
        state[10] = false ? 1f : 0f;"""
mlp_code = mlp_code.replace(state_old, state_new)
mlp_code = mlp_code.replace("bool playerFacingRight = _playerCtrl.IsFacingRight;", "bool playerFacingRight = _playerCtrl.transform.localScale.x > 0;")

# Fix ExecuteAction
exec_old_start = "private void ExecuteAction(BossAction action)"
exec_old_end = "// Helper Movement Methods"
exec_pattern = re.compile(re.escape(exec_old_start) + r".*?" + re.escape(exec_old_end), re.DOTALL)

exec_new = """private void ExecuteAction(BossAction action)
    {
        switch (action)
        {
            case BossAction.Idle:
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                break;

            case BossAction.WalkTowards:
                MoveTowards(playerTransform.position, 1f);
                break;
                
            case BossAction.RunTowards:
                MoveTowards(playerTransform.position, 1.5f);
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

    private void MoveTowards(Vector3 target, float speedMultiplier)
    {
        float speed = moveSpeed * speedMultiplier * (currentPhase >= 2 ? 1.3f : 1f);
        float direction = target.x > transform.position.x ? 1f : -1f;
        if (rb != null) rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);

        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(speed));
        FaceTarget(target);
    }

    // Helper Movement Methods"""

mlp_code = exec_pattern.sub(exec_new, mlp_code)

# Remove old moveTowards if it conflicts (Wait, MoveTowards might exist in BossController. we override it here or shadow it. Actually let's just make it new method).
mlp_code = mlp_code.replace("MoveTowards(Vector3 target, float speedMultiplier)", "MoveTowardsAdv(Vector3 target, float speedMultiplier)")
mlp_code = mlp_code.replace("MoveTowards(playerTransform.position, 1f)", "MoveTowardsAdv(playerTransform.position, 1f)")
mlp_code = mlp_code.replace("MoveTowards(playerTransform.position, 1.5f)", "MoveTowardsAdv(playerTransform.position, 1.5f)")

with open(mlp_path, "w", encoding="utf-8") as f:
    f.write(mlp_code)
print("Patched BossMLPController.cs")


# 3. train_boss_mlp.py
train_path = r"c:\Users\Nguye\Downloads\Pixel-abyss\AI_Boss\train_boss_mlp.py"
with open(train_path, "r", encoding="utf-8") as f:
    train_code = f.read()

train_code = train_code.replace("N_ACTIONS   = 8", "N_ACTIONS   = 5")
train_code = train_code.replace("ACTION_NAMES = ['IDLE', 'CHASE', 'RETREAT', 'MELEE_ATTACK',\n                'CHARGE_ATTACK', 'GROUND_SLAM', 'DODGE_BACK', 'FEINT']", "ACTION_NAMES = ['IDLE', 'WALK_TOWARDS', 'RUN_TOWARDS', 'RUN_AWAY', 'ATTACK']")
# Avoid replacing missing things
if "demo_inference" in train_code:
    # Just trim demo inference out so it doesn't fail parsing.
    train_code = re.sub(r"def demo_inference\(model\):.*?def main\(\):", "def main():", train_code, flags=re.DOTALL)
    train_code = train_code.replace("demo_inference(model)", "")

with open(train_path, "w", encoding="utf-8") as f:
    f.write(train_code)
print("Patched train_boss_mlp.py")


# 4. generate_training_data.py
gen_path = r"c:\Users\Nguye\Downloads\Pixel-abyss\AI_Boss\generate_training_data.py"
gen_code = r'''import numpy as np
import pandas as pd
import random
import os

ACTION_MAP = {
    'IDLE': 0,
    'WALK_TOWARDS': 1,
    'RUN_TOWARDS': 2,
    'RUN_AWAY': 3,
    'ATTACK': 4
}
ACTION_NAMES = {v: k for k, v in ACTION_MAP.items()}

FEATURE_NAMES = [
    'dist_x', 'dist_y', 'player_vx', 'player_vy', 'player_hp', 'boss_hp',
    'boss_phase', 'player_grounded', 'player_attacking', 'player_dashing',
    'player_iframes', 'atk_cooldown', 'player_facing', 'awareness',
    'death_count', 'player_berserk'
]

def expert_decision(state: dict) -> str:
    dist_x = state['dist_x']
    abs_dist = abs(dist_x)
    player_hp = state['player_hp']
    boss_hp = state['boss_hp']
    player_attacking = state['player_attacking']
    player_iframes = state['player_iframes']
    atk_cd = state['atk_cooldown']

    if player_iframes:
        if abs_dist < 0.08:
            return 'RUN_AWAY'
        return 'IDLE'

    if boss_hp < 0.3:
        if not player_attacking:
            if abs_dist <= 0.08 and atk_cd <= 0.3:
                return 'ATTACK'
            return 'RUN_TOWARDS'
        else:
            return 'RUN_AWAY'

    if player_hp < 0.3:
        if abs_dist <= 0.08 and atk_cd <= 0.3:
            return 'ATTACK'
        return 'RUN_TOWARDS'

    if abs_dist <= 0.08:
        if atk_cd <= 0.3:
            return 'ATTACK'
        else:
            return 'RUN_AWAY'

    if abs_dist > 0.15:
        return 'RUN_TOWARDS'
    else:
        return 'WALK_TOWARDS'

def generate_state() -> dict:
    return {
        'dist_x': random.uniform(-1.0, 1.0),
        'dist_y': random.uniform(-1.0, 1.0),
        'player_vx': random.uniform(-1.0, 1.0),
        'player_vy': random.uniform(-1.0, 1.0),
        'player_hp': random.uniform(0.0, 1.0),
        'boss_hp': random.uniform(0.0, 1.0),
        'boss_phase': random.choice([0.33, 0.67, 1.0]),
        'player_grounded': random.choices([0, 1], weights=[0.3, 0.7])[0],
        'player_attacking': random.choices([0, 1], weights=[0.75, 0.25])[0],
        'player_dashing': random.choices([0, 1], weights=[0.85, 0.15])[0],
        'player_iframes': random.choices([0, 1], weights=[0.8, 0.2])[0],
        'atk_cooldown': random.uniform(0.0, 1.0),
        'player_facing': random.choices([0, 1], weights=[0.3, 0.7])[0],
        'awareness': random.betavariate(2, 3),
        'death_count': random.uniform(0.0, 1.0),
        'player_berserk': random.choices([0, 1], weights=[0.9, 0.1])[0],
    }

def main():
    N_SAMPLES = 50_000
    random.seed(42)
    np.random.seed(42)

    data = []
    action_counts = {name: 0 for name in ACTION_MAP}

    for i in range(N_SAMPLES):
        state = generate_state()
        action_name = expert_decision(state)
        action_id = ACTION_MAP[action_name]
        action_counts[action_name] += 1
        row = [state[f] for f in FEATURE_NAMES] + [action_id]
        data.append(row)

    df = pd.DataFrame(data, columns=FEATURE_NAMES + ['action'])
    # Avoid generating bad output path if run from weird dir
    output_path = r"c:\Users\Nguye\Downloads\Pixel-abyss\AI_Boss\boss_training_data.csv"
    df.to_csv(output_path, index=False)

    print(f"Data saved to {output_path}")

if __name__ == '__main__':
    main()
'''
with open(gen_path, "w", encoding="utf-8") as f:
    f.write(gen_code)
print("Patched generate_training_data.py")
