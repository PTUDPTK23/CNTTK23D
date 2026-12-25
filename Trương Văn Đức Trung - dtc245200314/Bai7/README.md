# Bài 7 · Event-driven và pub/sub với RabbitMQ

**Trương Văn Đức Trung · dtc245200314 · CNTT K23D**

## Dự đoán trước khi chạy

| Thử nghiệm | Dự đoán |
|---|---|
| PT1 · Phát order.created.v2 | order.* không khớp, còn order.# và # nhận cùng một EventId. |
| PT2 · Dừng Notification.Api sau khi bind, nộp hai bài | Worker vẫn chấm. Hai sự kiện nằm ở Ready, khi bật lại nhận đủ cả hai. |
| PT3 · Phát submission.grade | Worker phát được vì exchange vẫn tồn tại. Client hết thời gian chờ sau 15 giây. |
| PT4 · Phát dup | Có TryAdd thì chỉ xử lý một lần. Bỏ kiểm tra sẽ xử lý cả hai bản. |
