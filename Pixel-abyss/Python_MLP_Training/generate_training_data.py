"""
generate_training_data.py
=========================
Pixel Abyss — Abyss Wraith Boss AI
Sinh 50,000 game state samples bằng Expert Rules.

Chạy: python generate_training_data.py
Output: boss_training_data.csv
"""

import numpy as np
import pandas as pd
import random
import os

# ─────────────────────────────────────────────────────────────
# ACTION MAP (phải khớp với Unity BossMLPController.cs)
# ─────────────────────────────────────────────────────────────
ACTION_MAP = {
    'IDLE': 0,
    'CHASE': 1,
    'RETREAT': 2,
    'MELEE_ATTACK': 3,
    'CHARGE_ATTACK': 4,
    'GROUND_SLAM': 5,
    'DODGE_BACK': 6,
    'FEINT': 7
}

ACTION_NAMES = {v: k for k, v in ACTION_MAP.items()}

FEATURE_NAMES = [
    'dist_x',           # 0: Khoảng cách X Boss→Player (normalized -1..1)
    'dist_y',           # 1: Khoảng cách Y Boss→Player (normalized -1..1)
    'player_vx',        # 2: Vận tốc X Player (normalized -1..1)
    'player_vy',        # 3: Vận tốc Y Player (normalized -1..1)
    'player_hp',        # 4: HP Player (0..1)
    'boss_hp',          # 5: HP Boss (0..1)
    'boss_phase',       # 6: Phase (0.33/0.67/1.0)
    'player_grounded',  # 7: Player trên mặt đất? (0/1)
    'player_attacking', # 8: Player đang attack? (0/1)
    'player_dashing',   # 9: Player đang dash? (0/1)
    'player_iframes',   # 10: Player bất tử? (0/1)
    'atk_cooldown',     # 11: Cooldown tấn công Boss (0..1, normalized /2s)
    'player_facing',    # 12: Player đang nhìn về phía Boss? (0/1)
    'awareness',        # 13: Awareness Level (0..1)
    'death_count',      # 14: Tổng số lần chết (0..1, clamp /100)
    'player_berserk',   # 15: Player đang Berserk? (0/1)
]


