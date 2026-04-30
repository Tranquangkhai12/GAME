Viewed pixel_abyss_mlp_boss_ai.md:1-800

Để triển khai (deploy) và sử dụng MLP Boss AI cho Abyss Wraith trong Pixel Abyss, bạn cần thực hiện theo quy trình gồm 2 giai đoạn chính: **Huấn luyện mô hình (Python)** và **Tích hợp vào Game (Unity)**. 

Dưới đây là các bước chi tiết để bạn triển khai hệ thống này dựa trên tài liệu thiết kế của bạn:

### Giai đoạn 1: Tạo dữ liệu và Huấn luyện mô hình (Python)

1. **Tạo dữ liệu huấn luyện (Training Data Generation):**
   - Thay vì thu thập dữ liệu từ người chơi thực (rất mất thời gian), hệ thống AI này sử dụng "Expert Rules" (Luật chuyên gia). Bạn sẽ viết các quy tắc (ví dụ: máu người chơi thấp thì Boss đuổi theo, người chơi đang dash thì Boss chờ...).
   - Chạy script tạo dữ liệu (ví dụ: `generate_training_data.py`). Script này sẽ sinh ra hàng chục nghìn trạng thái ngẫu nhiên (state) và gán nhãn hành động (action) theo luật để xuất ra file `boss_training_data.csv`.

2. **Huấn luyện MLP và Xuất file ONNX:**
   - Chạy file `train_boss_mlp.py` (mà bạn đang mở). Script này sử dụng PyTorch để đọc file CSV hướng dẫn mạng nơ-ron (Multi-Layer Perceptron) học cách rẽ nhánh (map 16 thông số đầu vào thành 1 trong 8 hành động đầu ra).
   - Sau khi train xong, mô hình PyTorch sẽ được export ra định dạng chuẩn **ONNX** (mặc định tên là `boss_ai.onnx`). Đây là định dạng mà Unity có thể đọc được.

### Giai đoạn 2: Tích hợp vào game (Unity)

1. **Cài đặt thư viện Unity Sentis:**
   - Mở Unity Editor.
   - Trỏ tới **Window -> Package Manager**. Nhấn dấu **+** -> **Add package by name...**
   - Điền id package: `com.unity.sentis` và tiến hành cài đặt. Đây là thư viện Neural Network inference chính thức của Unity thay thế cho Barracuda.

2. **Đưa mô hình vào Project:**
   - Copy file `boss_ai.onnx` vừa tạo ở bước trên thả vào thư mục assets của Unity (Khuyến cáo đặt trong `Assets/ML/`).

3. **Gắn Script điều khiển (C#):**
   - Thay vì dùng `BossController.cs` cũ chạy AI ngẫu nhiên, bạn sẽ dùng `BossMLPController.cs` (script này kế thừa từ con Boss cũ để dùng lại các hàm di chuyển, tấn công).
   - Kéo prefab Boss cuối (*Abyss Wraith*) ra màn hình và xóa script `BossController` cũ -> gắn `BossMLPController` vào.
   - Tại Component `BossMLPController` trong Inspector, gán file `boss_ai.onnx` vào mục **Model Asset**.

### Cơ chế hoạt động trong Code Unity (BossMLPController):
- **Thu thập States (`CollectState`):** Cứ mỗi 0.2s (hoặc mỗi frame), script sẽ đọc 16 thông số từ Game (khoảng cách x, y, máu boss, máu player, player có đang bất tử, cấp độ cốt truyện Awareness, v.v.) và chuẩn hóa tất cả về khoảng `[-1, 1]` hoặc `[0, 1]`.
- **Suy luận (`Inference`):** 16 thông số này được nạp vào Sentis Worker (chạy trên CPU) dưới dạng Vector(16). Model Onnx sẽ tính toán và trả về mảng 8 giá trị đại diện cho phần trăm thực hiện của 8 hành động.
- **Thực thi (`ExecuteAction`):** Lấy hành động có tỉ lệ lớn nhất (argmax) và ra lệnh cho Boss thực hiện chiêu thức tương ứng (Đứng yên, lao vào chém, nện xuống đất, lùi lại, giả vờ tấn công, v.v.).

Cách triển khai này rất linh hoạt vì nếu sau này bạn muốn thay đổi độ thông minh của boss, bạn chỉ cần sửa file Python, train lại xuất file `.onnx` rồi ném đè vào Unity là boss sẽ học được chiêu thức mới mà không cần phải viết lại quá nhiều code C# Unity! Bạn có thắc mắc chi tiết ở phần bước nào không?