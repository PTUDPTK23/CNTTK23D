# Bài 8 — Vận hành hệ thống phân tán

**Sinh viên:** Trần Văn Thưởng · **MSSV:** `dtc245200499`

Bài gồm hai solution: `OpsDemo` minh họa vận hành và lỗi có kiểm soát giữa WebApi/BackendWorker; `EduSubmitCompose` đóng gói API nộp bài, RabbitMQ, worker chấm, Notification API và máy khách.

## Chạy nhanh

Cần .NET 10 và Docker Desktop đang chạy. Từ mỗi thư mục solution:

```powershell
docker compose up -d --build
docker compose ps
```

Với EduSubmitCompose, build thêm máy khách rồi chạy một lượt:

```powershell
docker compose --profile client build
docker compose run --rm realtime-client
```

OpsDemo mở WebApi ở `http://localhost:5000`, BackendWorker ở `http://localhost:5100`. EduSubmitCompose mở Submission.Api ở `http://localhost:5200`, Notification.Api ở `http://localhost:5300`, RabbitMQ UI ở `http://localhost:15672` (`guest/guest`). Mỗi thư mục có `requests.http`; kết thúc bằng `docker compose down`.

## Ba câu hỏi thiết kế

1. **Image và container khác nhau thế nào?** Image là gói chỉ đọc gồm ứng dụng và runtime; container là tiến trình tạo từ image. Để đưa code mới vào container, chạy lại `docker compose up -d --build`. Hai image OpsDemo và bốn image EduSubmit đều dùng Dockerfile nhiều giai đoạn: SDK build, runtime chạy.
2. **Vì sao `RabbitMq__HostName` là `rabbitmq`, không phải `localhost`?** Trong container, `localhost` trỏ về chính container. Docker Compose phân giải tên service `rabbitmq` tới broker trên mạng nội bộ. Khi chạy trực tiếp trên máy host, mặc định `localhost` mới đúng.
3. **PT1 tạo trùng job ra sao?** Trong lần chạy Compose thật, job `49901` không có khóa tạo task `1`, backend làm mất phản hồi, retry tạo task `2` cho cùng job. Job `49902` có khóa `dtc245200499-bai8-01` tạo task `3`; lần retry nhận `replay=true`, không tạo task thứ tư. Đây là lỗi mất phản hồi sau khi server đã xử lý. Idempotency-Key cho phép server trả kết quả cũ khi nhận lại cùng yêu cầu.

## Số liệu chạy thật

- OpsDemo: `docker compose ps` cho thấy hai container `healthy`. `/api/config` trả `runMode=docker-compose`, backendUrl `http://backendworker:8080`. `/api/status` trả HTTP 200 và có MSSV `dtc245200499` cùng mã container.
- Retry OpsDemo: hai lỗi 503 được phục hồi trong khoảng 1,7 giây; backend chậm 3 giây làm lần gọi đầu chạm timeout 2 giây rồi retry; vượt bốn lần gọi trả 503 sau khoảng 3,5 giây.
- EduSubmitCompose: bốn container khởi động, RabbitMQ cùng hai API `healthy`, worker `Up`. Máy khách container nộp bài `49901`, nhận HTTP 202 và điểm 8; API nộp bài tiếp tục báo `Processing`, kết quả `Graded` nằm ở Notification API.
- PT2: khi worker dừng, queue bền giữ 3 message (`messages_ready=3`, `consumers=0`). Bật lại worker thì cả ba bài `49902`–`49904` được chấm và phát kết quả.
- PT3: dừng RabbitMQ, hai API vẫn trả `/health=Healthy`, còn POST nộp bài trả HTTP 503. Bật broker lại, worker kết nối lại và máy khách nhận kết quả bài mới `49907`.
- PT4: sửa worker thành `RabbitMq__HostName: localhost` làm container thoát khi kết nối thất bại; trả giá trị về `rabbitmq` thì worker trở lại `Up`.
- Build .NET cho cả hai solution đều có 0 warning, 0 error. Docker build cả hai OpsDemo images và bốn EduSubmit images thành công. `docker compose config --quiet` hợp lệ cho cả hai.

## Bảng phá thử

| Ca | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích |
|---|---|---|---|
| PT1a | Mất phản hồi và retry POST không khóa sẽ tạo task trùng | Job `49901`: task `1` và `2` | Omission khi gửi; POST chưa lũy đẳng |
| PT1b | Retry cùng khóa chỉ trả kết quả đã lưu | Job `49902`: task `3`, retry `replay=true` | Server lũy đẳng theo khóa |
| PT2 | Worker dừng thì API ngừng nhận bài | API vẫn 202; queue giữ 3; bật worker chấm đủ `49902`–`49904` | Lỗi một phần; queue bền tách thời gian |
| PT3 | RabbitMQ dừng làm cả API dừng | Hai `/health` vẫn 200; POST 503; sau đó gửi được bài `49907` | Health chỉ kiểm tra API, broker là phụ thuộc khác |
| PT4 | Worker dùng `localhost` sẽ thấy RabbitMQ | Worker thoát; đổi sang tên service thì `Up` | Localhost là worker container; service DNS là `rabbitmq` |

## Ảnh minh chứng

Ảnh chụp trực tiếp khi chạy Docker Desktop và mở các endpoint trên máy:

- [B1 — OpsDemo `/api/status`](anh/ops-status.jpg): trạng thái, MSSV, mã máy và thời gian phản hồi.
- [B2 — OpsDemo `/api/config`](anh/ops-config.jpg): chế độ Compose và địa chỉ backend qua service DNS.
- [B3 — EduSubmit Compose](anh/compose-edu-chay-va-worker.jpg): RabbitMQ, Submission API, Notification API và grading worker đang chạy; log worker kết nối `rabbitmq`.
- [B4 — Submission API health](anh/api-submission-health.jpg) và [Notification API health](anh/api-notification-health.jpg).
- [PT4 — worker dùng service DNS](anh/pt4-worker-service-dns.jpg): log worker kết nối RabbitMQ theo tên service.

Các ảnh trên ghi lại trạng thái chạy hiện tại. Kết quả PT1–PT3 và các bước còn lại được ghi bằng số liệu ở phần trên; chưa có ảnh riêng cho từng lần phá thử.
