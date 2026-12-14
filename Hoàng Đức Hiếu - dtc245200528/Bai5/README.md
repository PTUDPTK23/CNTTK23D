# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC
Họ tên: Hoàng Đức Hiếu            MSSV: dtc245200528           Lớp: CNTT K23D

## 1. CalcGrpc (Phần 2)

### Lệnh đã chạy

```powershell
cd CalcGrpc
dotnet build

# Terminal 1 - máy chủ gRPC (cổng 5200)
dotnet run --project src/CalcGrpcService

# Terminal 2 - máy khách
dotnet run --project src/CalcGrpcClient
```

### Các thủ tục (`calculator.proto`, package `calc`)

| Thủ tục | Kiểu gọi | Vào → Ra | Lỗi |
|---|---|---|---|
| `Add`, `Subtract`, `Multiply` | Unary | `CalcRequest` → `CalcReply` | – |
| `Divide` | Unary | `CalcRequest` → `CalcReply` | `InvalidArgument` khi `b = 0` |
| `MultiplicationTable` | Server streaming | `TableRequest` → luồng `TableRow` | `InvalidArgument` khi `number` ngoài 1–9 hoặc `delay_ms` âm |

### Ảnh kết quả

Hai ảnh dưới chạy ở cổng 5201 (`--urls http://localhost:5201`) vì lúc chụp cổng 5200 đang được dùng.

**Máy khách: 4 phép tính → mã lỗi, deadline, hủy → server streaming → luồng bị deadline cắt sau 4 dòng**

![Máy khách CalcGrpc](images/calc-client.png)

**Máy chủ: gửi lần lượt từng dòng, dừng sớm khi lời gọi hết hạn**

![Máy chủ CalcGrpc](images/calc-server.png)

## 4. Bảng phá thử

Cột "Dự đoán" được ghi và commit trước khi chạy.

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|---|
| 1 | CalcGrpc: `.proto` máy khách đổi **số** `a = 2; b = 1` | Build được, không báo lỗi, `Subtract(10, 3)` ra -7 | | |
| 2 | CalcGrpc: `.proto` máy khách đổi **tên** `so_thu_nhat = 1; so_thu_hai = 2` | Vẫn đúng, `Subtract(10, 3) = 7` | | |
| 3 | CalcGrpc: xóa khối `Kestrel` trong `appsettings.json` | Máy chủ vẫn chạy nhưng máy khách gọi bị lỗi | | |
| 4 | CalcGrpc: đổi `rpc Add` thành `Cong` trong `.proto` | Lỗi ngay lúc build máy chủ | | |
| 5 | EduSubmit: tắt `Grading.GrpcService` rồi nộp bài | API trả 503 kèm `gRPC Unavailable` | | |
| 6 | EduSubmit: đổi `GradingUrl` sang cổng 5999 | 503, giống ca 5 | | |
| 7 | EduSubmit: JSON thiếu `answerText` | 500, vì chuỗi Protobuf không nhận `null` | | |
| 8 | EduSubmit: `GrpcServices="Server"` trong `Submission.GrpcApi` | Lỗi build, không có `GradingServiceClient` | | |
