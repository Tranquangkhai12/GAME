import numpy as np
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
