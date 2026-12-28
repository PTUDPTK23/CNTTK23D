# Bài 8 — Vận hành hệ thống phân tán với Docker Compose

Sinh viên: **Tạ Hoàng Anh — dtc245200117**.

## Tiến độ

Da hoan thanh Buoc 0 va O1 theo huong dan Bai 8.

## Bước 0 — Kiểm tra máy và image

Máy có .NET 10, Docker Desktop và REST Client. Đã tải đủ `mcr.microsoft.com/dotnet/sdk:10.0`, `mcr.microsoft.com/dotnet/aspnet:10.0`, `mcr.microsoft.com/dotnet/runtime:10.0`, `rabbitmq:3-management`. Dữ liệu Docker lưu ở `E:\DockerData\DockerDesktopWSL`.

## O1 — Solution OpsDemo và MSSV dùng chung

- `OpsDemo/OpsDemo.slnx` gồm đúng hai project web .NET 10: WebApi và BackendWorker.
- Hai project cùng biên dịch `src/Shared/StudentInfo.cs`: MSSV `dtc245200117`, IdBase `11700`, tiền tố log `[dtc245200117]`.
- Launch profile HTTP: WebApi cổng 5000, BackendWorker cổng 5100, không tự mở trình duyệt.
- WebApi có BackendUrl `http://localhost:5100`, RunMode `appsettings.json`. BackendWorker có TaskIntervalSeconds `5` để dùng ở bước sau.
- Có `.gitignore` để bỏ qua bin/obj.

| Ca | Kết quả |
| --- | --- |
| O1-1 | Build thành công, 0 Warning(s), 0 Error(s) |
| O1-2 | Solution gồm hai Project: src/WebApi và src/BackendWorker |

