# Báo Cáo Thực Hành Bài 6: RabbitMQ & Xử Lý Bất Đồng Bộ (.NET)

## 1. Minh chứng chạy được (`CD1`, `CD2`)
- **Terminal chạy đúng các project (`Submission.Api`, `Grading.Worker`, `TaskProcessor`):**
  ![CD1](anh/CD1.png)
- **Trang quản trị RabbitMQ Queues hiển thị `Ready` và `Unacked`:**
  ![CD2](anh/CD2.png)

---

## 2. Trả lời 3 câu hỏi giải thích

### Câu 1: Vì sao `POST /api/submissions` trả về `202 Accepted` thay vì `200 OK`?
- Trong kiến trúc xử lý bất đồng bộ với hàng đợi, khi sinh viên nộp bài, `Submission.Api` chỉ làm nhiệm vụ tiếp nhận, cấp mã `submissionId` và đẩy thông điệp công việc vào hàng đợi RabbitMQ (`edusubmit.grading.jobs`), sau đó phản hồi ngay sau khoảng ~10 ms mà **chưa thực hiện chấm điểm ngay**.
- Mã HTTP **`202 Accepted`** mang ý nghĩa *"Yêu cầu đã được tiếp nhận hợp lệ và đang được xử lý ở tiến trình nền (`status: Processing`), người dùng có thể kiểm tra lại kết quả sau qua `statusUrl`"*. Cách này giúp giải phóng kết nối HTTP ngay lập tức, tránh nghẽn luồng chính và chịu được tải đột biến khi hàng trăm sinh viên nộp bài cùng lúc.

### Câu 2: Ý nghĩa của `Ready` và `Unacked` trên trang quản trị RabbitMQ
- **`Ready` (Sẵn sàng):** Là số lượng thông điệp đã được Producer đẩy vào hàng đợi và đang nằm chờ sẵn trong RabbitMQ để giao cho Worker lấy về xử lý. Khi chưa bật Worker, cột `Ready` sẽ tăng lên đúng bằng số bài nộp.
- **`Unacked` (Chưa xác nhận):** Là số lượng thông điệp mà RabbitMQ đã giao cho Worker và Worker đang xử lý dở, **chưa gọi `BasicAckAsync`**. RabbitMQ vẫn giữ bản sao của các tin này; nếu Worker bị tắt đột ngột trước khi Ack, RabbitMQ sẽ tự động chuyển các tin từ `Unacked` quay lại `Ready` để giao cho Worker khác, đảm bảo không mất dữ liệu.

### Câu 3: Khi nhiều Worker cùng đọc một hàng đợi & Thiết kế khi thêm `Notification.Worker`
- **Nhiều Worker cùng đọc chung một hàng đợi:** RabbitMQ áp dụng mô hình **Competing Consumers** (cạnh tranh tiêu thụ) và phân phối luân phiên (**Round-Robin**). Mỗi thông điệp chỉ được giao cho **duy nhất một Worker** xử lý (không bao giờ chấm trùng 2 lần). Khi kết hợp với `BasicQosAsync(prefetchCount: 1)`, mỗi Worker chỉ cầm tối đa 1 việc tại một thời điểm, làm xong và gửi `Ack` mới nhận việc tiếp theo giúp chia tải công bằng.
- **Nếu thêm `Notification.Worker` (gửi email/thông báo cho sinh viên):** **Không** cho `Notification.Worker` đọc chung hàng đợi `edusubmit.grading.jobs` với `Grading.Worker` (vì hai worker cùng một queue sẽ chia nhau tin nhắn, khiến bài được chấm thì mất thông báo và ngược lại). Thay vào đó, phải dùng **Exchange kiểu `fanout`** để nhân bản sự kiện ra **2 hàng đợi riêng biệt**: `edusubmit.grading.jobs` (cho `Grading.Worker`) và `edusubmit.notifications` (cho `Notification.Worker`) để cả hai cùng nhận đủ 100% thông điệp.

---

## 3. Bảng thực nghiệm "Phá thử" (`PT1` – `PT4`)

| Mã | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh minh chứng |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **PT1** | **Gửi thiếu `answerText` trong JSON** | API vẫn nhận bài (`202`), nhưng Worker chấm sẽ gặp lỗi và không xác nhận xong. | API trả **`202 Accepted`**, đẩy vào queue; Worker báo lỗi (`NullReferenceException`) và treo **`Unacked = 1`**. | API không kiểm tra dữ liệu đầu vào (`answerText` bị `null`), còn Worker bị văng lỗi trước khi kịp gọi `BasicAckAsync` nên tin kẹt mãi ở `Unacked`. | ![PT1](anh/PT1.png) |
| **PT2** | **Tắt RabbitMQ (`docker stop`) rồi gọi `POST /api/submissions`** | API không thể kết nối tới broker nên sẽ báo lỗi máy chủ `500`. | API trả về lỗi **`500 Internal Server Error`** kèm ngoại lệ **`BrokerUnreachableException`**. | Khi chuyển sang giao tiếp qua hàng đợi, API phụ thuộc trực tiếp vào Broker lúc đẩy việc; nếu Broker sập thì không thể tiếp nhận bài mới. | ![PT2](anh/PT2.png) |
| **PT3** | **Tắt `Grading.Worker` giữa lúc đang chấm (`Ctrl+C`), bật Worker khác (`W2`)** | Bài đang chấm dở chưa Ack sẽ quay lại hàng đợi và được `W2` nhận lại. | `Unacked = 1` chuyển về **`Ready = 1`**; khi bật `W2`, bài được giao lại với cờ **`GIAO LAI`** (`Redelivered`) và chấm xong. | Nhờ cấu hình `autoAck: false`, RabbitMQ chỉ xóa tin khi nhận được `BasicAckAsync`; khi kết nối TCP của `W1` đứt, broker tự trả tin về hàng đợi. | ![PT3a](anh/PT3a.png)<br>![PT3b](anh/PT3b.png) |
| **PT4** | **Tắt Worker, nộp 3 bài liên tiếp, sau đó bật lại Worker** | Cả 3 bài nằm chờ an toàn trong hàng đợi và được chấm hết khi bật lại Worker. | Lúc tắt Worker: API trả `202` x 3, queue giữ **`Ready = 3`**. Khi bật lại Worker: tự động chấm lần lượt cả 3 bài về **`Ready = 0`**. | Hàng đợi đóng vai trò bộ đệm tách rời thời gian (*temporal decoupling*), lưu trữ bền vững các công việc cho đến khi Worker sẵn sàng hoạt động trở lại. | ![PT4a](anh/PT4a.png)<br>![PT4b](anh/PT4b.png) |
