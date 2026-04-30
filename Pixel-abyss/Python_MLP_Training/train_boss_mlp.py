"""
train_boss_mlp.py
=================
Pixel Abyss — Abyss Wraith Boss AI
Train MLP model với PyTorch, xuất ra boss_ai.onnx

Chạy: python train_boss_mlp.py
Output: boss_ai.onnx, training_report.png
"""

import os
import time
import torch
import torch.nn as nn
import pandas as pd
import numpy as np
import matplotlib.pyplot as plt
from torch.utils.data import DataLoader, TensorDataset
from sklearn.model_selection import train_test_split
from sklearn.metrics import classification_report, confusion_matrix

# ─────────────────────────────────────────────────────────────
# CONFIG
# ─────────────────────────────────────────────────────────────
DATA_PATH   = os.path.join(os.path.dirname(__file__), 'boss_training_data.csv')
MODEL_PATH  = os.path.join(os.path.dirname(__file__), 'boss_ai.onnx')
REPORT_PATH = os.path.join(os.path.dirname(__file__), 'training_report.png')

N_FEATURES  = 16
N_ACTIONS   = 8
BATCH_SIZE  = 256
EPOCHS      = 100
LR          = 0.001
DEVICE      = 'cuda' if torch.cuda.is_available() else 'cpu'

ACTION_NAMES = ['IDLE', 'CHASE', 'RETREAT', 'MELEE_ATTACK',
                'CHARGE_ATTACK', 'GROUND_SLAM', 'DODGE_BACK', 'FEINT']


# ─────────────────────────────────────────────────────────────
# MODEL ARCHITECTURE: 16 → 64 → 32 → 8
# ─────────────────────────────────────────────────────────────
class BossAI_MLP(nn.Module):
    """
    MLP cho Abyss Wraith Boss AI.
    Input: 16 game state features (normalized)
    Output: 8 action probabilities (Softmax)
    """
    def __init__(self):
        super().__init__()
        self.net = nn.Sequential(
            # Hidden Layer 1
            nn.Linear(N_FEATURES, 64),
            nn.ReLU(),
            nn.BatchNorm1d(64),
            nn.Dropout(0.2),

            # Hidden Layer 2
            nn.Linear(64, 32),
            nn.ReLU(),
            nn.BatchNorm1d(32),
            nn.Dropout(0.1),

            # Output Layer
            nn.Linear(32, N_ACTIONS),
            # Note: KHÔNG dùng Softmax ở đây vì CrossEntropyLoss đã tích hợp sẵn
        )

    def forward(self, x):
        return self.net(x)

    def predict_action(self, state_array: np.ndarray) -> int:
        """Inference nhanh: nhận 1D numpy array, trả về action id."""
        self.eval()
        with torch.no_grad():
            tensor = torch.tensor(state_array, dtype=torch.float32).unsqueeze(0)
            logits = self(tensor)
            return logits.argmax(dim=1).item()


# ─────────────────────────────────────────────────────────────
# LOAD DATA
# ─────────────────────────────────────────────────────────────
def load_data():
    if not os.path.exists(DATA_PATH):
        raise FileNotFoundError(
            f" Không tìm thấy training data!\n"
            f"   Hãy chạy trước: python generate_training_data.py"
        )

    print(f"[1/5] Đang load data từ: {DATA_PATH}")
    df = pd.read_csv(DATA_PATH)
    print(f"      Loaded {len(df):,} samples, {len(df.columns)} columns")

    X = df.iloc[:, :-1].values.astype('float32')
    y = df['action'].values.astype('int64')

    X_train, X_val, y_train, y_val = train_test_split(
        X, y, test_size=0.2, random_state=42, stratify=y
    )

    train_ds = TensorDataset(torch.tensor(X_train), torch.tensor(y_train))
    val_ds   = TensorDataset(torch.tensor(X_val),   torch.tensor(y_val))
    train_dl = DataLoader(train_ds, batch_size=BATCH_SIZE, shuffle=True,  num_workers=0)
    val_dl   = DataLoader(val_ds,   batch_size=BATCH_SIZE, shuffle=False, num_workers=0)

    print(f"      Train: {len(X_train):,}  |  Val: {len(X_val):,}")
    return train_dl, val_dl, X_val, y_val


