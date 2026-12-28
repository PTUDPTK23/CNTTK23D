# OpsDemo — Bài 8 (Phát triển ứng dụng phân tán)

- **MSSV:** `dtc245200659`
- **Mã job:** `065901`
- **Bước 1:** `BackendWorker` (`:5100`) và `WebApi` (`:5000`), kiểm tra `GET http://localhost:5000/api/status`
- **Docker Compose:** `opsdemo-dtc245200659-webapi-1`, `opsdemo-dtc245200659-worker-1`
![BUOC1](image-1.png)
## Bước 2:
Thứ tự nạp cấu hình theo nguyên tắc nguồn nạp SAU thắng nguồn nạp TRƯỚC: appsettings.json < biến môi trường (DEMO_RunMode) < tham số dòng lệnh (--RunMode).
| Lần test | Nguồn cấu hình | Lệnh chạy / thiết lập | `runMode` kỳ vọng | Minh chứng |
![Lần 1](image-2.png)  `appsettings.json` (mặc định) | `dotnet run --project src/WebApi` | `appsettings.json` | `image-2.png`
![Lần 2](image-3.png) Biến môi trường | `$env:DEMO_RunMode = "bien-moi-truong"` rồi `dotnet run --project src/WebApi` | `bien-moi-truong` | `image-3.png` 
![Lần 3](image-4.png) Tham số dòng lệnh | `dotnet run --project src/WebApi -- --RunMode=dong-lenh` | `dong-lenh` | `image-4.png`
## Dọn dẹp sau kiểm thử
```powershell
Remove-Item Env:DEMO_RunMode -ErrorAction SilentlyContinue
Test-Path Env:DEMO_RunMode
# Bước 3:Cấu hình & xác thực HEALTHCHECK cho `WebApi` (`opsdemo-webapi-b3`)
- **Sinh viên:** Giáp Phương Nhung
- **MSSV:** `dtc245200659`
- **Thành phần:** `OpsDemo` (`src/WebApi`, tham chiếu `OpsDemo.Shared`)
- **Image / Container:** `opsdemo-webapi:dtc245200659` / `opsdemo-webapi-b3`
- **Cổng ánh xạ:** `5000:8080` (`ASPNETCORE_URLS=http://+:8080`)
## 1. Tóm tắt thay đổi
- **`src/WebApi/Program.cs`**: Thêm nhánh kiểm tra `--health` (gọi HTTP tới `http://127.0.0.1:8080/`, trả về exit code `0`/`1`) và đảm bảo luồng chính kết thúc bằng `await app.RunAsync(); return 0;` (khắc phục lỗi biên dịch `CS0161`).
- **`src/WebApi/Dockerfile`**: Đồng bộ runtime image sang `mcr.microsoft.com/dotnet/aspnet:8.0` (tránh lệch phiên bản gây `Exited (150)` và thiếu `Microsoft.NETCore.App 8.0.0`), đảm bảo `COPY` đủ `Shared` và `WebApi` khi publish.
## 2. Lệnh build & chạy lại container
```powershell
docker rm -f opsdemo-webapi-b3
docker build --no-cache -f src/WebApi/Dockerfile -t opsdemo-webapi:dtc245200659 .
docker run -d --name opsdemo-webapi-b3 -p 5000:8080 -e ASPNETCORE_URLS=http://+:8080 opsdemo-webapi:dtc245200659
Start-Sleep -Seconds 20
docker ps -a --filter "name=opsdemo-webapi-b3" --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
![Bước 3](image-5.png)
# Bước 4: Cấu hình phân lớp & kiểm tra biến môi trường (`DEMO_`)
![Bước 4](image-6.png)
![Bước 5](image-7.png)
![Bước 5](image-8.png)
![Bước 6](image-9.png)