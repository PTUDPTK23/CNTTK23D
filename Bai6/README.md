# Bài 6 – RabbitMQ, Worker Service và EduSubmit

Tài liệu hướng dẫn ban đầu là PDF Bài 6. Hai phần thực hành được làm thành hai solution độc lập để dễ mở và chạy:

- [TaskQueueDemo](TaskQueueDemo/README.md): gửi JSON vào queue và tiêu thụ bằng .NET Worker Service.
- [EduSubmit](EduSubmit/README.md): API nhận bài, publish rồi trả `202 Accepted`; `Grading.Worker` chấm ở nền.
- [Ảnh xem nhanh 13 mốc](screenshots/README.md).

## Điều kiện chạy

- .NET 10 SDK.
- Docker Desktop đang chạy.
- Internet để restore `RabbitMQ.Client` 7.2.2 và `Microsoft.Extensions.Hosting` 10.0.14. Cache NuGet được đặt dưới `.cache/nuget/packages` trong workspace để không cần quyền ghi vào profile Windows.

Mở `docker-compose.yml` trong thư mục solution cần chạy rồi dùng `docker compose up -d`. Chạy một bộ Compose tại một thời điểm vì cả hai đều dùng cổng 5672 và 15672. RabbitMQ Management ở `http://localhost:15672` (tài khoản mặc định `guest` / `guest`). Volume có tên giữ dữ liệu khi broker/container được khởi động lại; `docker compose down -v` sẽ xóa volume đó.

## Luồng phần 3

```mermaid
sequenceDiagram
    participant S as Sinh viên
    participant A as Submission.Api
    participant Q as RabbitMQ
    participant W as Grading.Worker
    S->>A: POST /api/submissions
    A->>Q: Publish GradingJobMessage (JSON, persistent)
    A-->>S: 202 Processing + statusUrl
    Q->>W: Giao một việc
    W->>W: Chấm nền (giả lập 2 giây)
    W->>Q: ACK sau khi chấm xong
```

Queue dùng durable, thông điệp persistent, consumer tắt auto-ack và chỉ xác nhận sau khi hoàn tất. Kho trạng thái hiện dùng bộ nhớ để phục vụ demo; do kiến trúc một chiều trong bài học, GET sẽ giữ trạng thái `Processing` sau khi worker in điểm. CSDL và cập nhật trạng thái/điểm là phần mở rộng tiếp theo.
