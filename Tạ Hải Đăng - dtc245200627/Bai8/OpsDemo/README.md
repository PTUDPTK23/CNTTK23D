# OpsDemo — Bài 8: vận hành ứng dụng .NET bằng Docker

**Sinh viên:** Tạ Hải Đăng — `dtc245200627`

Demo gồm WebApi trên cổng `5000` và BackendWorker trên cổng `5100`. WebApi gọi BackendWorker bằng tên service trong Compose; BackendWorker đồng thời ghi log xử lý nền mỗi 5 giây. Mã MSSV dùng chung ở `src/Shared/StudentInfo.cs` và `.env`.

## Chạy hai tiến trình trên máy

Cần .NET 10 SDK. Mở hai PowerShell tại thư mục `OpsDemo`:

```powershell
dotnet run --project src/BackendWorker --urls http://localhost:5100
```

```powershell
dotnet run --project src/WebApi --urls http://localhost:5000
```

Gọi `GET http://localhost:5000/api/status` để xem WebApi gọi BackendWorker thành công. `GET /api/config` hiển thị chế độ cấu hình. Có thể đổi cấu hình mà không sửa code:

```powershell
$env:RunMode = "bien-moi-truong"
dotnet run --project src/WebApi
Remove-Item Env:RunMode
dotnet run --project src/WebApi -- --RunMode=dong-lenh
```

Thứ tự ưu tiên là tham số dòng lệnh, biến môi trường, `appsettings.Development.json`, rồi `appsettings.json`.

## Chạy bằng Docker Compose

Cần Docker Desktop đang chạy:

```powershell
docker compose up --build
```

Sau khi hai dịch vụ healthy:

```powershell
Invoke-RestMethod http://localhost:5000/api/status
Invoke-RestMethod http://localhost:5000/health
Invoke-RestMethod http://localhost:5000/health/ready
Invoke-RestMethod -Method Post http://localhost:5000/api/tasks
docker compose ps
docker compose logs -f
```

WebApi công bố cổng `5000`, BackendWorker công bố `5100`. Bên trong mạng Compose, URL BackendWorker là `http://backendworker:8080`; `localhost` trong container chỉ chính container đó. WebApi chờ health check của BackendWorker trước khi khởi động. `/health` kiểm tra tiến trình; `/health/ready` kiểm tra BackendWorker có phản hồi. Dừng và dọn container bằng `docker compose down`.

## Cấu hình và resilience

- `BackendUrl` mặc định là `http://localhost:5100`, được Compose ghi đè thành tên service `backendworker`.
- `RunMode` đọc từ JSON, biến môi trường hoặc dòng lệnh theo thứ tự ưu tiên của cấu hình .NET.
- Named `HttpClient` dùng `AddStandardResilienceHandler`: timeout mỗi lần 2 giây, tổng 15 giây, tối đa 3 lần retry, exponential backoff bắt đầu 1 giây và jitter. Không đặt thêm `HttpClient.Timeout` để tránh cắt retry.
- Dockerfile dùng SDK image để publish, sau đó chỉ chép output sang ASP.NET runtime image. Health check tự gọi `/health` qua `dotnet <app>.dll --health`, không cần cài curl trong image.

## Cấu trúc

```text
OpsDemo/
├── compose.yaml
├── .env
├── OpsDemo.slnx
└── src/
    ├── Shared/         # MSSV dùng chung
    ├── WebApi/         # API, HttpClient resilience, health check
    └── BackendWorker/  # API nội bộ và tác vụ nền
```
