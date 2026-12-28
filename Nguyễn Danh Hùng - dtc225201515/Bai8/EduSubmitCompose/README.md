# EduSubmitCompose - Bài 8

Đóng gói luồng Bài 7 bằng Docker Compose. MSSV `dtc225201515` xuất hiện trong hostname, tên container, client name và log.

```powershell
docker compose up -d --build
docker compose ps
docker compose run --rm realtime-client
docker compose logs grading-worker notification-api
docker compose stop grading-worker
docker compose run --rm --no-deps realtime-client
docker compose start grading-worker
```

Bốn Dockerfile dùng multi-stage build. RabbitMQ chạy trước, ba dịch vụ dùng DNS service `rabbitmq`, không dùng `localhost`. `Submission.Api` và `Notification.Api` có `/health` và `/health/ready`.
