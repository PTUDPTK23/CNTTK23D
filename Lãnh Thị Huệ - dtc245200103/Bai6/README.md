# Bài 6: Xử lý bất đồng bộ với hàng đợi và Worker Service (RabbitMQ)

- **Sinh viên:** Lãnh Thị Huệ
- **MSSV:** DTC245200103
- **Môn học:** Phát triển ứng dụng phân tán — ICTU

---

## 1. Kiến trúc & Luồng hoạt động (5 bước)

Hệ thống tách biệt rõ việc **nhận bài (nhanh)** và **chấm bài (chậm)** thông qua hàng đợi RabbitMQ (`edusubmit.grading.jobs`), giúp hai bên không phải chờ nhau (tách rời thời gian):

    [Sinh viên / Client]
            │
            │ 1. POST /api/submissions (JSON bài nộp)
            ▼
    [Submission.Api (Producer - cổng 5000)]
            │
            │ 2. Cấp submissionId, trả ngay HTTP 202 Accepted (~10 ms)
            │    kèm status: "Processing" và statusUrl
            │
            │ 3. Đóng gói GradingJobMessage (JSON) và publish (Persistent = true)
            ▼
    [RabbitMQ - Hàng đợi: edusubmit.grading.jobs]
            │
            │ 4. Giao thông điệp cho worker đang rảnh (BasicConsumeAsync, autoAck: false)
            ▼
    [Grading.Worker (Consumer - chạy nền)]
            │
            │ 5. Chấm bài (giả lập 2s) -> In kết quả -> Gửi BasicAckAsync để xóa khỏi hàng đợi
            ▼
        [Hoàn tất]

### Vì sao API trả `202 Accepted` thay vì `200 OK`?
- **`200 OK`** dùng khi server đã xử lý xong và trả kết quả ngay (ví dụ: đọc danh sách, hoặc gọi đồng bộ phải chờ 2 giây mới trả điểm).
- **`202 Accepted`** có nghĩa là **"đã tiếp nhận yêu cầu, đang xử lý nền và chưa xong"**. API chỉ cấp mã bài nộp, đẩy việc vào hàng đợi RabbitMQ rồi phản hồi ngay (~10 ms) kèm `statusUrl` (`/api/submissions/{id}`) để máy khách kiểm tra trạng thái sau. Thời gian chấm bài vẫn là 2 giây, nhưng thời gian chờ đã được dời khỏi kết nối HTTP sang tiến trình nền.

### Ý nghĩa của `Ready` và `Unacked` trên RabbitMQ Management
- **`Ready`:** Số lượng thông điệp đang nằm chờ trong hàng đợi, chưa có worker nào nhận.
- **`Unacked`:** Số lượng thông điệp đã được giao cho worker nhưng worker **chưa gửi `ACK` xác nhận** (đang xử lý dở). Nếu worker bị tắt trước khi `ACK`, broker sẽ tự động đưa thông điệp quay lại trạng thái `Ready` để giao cho worker khác (`Redelivered`).

---

## 2. Minh chứng Phần 2: `TaskQueueDemo`

### 2.1. Hàng đợi `demo.task.queue` khi chưa bật worker (`Ready = 5`, `Unacked = 0`)
Chạy `MessageSender` gửi 5 việc vào hàng đợi bền vững (`durable: true`, `Persistent = true`) khi chưa có consumer lắng nghe:

![Minh chứng 2.1 - Ready 5 trên RabbitMQ](images/anh1phan2.jpg)
)

### 2.2. Hai worker `W1` và `W2` chia đều công việc (`prefetch = 1`)
Cơ chế *competing consumers* kết hợp `BasicQosAsync(prefetchCount: 1)` giúp hai worker nhận việc xen kẽ nhau, mỗi việc chỉ được đúng một worker xử lý:
- **W1:** `TASK-0001`, `TASK-0003`, `TASK-0005`
- **W2:** `TASK-0002`, `TASK-0004`

![Minh chứng 2.2 - Hai worker W1 và W2 chia việc](images/anh2phan2.jpg)
### 2.3. Kiểm tra 3 ca nâng cao (Ưu tiên, Lỗi tạm thời, Thông điệp hỏng)
- **Ưu tiên cao (`gap`, ưu tiên 3):** Xử lý nhanh trong `1s` thay vì `2s`.
- **Lỗi tạm thời (`tam-thoi`):** `W1` nhận lần đầu gặp lỗi tạm → `nack, requeue=true` (trả lại hàng đợi) → `W2` nhận lại với nhãn `(GIAO LAI)` và xử lý xong (`ack`).
- **Thông điệp JSON hỏng (`hong`):** Từ chối bằng `nack, requeue=false` để không làm kẹt hàng đợi.

