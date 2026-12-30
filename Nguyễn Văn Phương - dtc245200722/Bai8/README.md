# Bài 8 – Vận hành hệ thống phân tán với Docker Compose

Sinh viên: Nguyễn Văn Phương – dtc245200722

## Phá thử: dự đoán ghi trước khi làm

| # | Thao tác | Dự đoán |
|---|---|---|
| PT1 | OpsDemo: Backend làm xong nhưng trả 500 (`lose-reply`), gửi POST không khóa rồi có khóa | Không khóa: WebApi thử lại nên Backend tạo 2 task cho cùng một job. Có khóa: chỉ 1 task |
| PT2 | EduSubmit: dừng `grading-worker`, nộp bài, rồi bật lại | API vẫn nhận bài; bài nằm chờ trong hàng đợi, không mất, worker bật lại thì chấm tiếp |
| PT3 | EduSubmit: dừng `rabbitmq`, nộp bài và hỏi `/health`, rồi bật lại | Nộp bài lỗi 500 vì API không nối được RabbitMQ. `/health` vẫn 200 vì chỉ hỏi tiến trình. Bật lại RabbitMQ thì nộp bài được ngay |
| PT4 | EduSubmit: đặt `RabbitMq__HostName: localhost` cho worker | Worker không kết nối được RabbitMQ rồi thoát với mã lỗi; các dịch vụ khác vẫn chạy |