# ─────────────────────────────────────────────────────────────
# EXPERT RULES — Bộ não chiến thuật của Boss
# ─────────────────────────────────────────────────────────────
def expert_decision(state: dict) -> str:
    """
    Quyết định hành động tối ưu cho Boss dựa trên trạng thái game hiện tại.
    Đây là 'Teacher' dạy cho MLP học cách phản ứng.
    """
    dist_x          = state['dist_x']
    dist_y          = state['dist_y']
    abs_dist        = abs(dist_x)
    player_hp       = state['player_hp']
    boss_hp         = state['boss_hp']
    phase           = state['boss_phase']       # 0.33 / 0.67 / 1.0
    player_attacking = state['player_attacking']
    player_dashing  = state['player_dashing']
    player_iframes  = state['player_iframes']
    player_grounded = state['player_grounded']
    atk_cd          = state['atk_cooldown']
    player_facing   = state['player_facing']
    player_berserk  = state['player_berserk']
    awareness       = state['awareness']

    # ══════════════════════════════════════════════
    # RULE 1: Player đang I-Frames → đợi / rút lui
    # ══════════════════════════════════════════════
    if player_iframes:
        if abs_dist < 0.03:             # ~3 units trong unnormalized
            return 'RETREAT'
        return 'IDLE'

    # ══════════════════════════════════════════════
    # RULE 2: Player đang Dash → chờ, không tấn công
    # ══════════════════════════════════════════════
    if player_dashing:
        return 'IDLE'

    # ══════════════════════════════════════════════
    # RULE 3: Player Berserk → Boss thận trọng hơn
    # ══════════════════════════════════════════════
    if player_berserk:
        if abs_dist < 0.05:
            return 'DODGE_BACK'         # Giữ khoảng cách khi player Berserk
        if atk_cd <= 0.1 and abs_dist < 0.04:
            return 'GROUND_SLAM'        # Đánh từ trên xuống, ít rủi ro hơn
        if abs_dist > 0.08:
            return 'IDLE'               # Đứng chờ không lao vào

    # ══════════════════════════════════════════════
    # RULE 4: Player đang tấn công → né / phản đòn
    # ══════════════════════════════════════════════
    if player_attacking and abs_dist < 0.04:
        if phase >= 0.67 and random.random() < 0.6:
            return 'DODGE_BACK'
        if phase >= 1.0 and random.random() < 0.3:
            return 'CHARGE_ATTACK'      # Phase 3: liều lĩnh phản đòn
        return 'RETREAT'

    # ══════════════════════════════════════════════
    # RULE 5: Trong tầm đánh + hết cooldown → TẤN CÔNG
    # ══════════════════════════════════════════════
    if abs_dist <= 0.08 and atk_cd <= 0.3:      # Mở rộng tầm đánh
        if player_grounded and abs_dist <= 0.05:
            return 'MELEE_ATTACK'
        if not player_grounded and phase >= 0.67:
            return 'GROUND_SLAM'        # Kẹp player đang trên không
        if phase >= 1.0 and abs_dist <= 0.06:
            return 'GROUND_SLAM'        # Phase 3 dùng GROUND_SLAM nhiều hơn
        if abs_dist > 0.05:
            return 'CHARGE_ATTACK'
        return 'MELEE_ATTACK'

    # ══════════════════════════════════════════════
    # RULE 6: Player HP thấp → Aggressive
    # ══════════════════════════════════════════════
    if player_hp < 0.3 and abs_dist > 0.03:
        if phase >= 0.67:
            return 'CHARGE_ATTACK'      # Gấp gáp kết thúc
        return 'CHASE'

    # ══════════════════════════════════════════════
    # RULE 7: Boss HP thấp → Phòng thủ / Hit-and-run
    # ══════════════════════════════════════════════
    if boss_hp < 0.3:
        if abs_dist < 0.02 and player_attacking:
            return 'DODGE_BACK'
        if abs_dist > 0.05:
            return 'IDLE'               # Giữ khoảng cách
        if atk_cd <= 0.1:
            return 'GROUND_SLAM'        # Hit-and-run
        return 'RETREAT'

    # ══════════════════════════════════════════════
    # RULE 8: Feint (Phase 3 — giả đòn)
    # ══════════════════════════════════════════════
    if phase >= 1.0 and abs_dist < 0.12 and random.random() < 0.35:
        return 'FEINT'

    # ══════════════════════════════════════════════
    # RULE 9: Player quay lưng → Sneak attack
    # ══════════════════════════════════════════════
    if not player_facing and abs_dist < 0.06 and atk_cd <= 0.1:
        return 'CHARGE_ATTACK'

    # ══════════════════════════════════════════════
    # RULE 10: Meta-Awareness cao → Boss "tự hỏi"
    # ══════════════════════════════════════════════
    if awareness > 0.75 and random.random() < 0.1:
        return 'IDLE'                   # Boss suy nghĩ về sự tồn tại

    # ══════════════════════════════════════════════
    # RULE 11: Default — Đuổi theo hoặc nghỉ ngơi
    # ══════════════════════════════════════════════
    if abs_dist > 0.1:
        return 'CHASE'
    if abs_dist > 0.05 and atk_cd > 0.5:
        return 'RETREAT'              # Giữ khoảng cách khi cooldown còn cao

    return 'IDLE'