![Minh chứng 2.3 - 3 ca nâng cao](images/anh3phan2.jpg)
---

## 3. Minh chứng Phần 3: `AsyncQueueSubmissionSystem` (EduSubmit)

### 3.1. Chạy `Submission.Api` khi chưa bật worker (`Ready = 4`, `Unacked = 0`)
Gửi 4 lần `POST /api/submissions`, cả 4 đều trả về ngay **`202 Accepted`**, hàng đợi `edusubmit.grading.jobs` giữ an toàn 4 công việc:

![Minh chứng 3.1 - edusubmit.grading.jobs Ready 4](images/anh1phan3.jpg)
### 3.2. Bật `Grading.Worker` chấm 4 bài tồn đọng
Khi bật `Grading.Worker`, cả 4 bài tồn đọng (`1001` → `1004`) được rút ra chấm nền lần lượt (mỗi bài 2 giây) và in kết quả `score=8`, sau đó hàng đợi về `Ready = 0`, `Unacked = 0`:

![Minh chứng 3.2 - Grading.Worker chấm 4 bài](images/anh2phan3.jpg)
---

## 4. Bảng "Phá thử" (4 ca)

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
| :--- | :--- | :--- | :--- |
| **`POST` thiếu `answerText`** | API có thể lỗi hoặc worker gặp lỗi khi chấm | API trả `202`; worker bị lỗi `NullReferenceException` khi đọc `answerText.Trim()`, thông điệp kẹt ở `Unacked = 1` mãi | Không kiểm tra đầu vào ở API; worker lỗi trước khi kịp gọi `BasicAckAsync` |
| **Gửi JSON hỏng `{ abc`** | API từ chối | Minimal API trả **`400 Bad Request`**, không đẩy vào hàng đợi | Lỗi phân tích cú pháp JSON ngay tầng HTTP |
| **Tắt RabbitMQ rồi `POST`** | Không gửi được bài | API trả **`500 Internal Server Error`** (`BrokerUnreachableException`) | Phụ thuộc hệ thống chuyển sang message broker RabbitMQ |
| **Khai báo lại cùng tên hàng đợi với `durable: false`** | Ghi đè cấu hình cũ | Lỗi **`406 PRECONDITION_FAILED`** | Một hàng đợi đã tồn tại thì mọi bên khai báo phải khớp đúng tham số |

---

## 5. Câu hỏi bài tập (BT2 & BT4)

### BT2 — Bảng phân phối khi chạy 3 `Grading.Worker` cùng nghe một hàng đợi (gửi 10 bài)

| Worker | Số bài nhận | Ghi chú cơ chế |
| :--- | :---: | :--- |
| **Worker 1 (`W1`)** | 4 | Nhận xen kẽ theo tốc độ xử lý thật (*competing consumers*) |
| **Worker 2 (`W2`)** | 3 | Không nhận trùng bài với `W1` và `W3` |
| **Worker 3 (`W3`)** | 3 | Có thể mở rộng năng lực chấm chỉ bằng cách bật thêm worker mà không sửa code API |
| **Tổng cộng** | **10** | Mỗi thông điệp chỉ được giao cho đúng **1 worker** |

### BT4 — `Notification.Worker` nghe chung hàng đợi `edusubmit.grading.jobs`
- **Vấn đề:** Nếu hai dịch vụ khác nhau (`Grading.Worker` và `Notification.Worker`) cùng lắng nghe chung một hàng đợi `edusubmit.grading.jobs`, chúng sẽ **chia nhau** thông điệp thay vì cả hai cùng nhận (ví dụ `Notification.Worker` lấy mất 3/4 bài khiến 3 bài đó không bao giờ được chấm).
- **Cách sửa:** Sử dụng **Fanout Exchange** (mỗi dịch vụ sở hữu một hàng đợi riêng và cùng bind vào chung một exchange) để mỗi thông điệp được sao chép và gửi đầy đủ tới cả hai bên.

---

## 6. Cách chạy lại dự án

1. **Bật RabbitMQ:** `docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management`
2. **Chạy API (Terminal 2):** `cd AsyncQueueSubmissionSystem` rồi chạy `dotnet run --project src/Submission.Api --urls http://localhost:5000`
3. **Chạy Worker (Terminal 3):** `dotnet run --project src/Grading.Worker`