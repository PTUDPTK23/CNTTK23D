# Bài 5 – CalcGrpc

**Nguyễn Việt Đô – DTC245200604** · .NET 10

## Cách chạy

Từ thư mục `CalcGrpc` chứa `CalcGrpc.slnx`:

```powershell
dotnet build CalcGrpc.slnx
# Terminal 1: máy chủ HTTP/2 tại localhost:5200
dotnet run --project src/CalcGrpcService
# Terminal 2: máy khách
dotnet run --project src/CalcGrpcClient
```

## Nhật ký thực hành

| Bước | Việc thực hiện | Kết quả kiểm tra |
|---:|---|---|
| 1 | Tạo solution với máy chủ ASP.NET Core và máy khách console. | Build thành công, 0 cảnh báo, 0 lỗi. |
| 2 | Viết [`calculator.proto`](src/CalcGrpcService/Protos/calculator.proto). | 5 RPC, 4 message; chỉ `MultiplicationTable` là server streaming. |
| 3 | Khai báo `GrpcServices="Server"` và `GrpcServices="Client"` trỏ cùng một `.proto`. | Máy chủ có `CalculatorBase` để ghi đè; máy khách có `CalculatorClient` để gọi. Mã sinh nằm trong `obj/`, không nộp. |
| 4–5 | Cài đặt `CalculatorService`, `AddGrpc`, `MapGrpcService` và Kestrel HTTP/2. | Server nghe cổng 5200; HTTP/1.1 thuần bị từ chối. |
| 6 | Dùng `GrpcChannel` và gọi các phép tính unary. | Cộng `30`, trừ `7`, nhân `56`, chia `25` với dữ liệu mẫu. |
| 7 | Chia cho 0, dùng deadline đã qua, hủy token trước khi gọi. | Lần lượt `InvalidArgument`, `DeadlineExceeded`, `Cancelled`. |
| 8 | Đọc bảng 7 với `ReadAllAsync`; thử bảng 9 với deadline 700 ms. | Bảng 7 đủ 10 dòng. Lần chạy này bảng 9 nhận 3 dòng rồi báo `DeadlineExceeded`. |

## Kết quả chạy

![Console máy chủ CalcGrpc](images/calc-server.png)

**Thấy:** Máy chủ gửi đủ 10 dòng của bảng 7 và dừng bảng 9 khi lời gọi hết hạn. **Giải thích:** `Task.Delay` nhận token hủy của lời gọi gRPC.

![Console máy khách CalcGrpc](images/calc-client.png)

**Thấy:** Máy khách nhận bốn kết quả unary, các mã lỗi và từng dòng bảng cửu chương. **Giải thích:** Dùng cùng một client stub, nhưng unary đọc một phản hồi còn server streaming đọc từng phần tử.

Trích từ đầu ra của `CalcGrpcClient` trên cổng mặc định:

```text
Add(10, 20) = 30
Subtract(10, 3) = 7
Multiply(7, 8) = 56
Divide(100, 4) = 25
Divide(10, 0) -> Loi RPC: InvalidArgument - Khong the chia cho 0.
Add bi huy -> Loi RPC: Cancelled - Call canceled by the client.
nhan dong 1: 7 x 1 = 7
nhan dong 10: 7 x 10 = 70
Loi RPC: DeadlineExceeded sau 3 dong
```

## Phá thử

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Gửi `GET /` bằng HTTP/1.1 tới cổng 5200 | HTTP `400` | `400`, nội dung báo endpoint chỉ hỗ trợ HTTP/2 | Kestrel chạy HTTP/2 thuần trên cổng này. |
| Gọi `Divide(10, 0)` | `InvalidArgument` | `InvalidArgument: Khong the chia cho 0.` | Máy chủ kiểm tra số chia trước khi tính. |
| Gọi `MultiplicationTable` với `number = 10` | `InvalidArgument` | `InvalidArgument` | Hợp lệ từ bảng 1 đến bảng 9. |
| Gọi bảng 9 với 200 ms mỗi dòng, deadline 700 ms | Nhận vài dòng rồi `DeadlineExceeded` | Nhận 3 dòng rồi `DeadlineExceeded` trong lượt kiểm tra | RPC hết hạn giữa luồng. Các dòng đã nhận vẫn dùng được; số dòng trước hạn có thể thay đổi theo tải. |
