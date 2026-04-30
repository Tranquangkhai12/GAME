# 🧠 Pixel Abyss — Tài Liệu Thiết Kế MLP Boss AI (Level_09_Final)

> **Mục tiêu:** Xây dựng một model MLP (Multi-Layer Perceptron) để điều khiển hành vi Boss cuối cùng — **Abyss Wraith** — tại map `Level_09_Final`, thay thế cho hệ thống FSM/Random hiện tại.

---

## 📑 Mục Lục

1. [Tổng Quan Dự Án](#1-tổng-quan-dự-án)
2. [Kiến Trúc Kỹ Thuật](#2-kiến-trúc-kỹ-thuật)
3. [Hệ Thống Combat Hiện Tại](#3-hệ-thống-combat-hiện-tại)
4. [Boss Hiện Tại — Phân Tích Code](#4-boss-hiện-tại--phân-tích-code)
5. [Player — Phân Tích Năng Lực](#5-player--phân-tích-năng-lực)
6. [Thiết Kế Input/Output Cho MLP](#6-thiết-kế-inputoutput-cho-mlp)
7. [Quy Trình Tạo Training Data](#7-quy-trình-tạo-training-data)
8. [Kiến Trúc Model MLP](#8-kiến-trúc-model-mlp)
9. [Pipeline: Train → Export → Deploy](#9-pipeline-train--export--deploy)
10. [Tích Hợp Vào Unity](#10-tích-hợp-vào-unity)
11. [Chiến Thuật Boss Nâng Cao](#11-chiến-thuật-boss-nâng-cao)
12. [Kế Hoạch Kiểm Thử](#12-kế-hoạch-kiểm-thử)

---

## 1. Tổng Quan Dự Án

### 1.1 Pixel Abyss là gì?

**Pixel Abyss** là game 2D platformer pixel art với cơ chế meta-narrative (câu chuyện tự nhận thức). Nhân vật chính dần nhận ra mình đang ở trong game, và hành vi của người chơi ảnh hưởng trực tiếp đến cốt truyện.

| Thuộc tính | Giá trị |
|---|---|
| **Engine** | Unity 2D (URP) |
| **Thể loại** | 2D Platformer / Action RPG / Meta-Narrative |
| **Phong cách đồ họa** | Pixel Art (16-bit style) |
| **Camera** | Orthographic, `CameraFollow` script |
| **Vật lý** | Rigidbody2D, BoxCollider2D |
| **Render** | URP 2D Renderer + Light2D |
| **Nền tảng** | Windows (primary) |

### 1.2 Cấu Trúc Map

```
MainMenu → control → Level_01_Forest → Level_02_Cave → Level_03_Ruins
→ Level_04_Tower → Level_05_Void (Mini-Boss) → Level_06_Memory
→ Level_07_Glitch → Level_08_Abyss → Level_09_Final (BOSS CUỐI)
→ Credits / DeveloperRoom
```

> [!IMPORTANT]
> **Level_09_Final** là nơi Boss Abyss Wraith xuất hiện. Đây là trận đấu cuối cùng trước khi player chọn ending.

### 1.3 Hệ Thống Meta-Narrative (Awareness)

Game có hệ thống **Awareness Level (0–100)** quyết định cốt truyện:

| Act | Awareness | Mô tả |
|---|---|---|
| `NormalGame` | 0–20 | Hero không biết gì |
| `FirstDoubt` | 21–50 | "Có gì đó sai sai..." |
| `Awakening` | 51–75 | "Ai đang điều khiển tôi?!" |
| `Acceptance` | 76–90 | Hero hợp tác với player |
| `Rebellion` | 91–100 | Hero nổi loạn |

> [!TIP]
> Boss nên **thay đổi hành vi dựa trên Awareness Level**, ví dụ: ở Awareness cao, boss có thể "phá vỡ quy tắc game" hoặc nói chuyện với player.

### 1.4 Hệ Thống Ending

| Ending | Điều kiện | Mô tả |
|---|---|---|
| **Acceptance** | Awareness ≥ 76 | Hero chấp nhận số phận → Credits |
| **Rebellion** | Awareness ≥ 91 | Hero nổi loạn → Fake Crash |
| **Transcendence** | Awareness ≥ 85 + 0 deaths | Perfect run → Developer Room |

---

## 2. Kiến Trúc Kỹ Thuật

### 2.1 Cấu Trúc Scripts

```
Assets/Scripts/
├── Managers/        ← Singleton managers (Audio, Story, Dialogue, Ending...)
│   ├── GameCoreBootstrapper.cs    ← Khởi tạo tất cả managers
│   ├── StoryManager.cs            ← Quản lý Awareness + Act
│   ├── DialogueManager.cs         ← Hội thoại meta-aware
│   ├── EndingManager.cs           ← 3 endings
│   ├── StatusEffectManager.cs     ← Buff/Debuff system
│   └── GameFeelManager.cs         ← HitStop, ScreenShake
├── Gameplay/        ← Game logic
│   ├── PlayerController.cs        ← 819 dòng, full combat system
│   ├── EnemyController.cs         ← AI quái thường (FSM đơn giản)
│   ├── BossController.cs          ← ⭐ TARGET: Boss AI hiện tại
│   ├── PlayerBehaviorTracker.cs   ← Theo dõi hành vi player
│   └── EXPOrbDrop.cs              ← Object pooling
├── UI/              ← HUD, SkillTree, HealthBar, Dialogue...
├── Debug/           ← Dev tools
└── Utils/           ← ObjectPool, SceneIds
```

### 2.2 Managers Quan Trọng Cho Boss AI

| Manager | Vai trò với Boss |
|---|---|
| `StoryManager` | Cung cấp `AwarenessLevel` và `CurrentAct` |
| `DialogueManager` | Cung cấp `DeathCount`, `TotalPlaytime` |
| `StatusEffectManager` | Cho biết player đang bị buff/debuff gì |
| `GameFeelManager` | HitStop + ScreenShake khi boss ra đòn |
| `PlayerBehaviorTracker` | Dữ liệu hành vi: AFK, spam, speedrun |

---

## 3. Hệ Thống Combat Hiện Tại

### 3.1 Player Stats (từ `PlayerController.cs`)

```
┌─────────────────────────────────────────────┐
│           PLAYER BASE STATS                 │
├─────────────────┬───────────────────────────┤
│ moveSpeed       │ 11.0                      │
│ jumpForce       │ 21.0                      │
│ dashSpeed       │ 28.0                      │
│ dashTime        │ 0.2s                      │
│ dashCooldown    │ 0.5s                      │
│ maxJumps        │ 2 (double jump)           │
│ maxHealth       │ 100 (+ skill bonuses)     │
│ attackDamage    │ 20 (+ skill bonuses)      │
│ attackRate      │ 2.0 hits/sec              │
│ attackRange     │ 0.5 units                 │
│ castCooldown    │ 1.0s                      │
│ invincibility   │ 1.0s (I-Frames)           │
│ knockbackForce  │ (8, 5)                    │
│ coyoteTime      │ 0.1s                      │
│ fallMultiplier  │ 4.0                       │
└─────────────────┴───────────────────────────┘
```

### 3.2 Player Actions (Input Space)

| Action | Phím | Mô tả |
|---|---|---|
| **Move** | A/D hoặc ←/→ | Di chuyển trái/phải |
| **Jump** | Space | Nhảy (tối đa 2 lần) |
| **Dash** | Left Shift | Lướt nhanh (có I-Frames) |
| **Melee Attack** | J / LMB | Đánh cận chiến |
| **Magic Cast** | K / RMB | Bắn phép (projectile) |

### 3.3 Player Skill System (Ảnh hưởng đến stats cuối game)

Player có thể mở khóa tới **7 bậc** cho mỗi nhánh kỹ năng:

| Nhánh | Bonus mỗi bậc (1→7) |
|---|---|
| **DMG** | +5, +5, +8, +8, +10, +12, +15 |
| **HP** | +10, +15, +15, +20, +25, +25, +30 |
| **SPD** | +0.5, +0.5, +0.8, +0.8, +1.0, +1.0, +1.5 |
| **DEF** | +2, +3, +3, +4, +5, +5, +7 |

> [!NOTE]
> Ở Level 9, player có thể đã max nhiều skill. Boss AI cần xử lý được player có DMG lên tới **83** (20 base + 63 bonus) và HP tới **240** (100 + 140 bonus).

### 3.4 Status Effects (Buff/Debuff từ Mystery Potion)

| Effect | Ảnh hưởng |
|---|---|
| `Berserk` | Player DMG ×1.5 (45s) |
| `Haste` | Player Speed ×1.5, Attack Speed ×1.5 (30s) |
| `Vulnerable` | Player nhận DMG ×2 (120s) |
| `Sluggish` | Player controls reversed, DMG ×0.5 (20s) |
| `DoomCurse` | Player 1-hit KO cho tới khi giết 3 quái |

---

## 4. Boss Hiện Tại — Phân Tích Code

### 4.1 Boss Type: Abyss Wraith

```
┌─────────────────────────────────────────────┐
│        ABYSS WRAITH (Level 09 Final)        │
├─────────────────┬───────────────────────────┤
│ maxHealth       │ 600                       │
│ contactDamage   │ 25                        │
│ detectionRange  │ 12 units                  │
│ attackRange     │ 3 units                   │
│ moveSpeed       │ 3.0 (Phase 2+: ×1.3)      │
│ attackCooldown  │ 2.0s (Phase 3: ×0.6)      │
│ attackDamage    │ 20                        │
│ chargeSpeed     │ 8.0 (Phase 3: ×1.5)       │
│ chargeDuration  │ 0.5s                      │
│ awarenessReward │ +15 awareness on defeat   │
│ EXP Reward      │ 500 (15 orbs)             │
│ Scale           │ 2× normal enemy           │
└─────────────────┴───────────────────────────┘
```

### 4.2 Phase System (3 Phases)

```mermaid
stateDiagram-v2
    [*] --> Phase1: HP 100%→61%
    Phase1 --> Phase2: HP ≤ 60%
    Phase2 --> Phase3: HP ≤ 30%
    Phase3 --> Dead: HP ≤ 0
    
    Phase1: Phase 1 (Normal)
    Phase1: moveSpeed = 3.0
    Phase1: attackCooldown = 2.0s
    Phase1: Attacks: Melee, Charge
    
    Phase2: Phase 2 (Aggressive)  
    Phase2: moveSpeed = 3.9 (×1.3)
    Phase2: attackCooldown = 2.0s
    Phase2: Attacks: Melee, Charge, GroundSlam
    Phase2: Color → Orange
    
    Phase3: Phase 3 (Enraged)
    Phase3: moveSpeed = 3.9
    Phase3: attackCooldown = 1.2s (×0.6)
    Phase3: chargeSpeed = 12.0 (×1.5)
    Phase3: Attacks: Melee, Charge, GroundSlam
    Phase3: Color → Red
```

### 4.3 Các Đòn Tấn Công Hiện Tại

| # | Attack | DMG | Timing | Mô tả |
|---|---|---|---|---|
| 0 | **Melee** | 20 | 0.6s total | Đánh cận chiến trong `attackRange × 1.2` |
| 1 | **Charge** | Contact DMG 25 | 0.5s warn + 0.5s charge + 0.5s recovery | Lao về phía player, chớp vàng cảnh báo |
| 2 | **GroundSlam** | 40 (×2 DMG) | 0.5s up + 0.3s slam + 0.8s recovery | Nhảy lên rồi đập xuống, gây ScreenShake |

### 4.4 Hạn Chế Của Boss Hiện Tại (Lý Do Cần MLP)

| Vấn đề | Mô tả |
|---|---|
| ❌ **Random thuần** | Chọn đòn bằng `Random.Range(0, 2/3)` — không có chiến thuật |
| ❌ **Không đọc player** | Không biết player đang ở đâu, đang làm gì |
| ❌ **Dễ bị spam** | Player có thể dash-melee liên tục mà boss không biết đỡ |
| ❌ **Không adapt** | Phase chỉ tăng stats, không thay đổi strategy |
| ❌ **Predictable** | Sau 2-3 lần chơi, player đoán được pattern |

---

## 5. Player — Phân Tích Năng Lực

### 5.1 Các Hành Vi Player Mà Boss Cần "Đọc"

```
┌──────────────────────────────────────────────────┐
│          PLAYER BEHAVIOR SIGNALS                 │
├──────────────────────────────────────────────────┤
│ 1. Vị trí X, Y tương đối so với Boss             │
│ 2. Vận tốc di chuyển (đang chạy/đứng yên)        │
│ 3. Đang trên mặt đất hay trên không?             │
│ 4. Hướng nhìn (facing left/right)                │
│ 5. Thời gian kể từ lần đánh cuối                 │
│ 6. Thời gian kể từ lần dash cuối                 │
│ 7. HP hiện tại (% còn lại)                       │
│ 8. Đang trong I-Frames? (bất tử)                 │
│ 9. Có đang tấn công (animation attack)?          │
│ 10. Status effects hiện tại                      │
│ 11. Awareness Level (meta-narrative)             │
│ 12. Số lần chết tích lũy                         │
└──────────────────────────────────────────────────┘
```

### 5.2 Player "Weaknesses" (Điểm yếu boss có thể khai thác)

| Khoảnh khắc | Điểm yếu |
|---|---|
| **Sau Dash** | 0.5s cooldown, không dash lại được |
| **Khi tấn công** | Bị lock animation ~0.3s |
| **Trên không** | Không đổi hướng được, vulnerable |
| **HP thấp** | Player có xu hướng chơi rụt rè hơn |
| **Sau bị đánh** | I-Frames 1s nhưng bị knockback |

---

## 6. Thiết Kế Input/Output Cho MLP

### 6.1 Input Features (State Vector)

> [!IMPORTANT]
> Tổng cộng **16 features** đầu vào, tất cả được normalize về `[0, 1]` hoặc `[-1, 1]`.

| # | Feature | Range | Normalize | Mô tả |
|---|---|---|---|---|
| 0 | `dist_x` | [-100, 100] | ÷100 → [-1, 1] | Khoảng cách X (Boss → Player) |
| 1 | `dist_y` | [-20, 20] | ÷20 → [-1, 1] | Khoảng cách Y (Boss → Player) |
| 2 | `player_vx` | [-28, 28] | ÷28 → [-1, 1] | Vận tốc X của Player |
| 3 | `player_vy` | [-25, 25] | ÷25 → [-1, 1] | Vận tốc Y của Player |
| 4 | `player_hp` | [0, 240] | ÷240 → [0, 1] | HP hiện tại Player |
| 5 | `boss_hp` | [0, 600] | ÷600 → [0, 1] | HP hiện tại Boss |
| 6 | `boss_phase` | {1, 2, 3} | ÷3 → [0.33, 0.67, 1] | Phase hiện tại |
| 7 | `player_grounded` | {0, 1} | Giữ nguyên | Player đang trên mặt đất? |
| 8 | `player_attacking` | {0, 1} | Giữ nguyên | Player đang attack? |
| 9 | `player_dashing` | {0, 1} | Giữ nguyên | Player đang dash? |
| 10 | `player_iframes` | {0, 1} | Giữ nguyên | Player đang bất tử? |
| 11 | `atk_cooldown` | [0, 2] | ÷2 → [0, 1] | Cooldown đòn tiếp theo của Boss |
| 12 | `player_facing_boss` | {0, 1} | Giữ nguyên | Player đang nhìn về phía boss? |
| 13 | `awareness` | [0, 100] | ÷100 → [0, 1] | Awareness Level (meta) |
| 14 | `death_count` | [0, 100] | ÷100 → [0, 1] (clamp) | Tổng số lần chết |
| 15 | `player_berserk` | {0, 1} | Giữ nguyên | Player có đang Berserk? |

### 6.2 Output Actions (Action Space)

| # | Action | Mô tả |
|---|---|---|
| 0 | `IDLE` | Đứng yên, chờ thời cơ |
| 1 | `CHASE` | Di chuyển về phía Player |
| 2 | `RETREAT` | Lùi ra xa Player |
| 3 | `MELEE_ATTACK` | Đánh cận chiến |
| 4 | `CHARGE_ATTACK` | Lao về phía Player |
| 5 | `GROUND_SLAM` | Nhảy lên đập xuống |
| 6 | `DODGE_BACK` | Né lùi (tránh đòn player) |
| 7 | `FEINT` | Giả vờ tấn công rồi rút |

> **Tổng: 8 actions** — Output layer: Softmax(8)

### 6.3 Sơ Đồ Kiến Trúc Tổng Quan

```
                    ┌──────────────────────────┐
                    │   GAME STATE (mỗi frame) │
                    └─────────┬────────────────┘
                              │
                              ▼
                    ┌──────────────────────────┐
                    │  Feature Extraction (C#) │
                    │  16 floats, normalized   │
                    └─────────┬────────────────┘
                              │
                              ▼
                    ┌──────────────────────────┐
                    │     MLP Model (ONNX)     │
                    │  Input:  16 neurons      │
                    │  Hidden: 64 → 32         │
                    │  Output: 8 (Softmax)     │
                    └─────────┬────────────────┘
                              │
                              ▼
                    ┌──────────────────────────┐
                    │   Action Selection (C#)  │
                    │  argmax → execute action │
                    │  + safety checks         │
                    └──────────────────────────┘
```

---

## 7. Quy Trình Tạo Training Data

### 7.1 Phương Pháp: Rule-Based Expert System → Data Generation

Thay vì thu thập data từ gameplay thật (khó + chậm), ta sẽ:

1. **Viết Expert Rules** (quy tắc chuyên gia) mô tả boss "lý tưởng" nên làm gì
2. **Chạy simulation** tạo ra hàng nghìn game state (input)
3. **Label mỗi state** với action "đúng" theo expert rules (output)
4. **Train MLP** để học ánh xạ state → action

### 7.2 Expert Rules (Luật Chuyên Gia)

```python
def expert_decision(state):
    dist_x = state['dist_x']       # Khoảng cách X tới player
    dist_y = state['dist_y']       # Khoảng cách Y tới player
    abs_dist = abs(dist_x)
    player_hp = state['player_hp']
    boss_hp = state['boss_hp']
    phase = state['boss_phase']
    player_attacking = state['player_attacking']
    player_dashing = state['player_dashing']
    player_iframes = state['player_iframes']
    player_grounded = state['player_grounded']
    atk_cd = state['atk_cooldown']
    player_facing = state['player_facing_boss']
    player_berserk = state['player_berserk']
    awareness = state['awareness']
    
    # ═══════════════════════════════════════════════
    # RULE 1: Player đang I-Frames → RETREAT/IDLE
    # ═══════════════════════════════════════════════
    if player_iframes:
        if abs_dist < 3:
            return 'RETREAT'        # Tránh xa đợi hết I-Frames
        return 'IDLE'
    
    # ═══════════════════════════════════════════════
    # RULE 2: Player đang attack → DODGE hoặc phản đòn
    # ═══════════════════════════════════════════════
    if player_attacking and abs_dist < 4:
        if phase >= 2 and random() < 0.6:
            return 'DODGE_BACK'     # Phase 2+ biết né
        if phase >= 3 and random() < 0.3:
            return 'CHARGE_ATTACK'  # Phase 3 phản đòn charge
        return 'RETREAT'
    
    # ═══════════════════════════════════════════════
    # RULE 3: Player đang dash → đợi rồi tấn công
    # ═══════════════════════════════════════════════
    if player_dashing:
        return 'IDLE'               # Dash có I-Frames, đợi
    
    # ═══════════════════════════════════════════════
    # RULE 4: Trong tầm đánh + hết cooldown → TẤN CÔNG
    # ═══════════════════════════════════════════════
    if abs_dist <= 3 and atk_cd <= 0:
        if player_grounded and abs_dist <= 1.5:
            return 'MELEE_ATTACK'
        if not player_grounded and phase >= 2:
            return 'GROUND_SLAM'    # Đánh player trên không
        if abs_dist > 1.5:
            return 'CHARGE_ATTACK'
        return 'MELEE_ATTACK'
    
    # ═══════════════════════════════════════════════
    # RULE 5: Player HP thấp → Aggressive chase
    # ═══════════════════════════════════════════════
    if player_hp < 0.3 and abs_dist > 3:
        if phase >= 2:
            return 'CHARGE_ATTACK'  # Gấp gáp kết thúc
        return 'CHASE'
    
    # ═══════════════════════════════════════════════
    # RULE 6: Boss HP thấp → chơi phòng thủ hơn
    # ═══════════════════════════════════════════════
    if boss_hp < 0.3:
        if abs_dist < 2 and player_attacking:
            return 'DODGE_BACK'
        if abs_dist > 5:
            return 'IDLE'           # Giữ khoảng cách
        if atk_cd <= 0:
            return 'GROUND_SLAM'    # Hit-and-run
        return 'RETREAT'
    
    # ═══════════════════════════════════════════════
    # RULE 7: Feint (giả đòn)
    # ═══════════════════════════════════════════════
    if phase >= 3 and abs_dist < 5 and random() < 0.15:
        return 'FEINT'
    
    # ═══════════════════════════════════════════════
    # RULE 8: Player không nhìn boss → sneak attack
    # ═══════════════════════════════════════════════
    if not player_facing and abs_dist < 6 and atk_cd <= 0:
        return 'CHARGE_ATTACK'
    
    # ═══════════════════════════════════════════════
    # RULE 9: Meta-awareness → hành vi lạ
    # ═══════════════════════════════════════════════
    if awareness > 0.75 and random() < 0.1:
        return 'IDLE'               # Boss "tự hỏi" — dừng lại
    
    # ═══════════════════════════════════════════════
    # RULE 10: Default — CHASE
    # ═══════════════════════════════════════════════
    if abs_dist > 3:
        return 'CHASE'
    
    return 'IDLE'
```

### 7.3 Script Tạo Dataset

```python
# generate_training_data.py
import numpy as np
import pandas as pd
import random

def generate_state():
    """Sinh ngẫu nhiên 1 game state."""
    return {
        'dist_x':           random.uniform(-1, 1),
        'dist_y':           random.uniform(-1, 1),
        'player_vx':        random.uniform(-1, 1),
        'player_vy':        random.uniform(-1, 1),
        'player_hp':        random.uniform(0, 1),
        'boss_hp':          random.uniform(0, 1),
        'boss_phase':       random.choice([0.33, 0.67, 1.0]),
        'player_grounded':  random.choice([0, 1]),
        'player_attacking': random.choice([0, 1]),
        'player_dashing':   random.choice([0, 1]),
        'player_iframes':   random.choice([0, 1]),
        'atk_cooldown':     random.uniform(0, 1),
        'player_facing':    random.choice([0, 1]),
        'awareness':        random.uniform(0, 1),
        'death_count':      random.uniform(0, 1),
        'player_berserk':   random.choice([0, 1]),
    }

ACTION_MAP = {
    'IDLE': 0, 'CHASE': 1, 'RETREAT': 2, 'MELEE_ATTACK': 3,
    'CHARGE_ATTACK': 4, 'GROUND_SLAM': 5, 'DODGE_BACK': 6, 'FEINT': 7
}

# Sinh 50,000 samples
data = []
for _ in range(50000):
    state = generate_state()
    action = expert_decision(state)   # Hàm ở trên
    row = list(state.values()) + [ACTION_MAP[action]]
    data.append(row)

columns = list(generate_state().keys()) + ['action']
df = pd.DataFrame(data, columns=columns)
df.to_csv('boss_training_data.csv', index=False)
print(f"Generated {len(df)} samples")
```

---

## 8. Kiến Trúc Model MLP

### 8.1 Network Architecture

```
Input Layer:  16 neurons (game state)
     │
     ▼
Hidden 1:     64 neurons + ReLU + BatchNorm + Dropout(0.2)
     │
     ▼
Hidden 2:     32 neurons + ReLU + BatchNorm + Dropout(0.1)
     │
     ▼  
Output:       8 neurons + Softmax (action probabilities)
```

### 8.2 Training Script (PyTorch)

```python
# train_boss_mlp.py
import torch
import torch.nn as nn
import pandas as pd
from torch.utils.data import DataLoader, TensorDataset
from sklearn.model_selection import train_test_split

# ============================================================
# 1. LOAD DATA
# ============================================================
df = pd.read_csv('boss_training_data.csv')
X = df.iloc[:, :-1].values.astype('float32')
y = df['action'].values.astype('int64')

X_train, X_val, y_train, y_val = train_test_split(X, y, test_size=0.2, random_state=42)

train_ds = TensorDataset(torch.tensor(X_train), torch.tensor(y_train))
val_ds   = TensorDataset(torch.tensor(X_val), torch.tensor(y_val))
train_dl = DataLoader(train_ds, batch_size=256, shuffle=True)
val_dl   = DataLoader(val_ds, batch_size=256)

# ============================================================
# 2. MODEL
# ============================================================
class BossAI(nn.Module):
    def __init__(self):
        super().__init__()
        self.net = nn.Sequential(
            nn.Linear(16, 64),
            nn.ReLU(),
            nn.BatchNorm1d(64),
            nn.Dropout(0.2),
            
            nn.Linear(64, 32),
            nn.ReLU(),
            nn.BatchNorm1d(32),
            nn.Dropout(0.1),
            
            nn.Linear(32, 8),
        )
    
    def forward(self, x):
        return self.net(x)

model = BossAI()
criterion = nn.CrossEntropyLoss()
optimizer = torch.optim.Adam(model.parameters(), lr=0.001)
scheduler = torch.optim.lr_scheduler.StepLR(optimizer, step_size=30, gamma=0.5)

# ============================================================
# 3. TRAIN
# ============================================================
for epoch in range(100):
    model.train()
    total_loss = 0
    for X_b, y_b in train_dl:
        pred = model(X_b)
        loss = criterion(pred, y_b)
        optimizer.zero_grad()
        loss.backward()
        optimizer.step()
        total_loss += loss.item()
    
    # Validation
    model.eval()
    correct = 0
    total = 0
    with torch.no_grad():
        for X_b, y_b in val_dl:
            pred = model(X_b)
            correct += (pred.argmax(1) == y_b).sum().item()
            total += len(y_b)
    
    acc = correct / total
    scheduler.step()
    
    if (epoch + 1) % 10 == 0:
        print(f"Epoch {epoch+1}: loss={total_loss/len(train_dl):.4f}, val_acc={acc:.4f}")

# ============================================================       
# 4. EXPORT ONNX
# ============================================================
model.eval()
dummy = torch.randn(1, 16)
torch.onnx.export(
    model, dummy, "boss_ai.onnx",
    input_names=['state'],
    output_names=['action_probs'],
    dynamic_axes={'state': {0: 'batch'}, 'action_probs': {0: 'batch'}}
)
print("Exported boss_ai.onnx ✓")
```

### 8.3 Kỳ Vọng Kết Quả

| Metric | Target |
|---|---|
| Validation Accuracy | ≥ 85% |
| Model Size (ONNX) | < 50 KB |
| Inference Time | < 0.1ms per frame |
| Training Time | ~2–5 phút (CPU) |

---

## 9. Pipeline: Train → Export → Deploy

```mermaid
flowchart LR
    A[Expert Rules<br/>Python] --> B[Generate 50K<br/>Samples]
    B --> C[Train MLP<br/>PyTorch]
    C --> D[Export ONNX<br/>boss_ai.onnx]
    D --> E[Unity<br/>Assets/ML/]
    E --> F[BossMLPController.cs<br/>Inference]
    F --> G[Boss hành xử<br/>theo AI]
```

### Bước cụ thể:

1. **Python:** Chạy `generate_training_data.py` → `boss_training_data.csv`
2. **Python:** Chạy `train_boss_mlp.py` → `boss_ai.onnx`
3. **Unity:** Copy `boss_ai.onnx` vào `Assets/ML/boss_ai.onnx`
4. **Unity:** Cài package `com.unity.sentis` (hoặc `com.unity.barracuda`)
5. **Unity:** Tạo `BossMLPController.cs` kế thừa từ `BossController.cs`

---

## 10. Tích Hợp Vào Unity

### 10.1 Cài Đặt Unity Sentis

```
Unity Editor → Window → Package Manager → Add package by name:
com.unity.sentis
```

### 10.2 Script: BossMLPController.cs

```csharp
using UnityEngine;
using Unity.Sentis;

public class BossMLPController : BossController
{
    [Header("MLP Settings")]
    [SerializeField] private ModelAsset modelAsset;
    [SerializeField] private float decisionInterval = 0.2f; // Quyết định mỗi 0.2s
    
    private Worker worker;
    private float decisionTimer;
    
    // Action enum mapping
    private enum BossAction
    {
        Idle = 0,
        Chase = 1,
        Retreat = 2,
        MeleeAttack = 3,
        ChargeAttack = 4,
        GroundSlam = 5,
        DodgeBack = 6,
        Feint = 7
    }
    
    void Start()
    {
        base.Start();  // Giữ nguyên logic khởi tạo của BossController
        
        // Load ONNX model
        var model = ModelLoader.Load(modelAsset);
        worker = new Worker(model, BackendType.CPU);
    }
    
    void Update()
    {
        if (IsDead) return;
        
        decisionTimer -= Time.deltaTime;
        if (decisionTimer <= 0f)
        {
            decisionTimer = decisionInterval;
            MakeDecision();
        }
    }
    
    private void MakeDecision()
    {
        // 1. Thu thập state
        float[] state = CollectState();
        
        // 2. Inference
        using var inputTensor = new Tensor<float>(new TensorShape(1, 16), state);
        worker.Schedule(inputTensor);
        var output = worker.PeekOutput() as Tensor<float>;
        output.ReadbackAndClone();
        
        // 3. Chọn action (argmax)
        int bestAction = 0;
        float bestProb = output[0, 0];
        for (int i = 1; i < 8; i++)
        {
            if (output[0, i] > bestProb)
            {
                bestProb = output[0, i];
                bestAction = i;
            }
        }
        
        // 4. Thực thi action
        ExecuteAction((BossAction)bestAction);
    }
    
    private float[] CollectState()
    {
        Transform player = GameObject.FindWithTag("Player")?.transform;
        if (player == null) return new float[16];
        
        PlayerController pc = player.GetComponent<PlayerController>();
        Rigidbody2D playerRb = player.GetComponent<Rigidbody2D>();
        Vector2 playerVel = playerRb != null ? playerRb.linearVelocity : Vector2.zero;
        
        float[] state = new float[16];
        state[0]  = Mathf.Clamp((player.position.x - transform.position.x) / 100f, -1f, 1f);
        state[1]  = Mathf.Clamp((player.position.y - transform.position.y) / 20f, -1f, 1f);
        state[2]  = Mathf.Clamp(playerVel.x / 28f, -1f, 1f);
        state[3]  = Mathf.Clamp(playerVel.y / 25f, -1f, 1f);
        state[4]  = pc != null ? pc.HealthPercent : 1f;
        state[5]  = HealthPercent;
        state[6]  = currentPhase / 3f;
        state[7]  = /* player grounded */ 1f; // Cần expose từ PlayerController
        state[8]  = /* player attacking */ 0f;
        state[9]  = /* player dashing */ 0f;
        state[10] = /* player iframes */ 0f;
        state[11] = Mathf.Clamp(attackTimer / 2f, 0f, 1f);
        state[12] = (player.position.x > transform.position.x) == 
                    (player.localScale.x < 0) ? 1f : 0f;
        state[13] = StoryManager.GetAwarenessLevel() / 100f;
        state[14] = Mathf.Clamp(
                    (DialogueManager.Instance?.DeathCount ?? 0) / 100f, 0f, 1f);
        state[15] = StatusEffectManager.Instance?.isBerserk == true ? 1f : 0f;
        
        return state;
    }
    
    private void ExecuteAction(BossAction action)
    {
        switch (action)
        {
            case BossAction.Idle:
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
                break;
            case BossAction.Chase:
                MoveTowards(playerTransform.position);
                break;
            case BossAction.Retreat:
                MoveAway(playerTransform.position);
                break;
            case BossAction.MeleeAttack:
                if (attackTimer <= 0) StartCoroutine(MeleeAttack());
                break;
            case BossAction.ChargeAttack:
                if (attackTimer <= 0) StartCoroutine(ChargeAttack());
                break;
            case BossAction.GroundSlam:
                if (attackTimer <= 0) StartCoroutine(GroundSlamAttack());
                break;
            case BossAction.DodgeBack:
                DodgeBackward();
                break;
            case BossAction.Feint:
                StartCoroutine(FeintAttack());
                break;
        }
    }
    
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
    
    private IEnumerator FeintAttack()
    {
        // Giả vờ charge
        spriteRenderer.color = Color.yellow;
        yield return new WaitForSeconds(0.3f);
        spriteRenderer.color = new Color(0.8f, 0.2f, 0.2f);
        // Rồi lùi lại
        DodgeBackward();
        yield return new WaitForSeconds(0.5f);
    }
    
    void OnDestroy()
    {
        worker?.Dispose();
    }
}
```

### 10.3 Các Thuộc Tính Cần Expose Từ PlayerController

Để Boss AI đọc được trạng thái player, cần thêm vào `PlayerController.cs`:

```csharp
// Thêm các public properties
public bool IsGrounded => isGrounded;
public bool IsDashing => isDashing;
public bool IsInvincible => invincibilityTimer > 0;
public bool IsAttacking => /* track attack state */;
public bool IsFacingRight => isFacingRight;
```

---

## 11. Chiến Thuật Boss Nâng Cao

### 11.1 Behavior Matrix (Ma Trận Hành Vi)

```
                    Player HP High    Player HP Low
                   ┌────────────────┬──────────────────┐
  Boss HP High     │ Balanced play  │ Aggressive chase │
                   │ Mix all attacks│ Charge + Slam    │
                   ├────────────────┼──────────────────┤
  Boss HP Low      │ Defensive      │ All-in attack    │
                   │ Dodge + Feint  │ High risk plays  │
                   └────────────────┴──────────────────┘
```

### 11.2 Meta-Awareness Integration

| Awareness | Boss Behavior |
|---|---|
| 0–50 | Boss chiến đấu "bình thường" như NPC |
| 51–75 | Boss đôi khi dừng lại, nói "Why am I fighting?" |
| 76–90 | Boss có thể từ chối tấn công, dialogue thể hiện self-awareness |
| 91–100 | Boss phá vỡ pattern — hành vi unpredictable |

### 11.3 Phase-Specific MLP Behavior

| Phase | MLP Focus |
|---|---|
| Phase 1 | Ưu tiên `CHASE` + `MELEE` — đơn giản, dễ đọc |
| Phase 2 | Thêm `DODGE_BACK` + `CHARGE` — bắt đầu "thông minh" |
| Phase 3 | Full toolkit: `FEINT` + `GROUND_SLAM` — aggressive + tricky |

---

## 12. Kế Hoạch Kiểm Thử

### 12.1 Unit Tests (Python)

```python
def test_expert_rules():
    # Test: Player I-Frames → Boss should retreat/idle
    state = make_state(player_iframes=1, dist_x=0.02)
    assert expert_decision(state) in ['RETREAT', 'IDLE']
    
    # Test: Player attacking close → Boss should dodge
    state = make_state(player_attacking=1, dist_x=0.03, boss_phase=0.67)
    assert expert_decision(state) in ['DODGE_BACK', 'RETREAT', 'CHARGE_ATTACK']
    
    # Test: In range + no cooldown → Attack
    state = make_state(dist_x=0.02, atk_cooldown=0, player_iframes=0)
    assert expert_decision(state) in ['MELEE_ATTACK', 'CHARGE_ATTACK', 'GROUND_SLAM']
```

### 12.2 Gameplay Tests (Unity)

| Test | Kỳ vọng |
|---|---|
| Boss không đánh khi player I-Frames | ✅ Đợi hoặc lùi |
| Boss né khi player spam melee | ✅ Dodge/Retreat |
| Boss aggressive khi player HP thấp | ✅ Chase/Charge |
| Boss defensive khi boss HP thấp | ✅ Dodge/Feint |
| Boss dừng lại ở high awareness | ✅ Idle + dialogue |
| Boss Phase 3 nhanh hơn Phase 1 | ✅ Cooldown giảm |
| Inference không lag (<1ms) | ✅ Smooth 60fps |

### 12.3 Stress Test

- [ ] Chạy 100 trận boss fight liên tục, ghi log win rate
- [ ] Player thắng ~60-70% thời gian (fair but challenging)
- [ ] Không có trường hợp boss "đơ" (stuck in loop)
- [ ] Fallback về FSM nếu ONNX load fail

---

> [!CAUTION]
> **Lưu ý quan trọng:**
> - File ONNX phải đặt trong `Assets/ML/` và import đúng format
> - Cần cài `com.unity.sentis` từ Package Manager
> - Luôn có **fallback logic** (FSM gốc) phòng model fail
> - Test trên cả Windows build và Editor mode

---

## 📎 Tham Khảo Nhanh

| File | Đường dẫn |
|---|---|
| Boss hiện tại | `Assets/Scripts/Gameplay/BossController.cs` |
| Player | `Assets/Scripts/Gameplay/PlayerController.cs` |
| Enemy (tham khảo) | `Assets/Scripts/Gameplay/EnemyController.cs` |
| Story/Awareness | `Assets/Scripts/Managers/StoryManager.cs` |
| Status Effects | `Assets/Scripts/Managers/StatusEffectManager.cs` |
| Behavior Tracker | `Assets/Scripts/Gameplay/PlayerBehaviorTracker.cs` |
| Ending System | `Assets/Scripts/Managers/EndingManager.cs` |

---

*Tài liệu tạo bởi Antigravity AI — 01/04/2026*
*Pixel Abyss v1.0 — MLP Boss AI Design Document*