# ─────────────────────────────────────────────────────────────
# TRAIN LOOP
# ─────────────────────────────────────────────────────────────
def train(model, train_dl, val_dl):
    criterion = nn.CrossEntropyLoss()
    optimizer = torch.optim.Adam(model.parameters(), lr=LR, weight_decay=1e-5)
    scheduler = torch.optim.lr_scheduler.CosineAnnealingLR(optimizer, T_max=EPOCHS)

    history = {'train_loss': [], 'val_acc': []}
    best_acc = 0.0
    best_state = None

    print(f"\n[2/5] Bắt đầu train trên {DEVICE.upper()}  ({EPOCHS} epochs)")
    print(f"      Model params: {sum(p.numel() for p in model.parameters()):,}")
    print("─" * 55)

    start = time.time()
    for epoch in range(EPOCHS):
        # --- Train ---
        model.train()
        total_loss = 0.0
        for X_b, y_b in train_dl:
            X_b, y_b = X_b.to(DEVICE), y_b.to(DEVICE)
            optimizer.zero_grad()
            loss = criterion(model(X_b), y_b)
            loss.backward()
            nn.utils.clip_grad_norm_(model.parameters(), 1.0)
            optimizer.step()
            total_loss += loss.item()

        avg_loss = total_loss / len(train_dl)

        # --- Validate ---
        model.eval()
        correct = total = 0
        with torch.no_grad():
            for X_b, y_b in val_dl:
                X_b, y_b = X_b.to(DEVICE), y_b.to(DEVICE)
                preds = model(X_b).argmax(dim=1)
                correct += (preds == y_b).sum().item()
                total   += len(y_b)

        val_acc = correct / total
        scheduler.step()

        history['train_loss'].append(avg_loss)
        history['val_acc'].append(val_acc)

        # Lưu model tốt nhất
        if val_acc > best_acc:
            best_acc = val_acc
            best_state = {k: v.clone() for k, v in model.state_dict().items()}

        if (epoch + 1) % 10 == 0:
            elapsed = time.time() - start
            lr_now = optimizer.param_groups[0]['lr']
            print(f"  Epoch {epoch+1:3d}/{EPOCHS} │ "
                  f"loss={avg_loss:.4f} │ "
                  f"val_acc={val_acc:.4f} │ "
                  f"lr={lr_now:.6f} │ "
                  f"⏱ {elapsed:.1f}s")

    print("─" * 55)
    print(f"Best Val Accuracy: {best_acc:.4f} ({best_acc*100:.2f}%)")

    # Khôi phục best model
    model.load_state_dict(best_state)
    return history, best_acc


# ─────────────────────────────────────────────────────────────
# EVALUATION
# ─────────────────────────────────────────────────────────────
def evaluate(model, X_val, y_val):
    print(f"\n[3/5] Đánh giá chi tiết...")
    model.eval()
    with torch.no_grad():
        tensor = torch.tensor(X_val, dtype=torch.float32).to(DEVICE)
        preds = model(tensor).argmax(dim=1).cpu().numpy()

    all_labels = list(range(N_ACTIONS))
    print("\n  Classification Report:")
    print(classification_report(
        y_val, preds,
        labels=all_labels,
        target_names=ACTION_NAMES,
        zero_division=0
    ))

    # Confusion matrix
    cm = confusion_matrix(y_val, preds, labels=all_labels)
    print("  Confusion Matrix (rows=actual, cols=predicted):")
    print(f"  {'':>16}", end="")
    for name in ACTION_NAMES:
        print(f" {name[:6]:>6}", end="")
    print()
    for i, row in enumerate(cm):
        print(f"  {ACTION_NAMES[i]:>16}", end="")
        for val in row:
            print(f" {val:6d}", end="")
        print()

    return preds


