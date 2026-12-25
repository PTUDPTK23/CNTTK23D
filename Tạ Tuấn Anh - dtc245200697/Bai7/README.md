# Bài 7 – Event-driven và pub/sub với RabbitMQ

Tạ Tuấn Anh – dtc245200697 – CNTT K23D

## Dự đoán phá thử (ghi trước khi chạy)

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Chạy `order.*` và `order.#`, phát `order.created.v2` | `order.*` không nhận vì `*` chỉ thay một từ; `order.#` nhận |
| PT2 | Tắt Notification.Api, nộp 2 bài, bật lại | Worker vẫn chấm bình thường; 2 sự kiện chờ trong hàng đợi bền, bật lại thì nhận đủ |
| PT3 | Worker phát sai routing key `submission.grade` | Worker không báo lỗi; máy khách không nhận được gì và hết giờ sau 15 giây |
| PT4 | Phát `dup` khi có và không có khối `TryAdd` | Có khối: lần 2 bị bỏ qua; không có khối: cùng một EventId bị xử lý 2 lần |
