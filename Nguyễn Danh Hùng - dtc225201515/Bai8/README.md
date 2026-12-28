# Bài 8 - Vận hành Docker Compose

MSSV: **dtc225201515**. Bài làm tách riêng với Bài 7.

## Thành phần

- `OpsDemo`: WebApi gọi BackendWorker bằng service DNS, `/health`/`/health/ready`, cấu hình phân lớp, Dockerfile 2 giai đoạn, Compose, retry/timeout, Idempotency-Key và graceful shutdown.
- `EduSubmitCompose`: đóng gói Submission.Api, Grading.Worker, Notification.Api + SignalR, RealtimeClient và RabbitMQ; có 4 Dockerfile và healthcheck.
- `docs/`: ảnh minh họa code theo MSSV; `KiemThu/README.md`: kịch bản P0-B6, B4 và PT1-PT4.

## Bảng phá thử

| Ca | Dự đoán trước khi chạy | Kết quả và giải thích |
|---|---|---|
| PT1 dừng `grading-worker` | API vẫn nhận 202, điểm chưa đến | Job nằm trong RabbitMQ; worker bật lại thì tiếp tục chấm. |
| PT2 dừng êm worker | Container dừng với log graceful shutdown | SIGTERM cho thời gian hoàn tất; khác `kill` là bị dừng ngay. |
| PT3 dừng RabbitMQ | API trả 503/không thể publish | Broker là phụ thuộc chung, healthcheck không thay thế xử lý lỗi. |
| PT4 đổi `rabbitmq` thành `localhost` | Worker/API không kết nối broker | Trong container localhost là chính container, phải dùng DNS service `rabbitmq`. |

## Lệnh chính

```powershell
cd OpsDemo; docker compose up -d --build; docker compose ps; docker compose logs -f
cd ..\EduSubmitCompose; docker compose up -d --build; docker compose ps; docker compose run --rm realtime-client
```

Docker chưa được cài trong môi trường phát triển này nên đã kiểm tra cấu hình và build .NET; chưa chạy được runtime `docker compose` thực tế.
