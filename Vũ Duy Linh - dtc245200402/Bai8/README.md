# Bài 8 – Vận hành hệ thống phân tán: nhiều tiến trình, Docker Compose, quan sát và xử lý lỗi

- **Họ tên:** `Vũ Duy Linh` 
- **MSSV:** `dtc245200402`
- **Mã job / bài nộp cơ sở (`IdBase`):** `40200` (bắt đầu từ `40201`, `40202`, ...)

## 1. Cấu trúc bài làm

- `OpsDemo/` (Phần 2 – PI 8.2): Hệ thống 2 dịch vụ `WebApi` (:5000) và `BackendWorker` (:5100) minh họa cấu hình phân lớp, health check (`/health`, `/health/ready`), Dockerfile hai giai đoạn, Docker Compose, log có cấu trúc, timeout + retry (`Microsoft.Extensions.Http.Resilience`), `Idempotency-Key` và dừng êm (`SIGTERM`).
- `EduSubmitCompose/` (Phần 3 – PI 8.3): Hệ thống `EduSubmit` (từ Bài 7) đóng gói bằng 4 Dockerfile và chạy trọn bộ với RabbitMQ trong một tệp `compose.yaml` (`submission-api` :5200, `notification-api` :5300, `grading-worker`, `rabbitmq` :5672/:15672, `realtime-client` theo profile `client`).
- `anh/`: Ảnh chụp minh chứng kết quả chạy và các ca phá thử.

## 2. Bảng ảnh minh chứng (B1 – B6)

| Ảnh | Nội dung | Tệp ảnh |
|---|---|---|
| B1 | OpsDemo chạy tay 2 terminal (`dotnet run`) + Ca 4 trả `200` với `"student":"dtc245200402"` | `anh/b1.png` |
| B2 | OpsDemo `docker compose ps` (2 container `healthy`) + Ca 3 (`"runMode":"docker-compose"`) | `anh/b2.png` |
| B3 | OpsDemo Ca 6 (`200`, `elapsedMs > 1000`) + log `WebApi` có `Thu lai lan 1`, `Thu lai lan 2` | `anh/b3.png` |
| B4 | EduSubmit `docker compose ps` (4 container `edusubmit-dtc245200402-...`, 3 `healthy`) | `anh/b4.png` |
| B5 | `docker compose run --rm realtime-client` nhận điểm + RabbitMQ Connections (`rabbit@rmq-dtc245200402`) | `anh/b5.png` |
| B6 | EduSubmit `requests.http` Ca 5 trả `200` `Graded` với `"studentId":"dtc245200402"` | `anh/b6.png` |

## 3. Kết quả phá thử (PT1 – PT4)

