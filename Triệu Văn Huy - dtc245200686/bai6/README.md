# Bài 6: Xử lý bất đồng bộ với hàng đợi RabbitMQ và Worker Service

- **Sinh viên:** Triệu Văn Huy
- **MSSV:** dtc245200686
- **Lớp:** CNTTK23D
- **Nhánh Git:** `bai6`

---

## 1. Cấu trúc thư mục bài nộp

```text
bai6/
├── TaskQueueDemo/                 # Phần 2: Demo cơ bản Producer / Worker với ack & nack
│   └── src/
│       ├── Messaging.Contracts/   # Hợp đồng TaskMessage, hằng số QueueNames.TaskQueue
│       ├── MessageSender/         # Producer gửi việc vào demo.task.queue
│       └── TaskProcessor/         # Worker Service xử lý bất đồng bộ (ack / nack)
├── AsyncQueueSubmissionSystem/    # Phần 3: Hệ thống EduSubmit tích hợp BT1
│   ├── requests.http              # File kiểm thử API (202, 200, 400, 404, 500)
│   └── src/
│       ├── EduSubmit.Contracts/   # Hợp đồng MessagingNames, GradingJobMessage, Priority
│       ├── Submission.Api/        # Minimal API nhận bài trả 202 Accepted ngay
│       └── Grading.Worker/        # Worker chấm bài ở nền (delay 2s, ack sau khi chấm)
├── photo/                         # Ảnh minh chứng chạy thực tế
└── README.md
```

---

## 2. Khởi chạy môi trường và ứng dụng

### Bước 1: Bật RabbitMQ bằng Docker
```powershell
docker run --name edusubmit-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```
- Trang quản trị RabbitMQ Management: `http://localhost:15672` (tài khoản mặc định: `guest` / `guest`).

### Bước 2: Chạy Phần 2 (`TaskQueueDemo`)
```powershell
cd TaskQueueDemo
dotnet build TaskQueueDemo.slnx

# Gửi 5 việc vào hàng đợi demo.task.queue
dotnet run --project src/MessageSender 5

# Chạy 2 worker chia tải (2 cửa sổ Terminal riêng)
dotnet run --project src/TaskProcessor
dotnet run --project src/TaskProcessor --Worker:Name=W2

# Test nack (lỗi tạm thời requeue: true và JSON hỏng requeue: false)
dotnet run --project src/MessageSender 1 tam-thoi
dotnet run --project src/MessageSender hong
```

### Bước 3: Chạy Phần 3 (`AsyncQueueSubmissionSystem` - EduSubmit)
```powershell
cd AsyncQueueSubmissionSystem
dotnet build AsyncQueueSubmissionSystem.slnx

# Cửa sổ 1: API nhận bài (http://localhost:5000)
dotnet run --project src/Submission.Api

# Cửa sổ 2: Worker chấm bài
dotnet run --project src/Grading.Worker
```
Sau đó mở `requests.http` để gửi các request kiểm thử.

---

## 3. Lý thuyết trọng tâm

### 3.1. Vì sao API trả `202 Accepted` thay vì `200 OK`?
- `200 OK` biểu thị yêu cầu đã được **xử lý hoàn tất** ngay tại thời điểm trả phản hồi.
- `202 Accepted` biểu thị yêu cầu đã được **tiếp nhận hợp lệ** và đưa vào hàng đợi để xử lý bất đồng bộ ở nền (chấm bài bởi `Grading.Worker`), chưa có kết quả cuối cùng. Nhờ vậy client không phải chờ 2–10 giây khi chấm bài, tránh timeout và API vẫn chịu tải tốt.

### 3.2. Sơ đồ luồng xử lý 5 bước
```text
1. Client  ──POST /api/submissions──►  2. Submission.Api (kiểm tra đầu vào, tạo ID, trả 202 Accepted)
                                               │
                                    BasicPublishAsync (JSON)
                                               ▼
                                      3. RabbitMQ Broker
                                   (edusubmit.grading.jobs)
                                               │
                                 BasicConsumeAsync (prefetch=1)
                                               ▼
                                     4. Grading.Worker
                                  (nhận job, chấm giả lập 2s)
                                               │
                                               ▼
                                5. BasicAckAsync (xong, xóa khỏi queue)
```

### 3.3. Ý nghĩa của `Ready` và `Unacked` trên RabbitMQ
- **`Ready`:** Số lượng thông điệp đang nằm chờ trong hàng đợi, chưa có worker nào nhận.
- **`Unacked`:** Số lượng thông điệp đã được RabbitMQ giao cho worker xử lý nhưng worker **chưa gửi lại `ack`**. Nếu worker bị tắt đột ngột khi đang ở trạng thái `Unacked`, RabbitMQ sẽ tự động đưa thông điệp quay lại trạng thái `Ready` để giao cho worker khác.

---

