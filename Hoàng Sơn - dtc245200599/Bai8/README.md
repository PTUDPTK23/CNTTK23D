# Hoàng Sơn - dtc245200599

## Bài 8 – Vận hành hệ thống phân tán

### O1 – Tạo solution OpsDemo, MSSV dùng chung

Solution `OpsDemo.slnx` có hai project `WebApi` và `BackendWorker`. Hai project cùng biên dịch `src/Shared/StudentInfo.cs`, trong đó MSSV đã đặt là `dtc245200599`.

Từ PowerShell, vào thư mục `Bai8\OpsDemo` rồi build:

```powershell
dotnet build .\OpsDemo.slnx
```

Kết quả mong đợi: `0 Warning(s), 0 Error(s)`.