# ─────────────────────────────────────────────────────────────
# EXPORT ONNX
# ─────────────────────────────────────────────────────────────
def export_onnx(model):
    print(f"\n[4/5] Xuất ONNX model...")
    model.eval()
    model.cpu()

    dummy_input = torch.randn(1, N_FEATURES)

    torch.onnx.export(
        model,
        dummy_input,
        MODEL_PATH,
        export_params=True,
        opset_version=17,
        do_constant_folding=True,
        input_names=['game_state'],
        output_names=['action_logits'],
        dynamic_axes={
            'game_state':    {0: 'batch_size'},
            'action_logits': {0: 'batch_size'}
        }
    )

    size_kb = os.path.getsize(MODEL_PATH) / 1024
    print(f"Exported: {MODEL_PATH}")
    print(f"Size: {size_kb:.1f} KB (target < 50 KB)")

    # Verify bằng onnxruntime
    try:
        import onnxruntime as ort
        sess = ort.InferenceSession(MODEL_PATH)
        dummy_np = np.random.randn(1, N_FEATURES).astype(np.float32)

        import time
        t0 = time.perf_counter()
        for _ in range(1000):
            out = sess.run(None, {'game_state': dummy_np})
        elapsed_ms = (time.perf_counter() - t0) / 1000 * 1000

        best_action = np.argmax(out[0][0])
        print(f"      ONNX Runtime OK ✓")
        print(f"      Inference time: {elapsed_ms:.4f} ms/call (target < 0.1 ms)")
        print(f"      Test output action: {ACTION_NAMES[best_action]} (id={best_action})")
    except ImportError:
        print("  ⚠ onnxruntime chưa cài, bỏ qua verify (pip install onnxruntime)")


# ─────────────────────────────────────────────────────────────
# PLOT TRAINING HISTORY
# ─────────────────────────────────────────────────────────────
def plot_history(history, best_acc):
    fig, (ax1, ax2) = plt.subplots(1, 2, figsize=(12, 4))
    fig.suptitle('Abyss Wraith Boss AI — Training Report', fontsize=14, fontweight='bold')

    epochs = range(1, len(history['train_loss']) + 1)

    ax1.plot(epochs, history['train_loss'], '#E74C3C', linewidth=2)
    ax1.set_title('Training Loss')
    ax1.set_xlabel('Epoch')
    ax1.set_ylabel('CrossEntropy Loss')
    ax1.grid(True, alpha=0.3)

    ax2.plot(epochs, [a * 100 for a in history['val_acc']], '#3498DB', linewidth=2)
    ax2.axhline(y=85, color='#2ECC71', linestyle='--', alpha=0.7, label='Target 85%')
    ax2.axhline(y=best_acc * 100, color='#E74C3C', linestyle='--', alpha=0.7,
                label=f'Best {best_acc*100:.1f}%')
    ax2.set_title('Validation Accuracy')
    ax2.set_xlabel('Epoch')
    ax2.set_ylabel('Accuracy (%)')
    ax2.legend()
    ax2.grid(True, alpha=0.3)
    ax2.set_ylim(0, 105)

    plt.tight_layout()
    plt.savefig(REPORT_PATH, dpi=150, bbox_inches='tight')
    plt.close()
    print(f"Training chart: {REPORT_PATH}")