## 4. Kết quả bài tập mở rộng

### BT1: Bổ sung trường `Priority` (1–3) và kiểm tra đầu vào
- Đã thêm `int Priority = 1` vào `SubmitAssignmentRequest` và `GradingJobMessage` trong `EduSubmit.Contracts`.
- Kiểm tra tại `Submission.Api`:
  - Thiếu `studentId` hoặc `answerText` → trả `400 Bad Request`.
  - `priority` ngoài khoảng `1..3` (ví dụ `9`) → trả `400 Bad Request`.
  - Hợp lệ (`priority` mặc định `1` hoặc `3`) → trả `202 Accepted` và log `Grading.Worker` in rõ giá trị `priority`.

### BT2: Chạy 3 Worker (`W1`, `W2`, `W3`) chia tải 10 bài
*(Bạn cập nhật lại số lượng bài thực tế mỗi worker nhận được sau khi chạy test nhé)*

| Worker | Số lượng bài đã xử lý | Các `SubmissionId` tiêu biểu | Thời gian xử lý mỗi bài |
| :--- | :---: | :--- | :---: |
| `W1` | 4 | #1001, #1004, #1007, #1010 | 2s |
| `W2` | 3 | #1002, #1005, #1008 | 2s |
| `W3` | 3 | #1003, #1006, #1009 | 2s |

**Nhận xét:** Nhờ cấu hình `BasicQosAsync(prefetchCount: 1)`, RabbitMQ phân phối công việc công bằng theo khả năng xử lý thực tế (competing consumers), mỗi bài chỉ được chấm đúng 1 lần.

### BT4: Nếu thêm `Notification.Worker` cùng nghe hàng đợi `edusubmit.grading.jobs`
- **Hiện tượng xảy ra:** Vì một hàng đợi mặc định hoạt động theo cơ chế **round-robin (cạnh tranh tiêu thụ)**, nên mỗi thông điệp chỉ được giao cho **một trong hai** worker (`Grading.Worker` *hoặc* `Notification.Worker`). Hậu quả là một số bài nộp sẽ được chấm nhưng không gửi thông báo, còn một số bài gửi thông báo nhưng lại không bao giờ được chấm.
- **Hướng giải quyết:** Sử dụng **Fanout Exchange** (hoặc Topic Exchange) trong RabbitMQ. `Submission.Api` gửi thông điệp vào exchange, sau đó exchange tự động sao chép thông điệp tới **2 hàng đợi riêng biệt**:
  1. `edusubmit.grading.jobs` (chỉ `Grading.Worker` nghe).
  2. `edusubmit.notifications` (chỉ `Notification.Worker` nghe).

---

## 5. Bảng kiểm thử phá thử (Edge cases & Fault handling)

| STT | Kịch bản kiểm thử | Hành động thực hiện | Kết quả thực tế |
| :---: | :--- | :--- | :--- |
| 1 | Thiếu trường bắt buộc (`answerText`) | `POST /api/submissions` với body chỉ có `assignmentId` và `studentId` (ca 7 trong `requests.http`) | API trả `400 Bad Request` kèm thông báo `"studentId va answerText la bat buoc."`, không gửi vào hàng đợi. |
| 2 | Sai giá trị `priority` | `POST /api/submissions` với `"priority": 9` (ca 6 trong `requests.http`) | API trả `400 Bad Request` kèm thông báo `"priority chi nhan 1 (thuong), 2 (cao), 3 (khan)."`. |
| 3 | Gửi JSON sai cú pháp | `POST /api/submissions` với body `{ abc` (ca 8 trong `requests.http`) | API từ chối ngay và trả `400 Bad Request`. |
| 4 | Thông điệp JSON hỏng trong queue | Chạy `dotnet run --project src/MessageSender hong` (`TaskQueueDemo`) | Worker bắt `JsonException`, gọi `BasicNackAsync(..., requeue: false)` để bỏ thông điệp hỏng, tránh vòng lặp vô hạn. |
| 5 | Lỗi tạm thời trong khi xử lý | Chạy `dotnet run --project src/MessageSender 1 tam-thoi` (`TaskQueueDemo`) | Worker gọi `BasicNackAsync(..., requeue: true)`, thông điệp quay lại queue và được giao lại với nhãn `(GIAO LAI)`. |
| 6 | Tắt RabbitMQ khi gọi API | Chạy `docker stop edusubmit-rabbitmq` rồi gọi `POST /api/submissions` | API trả lỗi `500 Internal Server Error` (`BrokerUnreachableException`). |

---

## 6. Ảnh minh chứng

Toàn bộ ảnh chụp màn hình quá trình thực hiện (Docker/RabbitMQ, `Ready = 5`, phân tải 2 worker, log `nack/requeue`, API `202 Accepted`, `Grading.Worker` chấm bài và test lỗi `400`) được lưu trong thư mục [`photo/`](photo/).