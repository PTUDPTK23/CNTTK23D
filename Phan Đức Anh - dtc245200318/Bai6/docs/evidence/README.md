# Ảnh minh chứng

- `01-api-health.jpg`: trang API báo trạng thái `running`.
- `02-validation.jpg`: demo gửi dữ liệu thiếu `answerText` và `priority=9`; cả hai phản hồi HTTP 400.
- `03-build.jpg`: log build solution thành công, 0 cảnh báo và 0 lỗi.
- `04-pull-request.jpg`: trang PR Bài 6 trên repo lớp.
- `build.txt`, `api-validation.txt`: log văn bản được chụp lại từ lần build và kiểm tra API thực tế.

Docker/RabbitMQ không có sẵn trên máy tại thời điểm thực hiện, nên ảnh broker, Ready/Unacked và log nhiều worker chưa thể tạo thật. Chạy `docker compose up --build` theo README để thực hiện các bước tích hợp.
