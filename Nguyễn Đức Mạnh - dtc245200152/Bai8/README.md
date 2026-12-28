# Bài 8 – Vận hành hệ thống phân tán với Docker Compose

Nguyễn Đức Mạnh – dtc245200152 · .NET 10 · Docker Desktop · RabbitMQ 3-management

## 3. Phá thử

Cột Dự đoán được ghi và commit trước khi chạy PT1–PT4.

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | OpsDemo, `lose-reply` 1 lần: POST không khóa (a), rồi POST có `Idempotency-Key` (b) | (a) WebApi nhận 500 nên gửi lại, Backend không biết là yêu cầu cũ nên một job thành 2 task. (b) Backend nhận ra khóa cũ nên chỉ có 1 task |
| PT2 | EduSubmit: dừng grading-worker, nộp 3 bài, bật lại | API vẫn trả 202, máy khách chờ quá giờ vì không có điểm. 3 bài nằm chờ trong hàng đợi; bật lại worker thì chấm đủ cả 3 |
| PT3 | EduSubmit: dừng rabbitmq, gửi ca 9 và ca 1, bật lại, nộp bài mới | Nộp bài lỗi 500 vì API không gửi được job; `/health` vẫn 200 vì chỉ hỏi tiến trình API. Bật lại RabbitMQ thì bài mới được chấm |
| PT4 | `RabbitMq__HostName: localhost` cho grading-worker | Worker tìm RabbitMQ trong chính container của nó, không có nên báo lỗi kết nối rồi thoát. Các dịch vụ khác vẫn chạy |
