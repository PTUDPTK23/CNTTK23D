# Bài 8 – Vận hành ứng dụng với Docker Compose

Nguyễn Việt Đô – `dtc245200604` – CNTT K23D

## OpsDemo

WebApi gọi BackendWorker qua HTTP. Chạy trực tiếp ở cổng `5000` và `5100`; khi chạy Compose, WebApi tìm BackendWorker theo tên dịch vụ trong mạng nội bộ.

- O3: `GET /api/status` trả `200` và có MSSV khi BackendWorker đang chạy. Khi dừng BackendWorker, WebApi vẫn chạy và trả `503` cho yêu cầu này. [B1](anh/B1.png)
- O4: đối số dòng lệnh ghi đè `DEMO_RunMode`.
- O5: khi BackendWorker đang chạy, `/health` và `/health/ready` đều trả `200`; khi dừng BackendWorker, `/health` vẫn `200` nhưng `/health/ready` chuyển thành `503`.

## EduSubmitCompose

Dùng lại nghiệp vụ EduSubmit của Bài 7. Submission.Api gửi bài chấm qua RabbitMQ; Grading.Worker nhận bài và phát kết quả; Notification.Api nhận kết quả rồi thông báo cho máy khách qua SignalR.

## Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích và ảnh |
|---|---|---|---|---|
| PT1a | Backend làm xong nhưng mất phản hồi, POST không có khóa | WebApi thử lại, Backend có thể tạo hai task cho một job. | | |
| PT1b | Lặp lại nhưng có `Idempotency-Key` | WebApi vẫn thử lại; Backend nhận ra khóa cũ nên chỉ giữ một task. | | |
| PT2 | Dừng Grading.Worker, nộp thêm bài rồi chạy lại worker | API vẫn tiếp nhận. Queue có bài chờ, không có consumer chấm; bật worker lại thì bài chờ được xử lý. | | |
| PT3 | Dừng RabbitMQ, gọi nộp bài và `/health`, rồi bật lại | Nộp bài lúc broker tắt sẽ lỗi; `/health` có thể vẫn `200` vì chỉ kiểm tra tiến trình. Bật broker lại, bài mới sẽ xử lý được khi các dịch vụ kết nối lại. | | |
| PT4 | Đổi địa chỉ RabbitMQ của riêng Grading.Worker thành `localhost` | Worker không kết nối được vì `localhost` trong container là chính container đó. Sửa lại `rabbitmq` thì kết nối được. | | |
