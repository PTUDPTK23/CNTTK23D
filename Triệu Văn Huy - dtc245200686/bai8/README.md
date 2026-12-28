# Bài 8: Đóng gói và vận hành EduSubmit bằng Docker Compose

- **Họ và tên:** Triệu Văn Huy
- **MSSV:** `dtc245200686`
- **Mã bài nộp bắt đầu:** `68601`
- **Môi trường:** .NET 10.0, Docker Compose, RabbitMQ (`rabbitmq:3-management`), SignalR

---

## 1. Kiến trúc hệ thống & dịch vụ

| Dịch vụ | Container | Cổng host → container | Health check | Ghi chú |
| :--- | :--- | :--- | :--- | :--- |
| `rabbitmq` | `edusubmit-dtc245200686-rabbitmq-1` | `5672->5672`, `15672->15672` | `healthy` | Broker trung tâm (`rabbit@rmq-dtc245200686`) |
| `submission-api` | `edusubmit-dtc245200686-submission-api-1` | `5200->8080` | `healthy` | Nhận bài nộp (`POST /api/submissions`), đẩy job vào hàng đợi |
| `notification-api` | `edusubmit-dtc245200686-notification-api-1` | `5300->8080` | `healthy` | Nghe sự kiện `submission.graded`, đẩy SignalR & cung cấp API xem điểm |
| `grading-worker` | `edusubmit-dtc245200686-grading-worker-1` | *(không mở cổng)* | `Up` | Đọc job từ `edusubmit.grading.jobs`, chấm ~2s rồi phát sự kiện |
| `realtime-client` | *(profile `client`, chạy bằng `run --rm`)* | *(không mở cổng)* | *(thoát sau khi nhận điểm)* | Kết nối SignalR tới `notification-api:8080/hubs/submissions` |

---

## 2. Cách chạy hệ thống

Từ thư mục `bai8/EduSubmitCompose`:

```powershell
# Build image (kèm profile client)
docker compose --profile client build

# Khởi động 4 dịch vụ nền
docker compose up -d

# Kiểm tra trạng thái container
docker compose ps -a

# Chạy máy khách kiểm thử luồng SignalR
docker compose run --rm realtime-client

# Dừng và dọn dẹp
docker compose down
```

---

## 3. Các lỗi đã gặp và cách khắc phục

1. **Xung đột cổng `5672` và `15672`:**
   - **Nguyên nhân:** Container cũ tên `rabbitmq` (`rabbitmq:3-management`) vẫn đang chạy và chiếm cả hai cổng.
   - **Khắc phục:** Dừng/xóa container cũ bằng `docker stop rabbitmq` (hoặc `docker rm -f rabbitmq`) rồi chạy lại `docker compose up -d`.

2. **`notification-api` ở trạng thái `unhealthy` và `/health` trả `404`:**
   - **Nguyên nhân:** `src/Notification.Api/Program.cs` thiếu nhánh thoát sớm `if (args.Contains("--health"))`, thiếu `app.MapHealthChecks("/health");` và thiếu `return 0;` sau `app.Run();`. Khi Docker chạy probe `--health`, ứng dụng khởi động lại Kestrel gây lỗi `address already in use` trên cổng `8080`.
   - **Khắc phục:** Bổ sung đủ 3 phần trên vào `src/Notification.Api/Program.cs`, build lại bằng `docker compose up -d --build notification-api`. Kết quả `/health` trả `HTTP/1.1 200 OK` (`Healthy`).

3. **`grading-worker` thoát lỗi `Exited (139)` ngay khi khởi động:**
   - **Nguyên nhân:** `src/Grading.Worker/Program.cs` dòng 8 đọc biến `Environment.GetEnvironmentVariable("RabbitMq_HostName")` (chỉ **1** dấu gạch dưới `_`), trong khi `compose.yaml` truyền `RabbitMq__HostName` (**2** dấu gạch dưới `__`). Do đó worker rơi về giá trị mặc định `localhost` và không kết nối được tới container `rabbitmq`.
   - **Khắc phục:** Đổi thành `Environment.GetEnvironmentVariable("RabbitMq__HostName") ?? "localhost"` (commit `f0a6164`), build lại `grading-worker`.

---

## 4. Kết quả kiểm thử E7 (`requests.http`)

| Ca | Yêu cầu | Kết quả thực tế | Trạng thái |
| :-: | :--- | :--- | :-: |
| 1 | `GET http://localhost:5200/health` | `200 OK` — `Healthy` | Đạt |
| 2 | `GET http://localhost:5300/health` | `200 OK` — `Healthy` | Đạt |
| 3 | `GET http://localhost:5300/` | `200 OK` — `"student":"dtc245200686"`, `"machine":"0bf0e20a5c23"` | Đạt |
| 4 | `POST http://localhost:5200/api/submissions` | `202` — `"status":"Processing"` | Đạt |
| 5 | `GET http://localhost:5300/api/submissions/{id}/notifications` | `200 OK` — `"status":"Graded"`, `score=8` | Đạt |
| 6 | `GET http://localhost:5200/api/submissions/{id}` | `200 OK` — `"status":"Processing"` (đúng thiết kế Bài 7) | Đạt |
| 7 | `GET http://localhost:5200/api/submissions/99999` | `404 Not Found` | Đạt |
| 8 | `POST http://localhost:5200/api/submissions` (JSON hỏng) | `400 Bad Request` | Đạt |

