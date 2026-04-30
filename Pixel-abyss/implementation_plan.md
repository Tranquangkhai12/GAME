# Kế hoạch điều chỉnh AI Boss (DarkWolf 2D)

Dựa trên bộ Asset giới hạn của Boss (chỉ có `Attack`, `Damage`, `Death`, `Idle`, `Run`, `Walk`), chúng ta sẽ loại bỏ hoàn toàn các hành động hư cấu (GroundSlam, ChargeAttack, DodgeBack, Feint) và thiết kế lại logic AI sao cho tập trung vào **chiến thuật di chuyển** và **tính chủ động trong tấn công**.

## User Review Required

> [!IMPORTANT]
> - Chúng ta sẽ giảm số lượng Action từ 8 xuống còn 5 Action cốt lõi để mô hình AI học nhanh hơn và phù hợp 100% với Sprite có sẵn.
> - Xin vui lòng xem qua các `Luật Chuyên Gia` mới bên dưới. Nếu bạn thấy hợp lý, mình sẽ tiến hành tự động thay đổi code Python và C# bằng hệ thống agent nội bộ!

## Proposed Changes

### Thay Đổi Action Space (Từ 8 xuống 5)

| Nút output | Tên Action | Animation dùng | Ý nghĩa chiến thuật |
|---|---|---|---|
| 0 | `IDLE` | Idle | Đứng chờ nạp Stamina / chờ Player hết I-frame |
| 1 | `WALK_TOWARDS` | Walk | Đi lại gần từ từ (áp lực chậm, an toàn) |
| 2 | `RUN_TOWARDS` | Run | Chạy dốc sức áp sát (áp lực mạnh) |
| 3 | `RUN_AWAY` | Run (hướng ngược lại) | Bỏ chạy để kéo giãn khoảng cách (hit & run) |
| 4 | `ATTACK` | Attack | Đứng tung đòn sát thương |

### Thiết kế lại Expert Rules (Luật AI)
File `generate_training_data.py` sẽ được định hình lại theo các trường hợp sau:

1. **Boss yếu máu (< 30%)**: 
   - Boss sẽ kích hoạt chế độ "Khát máu + Bỉ ổi". Nếu Player đang trúng đòn hoặc lơ đễnh: Boss sẽ `RUN_TOWARDS` và `ATTACK` liên tục (đánh dồn dập).
   - Ngược lại nếu Player đang xông tới vung kiếm: Boss lập tức `RUN_AWAY` để kéo giãn khoảng cách nạp cooldown. (Cấu trúc Hit & Run).
2. **Player máu thấp (< 30%)**: Boss đánh hơi thấy con mồi yếu, 100% kích hoạt `RUN_TOWARDS` để dồn ép.
3. **Player đang có I-Frame (Bất tử do Dash)**: Boss sẽ `IDLE` hoặc `RUN_AWAY` chờ hết I-Frame để khỏi đánh phí sức.
4. **Giữ khoảng cách an toàn**: Nếu ở xa, dùng `WALK_TOWARDS`. Nếu ở quá xa, dùng `RUN_TOWARDS`.
5. **Trong tầm đánh**: Đủ Cooldown -> `ATTACK`. Chưa đủ Cooldown -> `RUN_AWAY`.

---

### Python AI (Data & Training)

#### [MODIFY] D:\Game\Pixel-abyss\AI_Boss\generate_training_data.py
- Viết lại toàn bộ hàm `expert_decision(state)` khớp với 5 quy tắc mới.
- Rút gọn `ACTION_MAP` về danh sách 5 hành động.

#### [MODIFY] D:\Game\Pixel-abyss\AI_Boss\train_boss_mlp.py
- Chỉnh sửa Neural Network Architecture ở lớp Output (`nn.Linear(32, 5)`).

---

### C# Unity Controller

#### [MODIFY] D:\Game\Pixel-abyss\Assets\Scripts\Gameplay\BossMLPController.cs
- Sửa đổi Output shape: Chạy vòng lặp nhận diện output từ `0` đến `4`.
- Xóa các Coroutine như `GroundSlamAttack`, `FeintAttack`, thay bằng hàm xử lý `RunAway()`, `RunTowards()` và `WalkTowards()`.
- Gắn trigger kích hoạt animation khớp với DarkWolf (`"Idle"`, `"Walk"`, `"Run"`, `"Attack"`).

## Open Questions

> [!TIP]
> Bạn có muốn thay đổi thông số Tốc độ chạy (`moveSpeed` / `chargeSpeed`) ở trong Unity hay giữ nguyên bản gốc? 

## Verification Plan

### Automated Tests
1. Chạy ngầm kịch bản `generate_training_data.py` để nhào nặn 50.000 data CSV mới.
2. Chạy ngầm `train_boss_mlp.py` xuất ra "bộ não" `.onnx` mới nhất.

### Manual Verification
1. Bạn mở Unity -> Nhấn Play dũng cảm vác kiếm chém Boss.
2. Chờ xem lúc Boss tụt xuống máu đỏ, nó có bỏ chạy cong đuôi (`RUN_AWAY`) khi bạn lao vào, rồi lập tức quay lại cào (`ATTACK`) khi bạn bị dính mệt không!