# ─────────────────────────────────────────────────────────────
# QUICK INFERENCE DEMO
# ─────────────────────────────────────────────────────────────
def demo_inference(model):
    """Test inference với các tình huống thực tế."""
    print(f"\n[5/5] Demo Inference — Kiểm tra các tình huống combat:")
    print("─" * 60)

    scenarios = [
        {
            'name': 'Player đang I-Frames (vừa bị đánh)',
            'state': [0.01, 0.01, 0.0, 0.0, 0.7, 0.8, 0.33, 1, 0, 0, 1, 0.5, 1, 0.2, 0.1, 0],
            'expect': 'RETREAT hoặc IDLE'
        },
        {
            'name': 'Player HP thấp (20%), Boss Phase 2',
            'state': [0.5, 0.0, 0.3, 0.0, 0.2, 0.5, 0.67, 1, 0, 0, 0, 0.0, 1, 0.3, 0.2, 0],
            'expect': 'CHARGE_ATTACK hoặc CHASE'
        },
        {
            'name': 'Boss HP thấp (15%), Phase 3',
            'state': [0.02, 0.0, 0.0, 0.0, 0.8, 0.15, 1.0, 1, 1, 0, 0, 0.5, 1, 0.4, 0.3, 0],
            'expect': 'DODGE_BACK hoặc RETREAT'
        },
        {
            'name': 'Player quay lưng chạy trốn',
            'state': [0.04, 0.0, -0.5, 0.0, 0.6, 0.7, 0.67, 1, 0, 0, 0, 0.0, 0, 0.2, 0.1, 0],
            'expect': 'CHARGE_ATTACK (sneak)'
        },
        {
            'name': 'Player Berserk, gần boss',
            'state': [0.03, 0.0, 0.8, 0.0, 0.9, 0.6, 0.67, 1, 1, 0, 0, 0.3, 1, 0.2, 0.1, 1],
            'expect': 'DODGE_BACK'
        },
        {
            'name': 'Awareness cao (>75%), xa player',
            'state': [0.8, 0.0, 0.0, 0.0, 0.9, 0.7, 0.33, 1, 0, 0, 0, 0.5, 1, 0.9, 0.0, 0],
            'expect': 'IDLE (meta-awareness pause)'
        },
        {
            'name': 'Phase 3, gần nhau, không cooldown',
            'state': [0.02, 0.0, 0.0, 0.0, 0.6, 0.1, 1.0, 1, 0, 0, 0, 0.0, 1, 0.3, 0.5, 0],
            'expect': 'MELEE_ATTACK hoặc FEINT'
        },
    ]

    model.eval()
    for sc in scenarios:
        state = np.array(sc['state'], dtype=np.float32)
        action_id = model.predict_action(state)
        action_name = ACTION_NAMES[action_id]

        # Get probabilities
        with torch.no_grad():
            logits = model(torch.tensor(state).unsqueeze(0))
            probs = torch.softmax(logits, dim=1)[0]
        top_prob = probs[action_id].item() * 100

        print(f"{sc['name']}")
        print(f"Quyết định: [{action_name}]  ({top_prob:.1f}%)")
        print(f"Kỳ vọng: {sc['expect']}")
        print()


# ─────────────────────────────────────────────────────────────
# MAIN
# ─────────────────────────────────────────────────────────────
def main():
    print("=" * 60)
    print("PIXEL ABYSS — Abyss Wraith Boss AI Trainer")
    print("MLP: 16 → 64 → 32 → 8 (Softmax)")
    print("=" * 60)
    print(f"Device: {DEVICE.upper()}")
    print()

    # 1. Load data
    train_dl, val_dl, X_val, y_val = load_data()

    # 2. Train
    model = BossAI_MLP().to(DEVICE)
    history, best_acc = train(model, train_dl, val_dl)

    # 3. Evaluate
    evaluate(model, X_val, y_val)

    # 4. Export ONNX
    export_onnx(model)

    # 5. Plot
    plot_history(history, best_acc)

    # 6. Demo
    demo_inference(model)

    # Kết quả cuối
    print("=" * 60)
    print(f"HOÀN TẤT!")
    print(f"Best Accuracy : {best_acc*100:.2f}% (target ≥ 85%)")
    status = "ĐẠT" if best_acc >= 0.85 else "CHƯA ĐẠT (cần thêm data/epochs)"
    print(f"Trạng thái    : {status}")
    print(f"\nOutput files:")
    print(f"boss_training_data.csv  (training data)")
    print(f"boss_ai.onnx            (copy vào Assets/ML/ trong Unity)")
    print(f"training_report.png     (biểu đồ training)")
    print("=" * 60)
    print("\nBước tiếp theo trong Unity:")
    print("1. Copy boss_ai.onnx → Assets/ML/boss_ai.onnx")
    print("2. Window → Package Manager → com.unity.sentis")
    print("3. Gắn BossMLPController.cs vào Boss GameObject")


if __name__ == '__main__':
    main()
