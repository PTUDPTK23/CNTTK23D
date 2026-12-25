# Bài 7 – Event-driven và Pub/Sub với RabbitMQ

Nguyễn Việt Đô · dtc245200604 · CNTT K23D

## Phá thử

| Ca và thao tác | Dự đoán | Kết quả thực tế | Giải thích | Ảnh |
|---|---|---|---|---|
| PT1 – Phát `order.created.v2` | `order.*` không nhận; `order.#` và `#` nhận. | — | — | — |
| PT2 – Dừng Notification.Api sau khi đã bind, nộp hai bài, bật lại | Worker vẫn chấm. Hai tin chờ ở queue thông báo, bật lại sẽ nhận đủ. | — | — | — |
| PT3 – Worker phát nhầm `submission.grade` | Worker vẫn báo phát; client chờ 15 giây rồi hết hạn. | — | — | — |
| PT4 – Phát `dup` khi có và khi bỏ khối `TryAdd` | Có kiểm tra thì xử lý một lần; bỏ đi thì xử lý hai lần. | — | — | — |
