# Bài 7 · Event-driven và Pub/Sub với RabbitMQ

Trần Trung Dũng · dtc245200478 · CNTT K23D

## Chuẩn bị

Dùng .NET 10 và Docker Desktop. Từ PowerShell, khởi động RabbitMQ rồi mở [trang quản trị](http://localhost:15672) bằng tài khoản guest / guest.

```powershell
docker run -d --name edusubmit-rabbitmq --hostname rmq-dtc245200478 --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Các hàng đợi bền chỉ giữ được dữ liệu khi còn container này. Chạy `docker stop edusubmit-rabbitmq` sau buổi thực hành sẽ xóa container do tùy chọn `--rm`.

## Dự đoán trước khi phá thử

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Phát `order.created.v2` | `order.*` không nhận. `order.#` và `#` nhận cùng mã sự kiện. |
| PT2 | Dừng Notification.Api sau khi đã bind, nộp hai bài rồi bật lại | Worker chấm cả hai. Hàng đợi thông báo có Ready 2, Consumers 0 rồi chuyển về Ready 0 khi dịch vụ đọc lại. |
| PT3 | Worker phát nhầm `submission.grade` | Worker vẫn báo đã phát. Máy khách không nhận được điểm trong 15 giây. |
| PT4 | Phát hai tin có cùng EventId, so sánh khi bật và tắt TryAdd | Khi bật chỉ xử lý một lần và ack cả hai. Khi tắt sẽ xử lý hai lần. |