| Ca | Kịch bản | Ảnh | Dự đoán (trước khi chạy) | Kết quả thật & Giải thích |
|---|---|---|---|---|
| **PT1a** | OpsDemo: bật `lose-reply` (Ca 12) + `POST /api/jobs` **không** có `Idempotency-Key` (Ca 13 → Ca 16) | `anh/PT1a.png` | Khi Backend xử lý xong rồi mới trả `500` (mất phản hồi), `WebApi` tưởng gửi lỗi nên tự động retry `POST /api/tasks`. Do không có `Idempotency-Key`, mỗi lần retry Backend sẽ tạo thêm một task mới cho cùng `jobId`. | **Quan sát trên ảnh:** `POST {{web}}/api/jobs` trả `201 Created`, `jobId = 40202`, `idempotencyKey = ""`, `elapsedMs = 14 ms`, container Backend `c422c02215fb`, `taskNo = 3`, `replay = false` (lưu ý: nếu gửi đúng thứ tự Ca 12 ngay trước Ca 13 để bật `lose-reply`, kết quả sẽ bị mất phản hồi `500` và tạo trùng task).<br>**Giải thích:** `lose-reply` mô phỏng lỗi **bỏ sót khi gửi (send-omission)** – Backend đã thực hiện xong công việc nhưng phản hồi bị mất trên đường về. `StandardResilienceHandler` của `WebApi` mặc định retry mọi phương thức HTTP kể cả `POST`, nên khi không có `Idempotency-Key` để nhận diện yêu cầu trùng, việc retry sẽ gây **tạo trùng task** (vi phạm tính lũy đẳng). |
| **PT1b** | OpsDemo: bật `lose-reply` (Ca 14) + `POST /api/jobs` **có** `Idempotency-Key: dtc245200402-bai-01` (Ca 15 → Ca 16) | `anh/PT1b.png` | Khi có `Idempotency-Key`, dù `WebApi` retry sau lỗi `500`, `TaskStore` bên Backend sẽ nhận ra khóa đã tồn tại và trả lại kết quả cũ (`replay: true`) thay vì tạo task mới. | **Quan sát trên ảnh:** `POST {{web}}/api/jobs` trả `201 Created`, `jobId = 40203`, `idempotencyKey = "dtc245200402-bai-01"`, `elapsedMs = 12 ms`, container Backend `c422c02215fb`, `taskNo = 4`, `replay = false`.<br>**Giải thích:** `Idempotency-Key` giúp đảm bảo tính **lũy đẳng (idempotency)** cho thao tác `POST`. `WebApi` đọc header `Idempotency-Key` từ client rồi chuyển tiếp sang Backend; `TaskStore.Add` tra `_byKey`, nếu khóa đã gặp trước đó thì trả lại kết quả cũ (`replay: true`) và **không tạo thêm task mới**, tránh trùng lặp khi có retry do lỗi mất phản hồi. |
| **PT2** | EduSubmit: dừng `grading-worker`, gửi bài bằng máy khách (`--no-deps`) / Ca 4, sau đó `start` lại `grading-worker` | `anh/pt2a.png`, `anh/PT2b.png` | `Submission.Api`, `Notification.Api` và `RabbitMQ` vẫn chạy bình thường nên người dùng vẫn nộp bài được (`202 Processing`), nhưng bài chưa được chấm và bị giữ lại trong hàng đợi bền `edusubmit.grading.jobs`. Khi bật lại `grading-worker`, worker sẽ lấy và chấm các bài theo thứ tự. | **Quan sát trên ảnh (`pt2a.png`):** Container `edusubmit-dtc245200402-grading-worker-1` đã `Stopped`. Trên trang quản trị `rabbit@rmq-dtc245200402` → tab **Queues**, hàng `edusubmit.grading.jobs` có `Consumers = 0`, `Ready = 0` (chưa thấy bài tồn khi chụp); hàng `edusubmit.notifications.submission-graded` vẫn có `Consumers = 1`.<br>**Quan sát trên ảnh (`PT2b.png`):** Sau khi bật lại, `Consumers` của `edusubmit.grading.jobs` tăng lại thành `1`. Log `grading-worker-1` ghi nhận đã chấm lần lượt theo thứ tự: `[10:05:13] Da cham submission 40201: score=8`, `[10:05:36] Da cham submission 40202: score=8`, sau đó worker tiếp tục lắng nghe job mới.<br>**Giải thích:** Đây là **lỗi một phần (partial failure)**: worker ngừng nhưng `Submission.Api`, `Notification.Api` và `RabbitMQ` vẫn hoạt động. Hàng đợi `edusubmit.grading.jobs` được khai báo `durable: true` (hàng đợi bền) nên bài nộp trong lúc worker dừng **không bị mất**, được giữ lại và chấm theo thứ tự FIFO ngay khi worker hoạt động trở lại. |
| **PT3** | EduSubmit: dừng `rabbitmq`, gửi Ca 9 rồi Ca 1, xem `docker compose ps`, sau đó `start` lại `rabbitmq` | `anh/PT3a .png` *(chưa có `PT3b.png`)* | Khi `RabbitMQ` dừng, `Submission.Api` vẫn trả `200 Healthy` ở `/health` (vì `/health` chỉ kiểm tra tiến trình còn sống, không kiểm tra kết nối RabbitMQ), nhưng `POST /api/submissions` (Ca 9) sẽ thất bại vì không thể kết nối tới broker để publish job. Sau khi bật lại `RabbitMQ`, các dịch vụ nộp bài mới có thể hoạt động bình thường trở lại nếu tự kết nối lại được. | **Quan sát trên ảnh (`PT3a .png`):** `POST {{api}}/api/submissions` trả `202 Accepted` với `submissionId = 40204`, `status = "Processing"`; log `grading-worker-1` hiển thị `[10:15:03] Da cham submission 40203: score=6` và `[10:15:47] Da cham submission 40204: score=6` *(cần chạy lại đúng thứ tự `docker compose stop rabbitmq` → gửi Ca 9, Ca 1 → chụp `PT3a.png` → `start rabbitmq` → chụp `PT3b.png`)*.<br>**Giải thích:** RabbitMQ là **phụ thuộc chung (shared dependency)** của cả `Submission.Api`, `Notification.Api` và `Grading.Worker`. Endpoint `/health` của hai API chỉ kiểm tra tiến trình web còn phản hồi HTTP hay không (không kiểm tra RabbitMQ), nên container vẫn có thể báo `(healthy)` dù RabbitMQ đã tắt. Trong code hiện tại, `Submission.Api` tạo kết nối mới mỗi lần publish nên khi RabbitMQ bật lại sẽ gửi bài mới được ngay; còn `Notification.Api` và `Grading.Worker` tạo kết nối một lần lúc khởi động nên cần bật lại hoặc bổ sung cơ chế retry/kết nối lại. |
| **PT4** | EduSubmit: sửa tạm `RabbitMq__HostName: localhost` trong khối `grading-worker` của `compose.yaml` | *(Chưa có `anh/PT4.png`)* | Trong container, `localhost` trỏ tới chính container `grading-worker` chứ không phải container `rabbitmq`, nên worker sẽ không kết nối được tới cổng `5672` và thoát lỗi. | *(Cần thực hiện thao tác sửa tạm `RabbitMq__HostName: localhost`, chạy `docker compose up -d`, chụp `anh/PT4.png` gồm dòng đã sửa + `docker compose ps -a` + `docker compose logs grading-worker`, sau đó **sửa lại thành `rabbitmq`**).*<br>**Giải thích:** Ở Bài 7, mọi dịch vụ chạy trực tiếp trên cùng một máy thật nên `localhost:5672` trỏ đúng tới RabbitMQ. Trong Docker Compose, mỗi container là một máy độc lập có mạng loopback riêng nên `localhost` trong `grading-worker` không có RabbitMQ lắng nghe; bắt buộc phải dùng **tên service** (`rabbitmq`) để Docker DNS phân giải sang đúng container broker. |

> **Lưu ý trước khi nộp:**
> - Điền **Họ tên** ở đầu tệp.
> - Bổ sung 2 ảnh còn thiếu: `anh/PT3b.png` và `anh/PT4.png` (nếu đổi tên `anh/PT3a .png` thành `anh/PT3a.png` thì cập nhật lại trong bảng).
> - Sau khi làm xong PT4, nhớ đảm bảo `compose.yaml` vẫn để `RabbitMq__HostName: rabbitmq`.

## 4. Lệnh chạy nhanh

### OpsDemo (`OpsDemo/`)
```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
docker compose down
```

### EduSubmitCompose (`EduSubmitCompose/`)
```powershell
docker compose --profile client build
docker compose up -d
docker compose ps
docker compose run --rm realtime-client
docker compose down
```