# ─────────────────────────────────────────────────────────────
# STATE GENERATOR — Sinh game state ngẫu nhiên có trọng số
# ─────────────────────────────────────────────────────────────
def generate_state() -> dict:
    """
    Sinh 1 game state ngẫu nhiên với phân phối có trọng số
    để đảm bảo đủ mẫu cho các trường hợp hiếm (phase 3, awareness cao...).
    """
    # Phase theo tỷ lệ thực tế (phase 1 nhiều hơn do boss bắt đầu ở đó)
    phase = random.choices(
        [0.33, 0.67, 1.0],
        weights=[0.4, 0.35, 0.25]
    )[0]

    # Đảm bảo boss_hp nhất quán với phase
    if phase == 0.33:
        boss_hp = random.uniform(0.6, 1.0)
    elif phase == 0.67:
        boss_hp = random.uniform(0.3, 0.6)
    else:
        boss_hp = random.uniform(0.0, 0.3)

    return {
        'dist_x':           random.uniform(-1.0, 1.0),
        'dist_y':           random.uniform(-1.0, 1.0),
        'player_vx':        random.uniform(-1.0, 1.0),
        'player_vy':        random.uniform(-1.0, 1.0),
        'player_hp':        random.uniform(0.0, 1.0),
        'boss_hp':          boss_hp,
        'boss_phase':       phase,
        'player_grounded':  random.choices([0, 1], weights=[0.3, 0.7])[0],   # Player hay ở dưới đất
        'player_attacking': random.choices([0, 1], weights=[0.75, 0.25])[0],
        'player_dashing':   random.choices([0, 1], weights=[0.85, 0.15])[0],
        'player_iframes':   random.choices([0, 1], weights=[0.8, 0.2])[0],
        'atk_cooldown':     random.uniform(0.0, 1.0),
        'player_facing':    random.choices([0, 1], weights=[0.3, 0.7])[0],
        'awareness':        random.betavariate(2, 3),  # phân phối lệch về phía thấp (thực tế hơn)
        'death_count':      random.uniform(0.0, 1.0),
        'player_berserk':   random.choices([0, 1], weights=[0.9, 0.1])[0],
    }


# ─────────────────────────────────────────────────────────────
# MAIN: Sinh 50,000 samples
# ─────────────────────────────────────────────────────────────
def generate_feint_state() -> dict:
    """
    Sinh state kích hoạt FEINT.
    Điều kiện: phase=1.0, dist gần, boss_hp >= 0.3 (tránh rule 7),
    player KHÔNG iframes/dashing/attacking, atk_cooldown cao
    """
    return {
        'dist_x':           random.uniform(-0.10, 0.10),
        'dist_y':           random.uniform(-0.03, 0.03),
        'player_vx':        random.uniform(-0.3, 0.3),
        'player_vy':        random.uniform(-0.1, 0.1),
        'player_hp':        random.uniform(0.4, 0.9),   # player HP cao (rule 6 không fire)
        'boss_hp':          random.uniform(0.35, 0.8),  # QUAN TRONG: >= 0.3 (rule 7 không fire)
        'boss_phase':       1.0,                         # Bắt buộc phase 3
        'player_grounded':  1,
        'player_attacking': 0,                           # Không attack (rule 4 không fire)
        'player_dashing':   0,                           # Không dash (rule 2 không fire)
        'player_iframes':   0,                           # Không iframes (rule 1 không fire)
        'atk_cooldown':     random.uniform(0.35, 1.0),  # Cooldown cao (rule 5 không fire với 0.3 threshold)
        'player_facing':    1,
        'awareness':        random.uniform(0.0, 0.70),  # < 0.75 (rule 10 không fire)
        'death_count':      random.uniform(0.0, 0.5),
        'player_berserk':   0,                           # Không berserk (rule 3 không fire)
    }



