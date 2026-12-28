# OpsDemo - Bài 8

MSSV: `dtc225201515`. Hai tiến trình WebApi và BackendWorker có `/health`, `/health/ready`, cấu hình phân lớp `DEMO_`, Dockerfile hai giai đoạn, Compose, retry/timeout, Idempotency-Key và graceful shutdown.

```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f
docker compose stop backendworker
docker compose kill backendworker
docker compose ps -a
```

Trong container, WebApi gọi `http://backendworker:8080`; không dùng localhost. `docker compose ps` phải hiện 2 service healthy và `/api/config` trả `runMode: docker-compose`.
