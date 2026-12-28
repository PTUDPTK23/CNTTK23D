# Bài 8 — Docker Compose và vận hành hệ thống phân tán

MSSV: `dtc245200724` — Nguyễn Thành Đạt.

Thư mục này gồm hai phần của hướng dẫn:

- `OpsDemo`: WebApi + BackendWorker, health check, cấu hình theo môi trường, timeout/retry, Idempotency-Key và dừng êm.
- `EduSubmitCompose`: source EduSubmit Bài 7 của bạn, được mở rộng để chạy API, worker và RabbitMQ bằng Docker Compose.
- `anh`: ảnh chụp các ca chạy thực tế, đã lưu theo checklist.

Không đưa `bin/`, `obj/` hoặc `.vs/` vào bài. Mỗi thư mục con có README riêng và lệnh chạy.

## Chạy nhanh

Mở Docker Desktop, sau đó trong từng thư mục chạy:

```powershell
docker compose up -d --build
docker compose ps
```

`OpsDemo` mở WebApi tại `http://localhost:5000`. `EduSubmitCompose` mở Submission.Api tại `http://localhost:5200`, Notification.Api tại `http://localhost:5300` và RabbitMQ Management tại `http://localhost:15672`.

Tắt từng hệ thống bằng `docker compose down` trong thư mục tương ứng.

## Trạng thái hoàn thành

Source đã được build và chạy bằng Docker Compose. Ảnh minh chứng và kết quả quan sát được lưu trong `anh/` và README của `EduSubmitCompose`. B4 ghi chú rõ Grading.Worker chưa có healthcheck nên trạng thái Docker là Up.