def generate_melee_state() -> dict:
    """Sinh state đảm bảo kích hoạt MELEE_ATTACK."""
    return {
        'dist_x':           random.uniform(-0.04, 0.04),
        'dist_y':           random.uniform(-0.02, 0.02),
        'player_vx':        random.uniform(-0.1, 0.1),
        'player_vy':        0.0,
        'player_hp':        random.uniform(0.2, 1.0),
        'boss_hp':          random.uniform(0.4, 1.0),
        'boss_phase':       random.choice([0.33, 0.67]),
        'player_grounded':  1,
        'player_attacking': 0,
        'player_dashing':   0,
        'player_iframes':   0,
        'atk_cooldown':     random.uniform(0.0, 0.25),
        'player_facing':    1,
        'awareness':        random.uniform(0.0, 0.6),
        'death_count':      random.uniform(0.0, 0.5),
        'player_berserk':   0,
    }


def generate_groundslam_state() -> dict:
    """Sinh state đảm bảo kích hoạt GROUND_SLAM."""
    return {
        'dist_x':           random.uniform(-0.07, 0.07),
        'dist_y':           random.uniform(-0.05, 0.05),
        'player_vx':        random.uniform(-0.5, 0.5),
        'player_vy':        random.uniform(0.1, 1.0),
        'player_hp':        random.uniform(0.2, 1.0),
        'boss_hp':          random.uniform(0.0, 0.29),
        'boss_phase':       random.choice([0.67, 1.0]),
        'player_grounded':  0,
        'player_attacking': 0,
        'player_dashing':   0,
        'player_iframes':   0,
        'atk_cooldown':     random.uniform(0.0, 0.25),
        'player_facing':    1,
        'awareness':        random.uniform(0.0, 0.6),
        'death_count':      random.uniform(0.0, 0.5),
        'player_berserk':   0,
    }


def main():
    N_SAMPLES = 50_000
    random.seed(42)
    np.random.seed(42)

    print(f"[INFO] Bat dau sinh {N_SAMPLES:,} game state samples...")

    data = []
    action_counts = {name: 0 for name in ACTION_MAP}

    for i in range(N_SAMPLES):
        state = generate_state()
        action_name = expert_decision(state)
        action_id = ACTION_MAP[action_name]
        action_counts[action_name] += 1

        row = [state[f] for f in FEATURE_NAMES] + [action_id]
        data.append(row)

        if (i + 1) % 10000 == 0:
            print(f"  -> Da xu ly {i+1:,}/{N_SAMPLES:,} samples...")

    # Oversample cac action hiem
    print("  -> Oversampling cac action hiem (FEINT, MELEE, GROUND_SLAM)...")
    oversample_configs = [
        (generate_feint_state,       2000, 'FEINT'),
        (generate_melee_state,       1500, 'MELEE_ATTACK'),
        (generate_groundslam_state,  1500, 'GROUND_SLAM'),
    ]

    for gen_fn, n, expected_action in oversample_configs:
        count_ok = 0
        attempts = 0
        while count_ok < n and attempts < n * 10:
            state = gen_fn()
            action_name = expert_decision(state)
            action_id = ACTION_MAP[action_name]
            action_counts[action_name] += 1
            row = [state[f] for f in FEATURE_NAMES] + [action_id]
            data.append(row)
            if action_name == expected_action:
                count_ok += 1
            attempts += 1
        print(f"     {expected_action}: +{count_ok} mau / {attempts} attempts")

    columns = FEATURE_NAMES + ['action']
    df = pd.DataFrame(data, columns=columns)

    output_path = os.path.join(os.path.dirname(__file__), 'boss_training_data.csv')
    df.to_csv(output_path, index=False)

    total = len(df)
    print(f"\n[OK] Da luu: {output_path}")
    print(f"   Shape: {df.shape}")
    print("\n[Stats] Phan phoi Action:")
    for name, count in sorted(action_counts.items(), key=lambda x: -x[1]):
        pct = count / total * 100
        bar = '#' * int(pct / 2)
        print(f"  {name:<16}  {count:6,}  ({pct:5.1f}%)  {bar}")

    print(f"\n[Done] San sang cho buoc train: python train_boss_mlp.py")


if __name__ == '__main__':
    main()