---

## 5. Kết quả các ca phá thử (PT)

### PT2: Dừng `grading-worker`, nộp bài tạo tồn đọng rồi bật lại

- **Dự đoán trước khi chạy:**
  - Khi `grading-worker` tắt, API vẫn nhận bài (`202 Processing`), `realtime-client` sẽ bị quá thời gian chờ điểm.
  - Bài nộp không bị mất mà nằm chờ trên hàng đợi `edusubmit.grading.jobs` (`Consumers = 0`).
  - Khi bật lại worker, các bài tồn sẽ được chấm lần lượt theo thứ tự FIFO.
- **Kết quả thực tế quan sát được:**
  - Dừng worker bằng `docker compose stop grading-worker`.
  - Chạy `docker compose run --rm --no-deps realtime-client`: nộp bài **`68605`** lúc `11:51:47` (`Processing`), quá 15 giây báo `Qua thoi gian cho thong bao SubmissionGraded.`
  - Gửi thêm 2 lần `POST /api/submissions`: đều trả **`202 Processing`** với mã **`68606`** và **`68607`**.
  - Khi bật lại bằng `docker compose start grading-worker`, worker chấm đủ cả 3 bài đúng thứ tự FIFO, cách nhau đúng **2 giây**:
    - `[11:57:43] Da cham submission 68605: score=8. Da phat event submission.graded.`
    - `[11:57:45] Da cham submission 68606: score=8. Da phat event submission.graded.`
    - `[11:57:47] Da cham submission 68607: score=8. Da phat event submission.graded.`
  - `notification-api` nhận lại đầy đủ sự kiện `submission.graded` và chuyển tiếp qua SignalR tới nhóm `submission:68606`, `submission:68607`.
- **Giải thích:**
  - Không mất bài vì hàng đợi `edusubmit.grading.jobs` khai báo bền (`durable: true`) và worker xác nhận thủ công (`autoAck: false`, chỉ `BasicAck` sau khi chấm và phát sự kiện xong).
  - Đây là ví dụ của **lỗi một phần** (*partial failure*): một worker dừng không làm sập API tiếp nhận bài, hàng đợi đóng vai trò bộ đệm tách rời tốc độ nhận bài và tốc độ chấm.

### PT3: Dừng `rabbitmq` (message broker trung tâm)

- **Dự đoán trước khi chạy:**
  - Vì `Submission.Api` gọi thẳng tới RabbitMQ không có bộ đệm cục bộ, nộp bài mới khi `rabbitmq` tắt sẽ thất bại (`5xx`).
  - Sau khi bật lại `rabbitmq`, hệ thống cần kiểm tra xem các dịch vụ có tự khôi phục hay cần khởi động lại.
- **Kết quả thực tế quan sát được:**
  - Dừng broker bằng `docker compose stop rabbitmq`.
  - Khởi động lại bằng `docker compose start rabbitmq`, chờ `rabbitmq-1` chuyển `Healthy` (`13.0s`).
  - Chạy lại `docker compose run --rm realtime-client` để kiểm chứng hồi phục:
    - `[12:03:56] Da nop submission 68608, status=Processing`
    - `[12:03:58] SignalR: submission 68608 da cham xong, score=8`
- **Giải thích & so sánh với PT2:**
  - Ở **PT2** (dừng `grading-worker`), `rabbitmq` vẫn sống nên API vẫn nhận bài bình thường (`202 Processing`) và xếp hàng đợi an toàn.
  - Ở **PT3** (dừng `rabbitmq`), `rabbitmq` đóng vai trò **điểm lỗi đơn** (*Single Point of Failure* — SPOF) của toàn luồng xử lý vì cả `Submission.Api`, `Grading.Worker` và `Notification.Api` đều phụ thuộc trực tiếp vào kết nối tới broker.

---

## 6. Lịch sử chấm điểm ghi nhận trong log (`grading-worker`)

| Mã bài | Thời điểm chấm | Điểm |
| :-: | :-: | :-: |
| `68601` | `11:38:01` | `8` |
| `68602` | `11:38:41` | `8` |
| `68603` | `11:45:00` | `8` |
| `68604` | `11:46:19` | `8` |
| `68605` | `11:57:43` | `8` |
| `68606` | `11:57:45` | `8` |
| `68607` | `11:57:47` | `8` |
| `68608` | `12:03:58` | `8` |

---

## 7. Danh sách ảnh chụp hiện có

Các ảnh đang lưu trong thư mục `bai8/photo/`:
- `B1.png`, `B2.png`, `B4.png`, `B5.png`, `B6.png`
- `PT2a.png`, `PT2b.png`, `PT3.png`