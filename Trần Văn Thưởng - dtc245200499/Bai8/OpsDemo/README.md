# OpsDemo

Hai tiến trình ASP.NET Core độc lập: WebApi cổng 5000 gọi BackendWorker cổng 5100. `.env` và `StudentInfo.Mssv` cùng dùng `dtc245200499`.

## Chạy trực tiếp

```powershell
dotnet build OpsDemo.slnx
dotnet run --project src/BackendWorker --urls http://localhost:5100
dotnet run --project src/WebApi --urls http://localhost:5000
```

## Chạy bằng Compose

```powershell
docker compose up -d --build
docker compose ps
docker compose logs -f webapi
```

Tệp `requests.http` có 17 ca, gồm health, cấu hình, retry, timeout, mất phản hồi, idempotency và danh sách task. WebApi thử lại tối đa ba lần sau lần gọi đầu; mỗi lần có timeout 2 giây, backoff tăng dần và jitter. Backend có các công tắc `fail`, `slow`, `lose-reply`.
