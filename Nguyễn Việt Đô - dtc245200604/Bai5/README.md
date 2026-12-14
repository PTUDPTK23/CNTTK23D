# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

- **Họ tên:** Nguyễn Việt Đô
- **MSSV:** DTC245200604
- **Lớp:** CNTT K23D

## Các phần thực hành

| Phần | Solution | Cổng mặc định | Nhật ký và cách chạy |
|---|---|---|---|
| CalcGrpc | `CalcGrpc/CalcGrpc.slnx` | `5200` (gRPC) | [Bốn phép tính và server streaming](CalcGrpc/README.md) |
| EduSubmit gRPC | `GrpcSubmissionSystem/GrpcSubmissionSystem.slnx` | `5000` (REST), `5101` (gRPC) | [Nộp bài, đo kích thước và BT1](GrpcSubmissionSystem/README.md) |

Yêu cầu **.NET SDK 10**. Từ thư mục chứa README này:

```powershell
dotnet build CalcGrpc/CalcGrpc.slnx
dotnet build GrpcSubmissionSystem/GrpcSubmissionSystem.slnx
```

Chạy máy chủ trước, giữ riêng mỗi terminal đang chạy dịch vụ rồi mới mở máy khách. Dùng [`requests.http`](requests.http) để thử phần REST ở cổng 5000; dùng console client để gọi gRPC.
