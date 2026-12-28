# Bài 8 — OpsDemo

Mã sinh viên: `dtc245200724`.

OpsDemo gồm WebApi và BackendWorker. Có thể chạy cả hai bằng `dotnet run`, hoặc chạy bằng Docker Compose. Ứng dụng minh họa health check, cấu hình nhiều nguồn, log có cấu trúc, timeout/retry/backoff, `Idempotency-Key`, background task, và dừng êm.

## Yêu cầu

- .NET 10 SDK
- Docker Desktop đang chạy nếu dùng Compose

## Build và chạy trên máy

Tại thư mục `OpsDemo`:

```powershell
dotnet restore OpsDemo.slnx
dotnet build OpsDemo.slnx --no-restore
```

Mở hai terminal:

```powershell
dotnet run --project src/BackendWorker
```

```powershell
dotnet run --project src/WebApi
```

WebApi dùng `http://localhost:5000`, BackendWorker dùng `http://localhost:5100`.

## Chạy bằng Docker Compose

`.env` đã đặt MSSV của bạn. Chạy:

```powershell
docker compose up -d --build
docker compose ps
```

WebApi mở ở `http://localhost:5000`. Compose chờ health check của BackendWorker trước khi chạy WebApi. Chạy các request trong `requests.http` bằng REST Client của VS Code.

Dừng và xóa container/network:

```powershell
docker compose down
```

## Ca kiểm tra chính

- `GET /health`: tiến trình WebApi đang sống.
- `GET /health/ready`: WebApi gọi được BackendWorker.
- `POST /admin/fault` với `mode=fail`, `slow` hoặc `lose-reply`: bật lỗi giả lập trong số lần chỉ định.
- `GET /api/status`: HTTP client có timeout từng lần 2 giây, tối đa 3 lần retry và tổng thời gian tối đa 15 giây.
- `POST /api/jobs`: tạo task; khi có `Idempotency-Key`, retry sẽ lấy lại kết quả cũ thay vì tạo task trùng.
- `docker compose stop backendworker` rồi gọi `/health/ready`: WebApi còn sống nhưng readiness báo Unhealthy. Sau đó chạy `docker compose start backendworker`.
- `docker compose stop backendworker`: worker nhận SIGTERM, xử lý task đang chờ và ghi log dừng êm.

## Kết quả thực tế

Ghi kết quả chạy thực tế và ảnh chụp vào thư mục `../anh/` sau khi chạy trên máy có Docker Desktop. Không ghi kết quả dự kiến thành kết quả đã chạy.
