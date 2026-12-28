# Hoàng Sơn - dtc245200599

## Bài 8 – Vận hành hệ thống phân tán

### O1 – Tạo solution OpsDemo, MSSV dùng chung

Solution `OpsDemo.slnx` có hai project `WebApi` và `BackendWorker`. Hai project cùng biên dịch `src/Shared/StudentInfo.cs`, trong đó MSSV đã đặt là `dtc245200599`.

Từ PowerShell, vào thư mục `Bai8\OpsDemo` rồi build:

```powershell
dotnet build .\OpsDemo.slnx
```

Kết quả mong đợi: `0 Warning(s), 0 Error(s)`.

### O2 – BackendWorker: một API nhỏ để WebApi gọi

Chạy từ thư mục `Bai8\OpsDemo`:

```powershell
dotnet run --project src/BackendWorker
```

Mở `http://localhost:5100/` để thấy lời chào có MSSV, hoặc `http://localhost:5100/api/work` để xem JSON. Mỗi lần gọi `/api/work`, trường `calls` tăng lên và terminal BackendWorker ghi một dòng log có MSSV.
