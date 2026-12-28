# Bài 8 — Docker Compose

MSSV: **dtc245200351**. Bài làm theo quy cách Bài 7, gồm hai demo độc lập.

## OpsDemo — PI 8.2

WebApi và BackendWorker minh họa cấu hình phân lớp, service DNS, health checks, structured logging, timeout/retry, xử lý job và `Idempotency-Key`.

```powershell
cd OpsDemo
docker compose up -d --build
```

WebApi: `http://localhost:5000`; BackendWorker: `http://localhost:5100`. Các ca kiểm chứng nằm trong `OpsDemo/requests.http`.

## EduSubmitCompose — E1–E7

Submission.Api phát sự kiện qua RabbitMQ; Grading.Worker xử lý bài; Notification.Api lưu kết quả và phát SignalR; realtime-client theo dõi kết quả.

```powershell
cd EduSubmitCompose
docker compose up -d --build
docker compose --profile client run --rm realtime-client
```

Submission API: `http://localhost:5200`; Notification API: `http://localhost:5300`; RabbitMQ management: `http://localhost:15672` (guest/guest). RabbitMQ dùng host port **5673** để tránh trùng cổng 5672.

## Minh chứng và kiểm tra cuối

Ảnh toàn màn hình và kết quả theo bước nằm trong `anh/`. OpsDemo có O1–O10; EduSubmitCompose có E1–E7; PT1–PT4 có ảnh và kết quả đi kèm. Các thư mục `bin/`, `obj/` và `.vs/` không được đưa vào bài nộp.
