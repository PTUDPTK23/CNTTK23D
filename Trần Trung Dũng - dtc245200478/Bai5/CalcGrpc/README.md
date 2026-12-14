# CalcGrpc

Ví dụ gRPC độc lập gồm máy chủ `CalcGrpcService` và máy khách console `CalcGrpcClient`. Cả hai dùng một hợp đồng duy nhất ở `src/CalcGrpcService/Protos/calculator.proto`; `<Protobuf>` sinh lớp cơ sở cho máy chủ và client stub cho máy khách.

## Build và chạy

Từ thư mục `Bai5`:

```powershell
dotnet build .\CalcGrpc\CalcGrpc.slnx
```

Terminal 1:

```powershell
dotnet run --project .\CalcGrpc\src\CalcGrpcService --urls http://localhost:5200
```

Terminal 2:

```powershell
dotnet run --project .\CalcGrpc\src\CalcGrpcClient -- http://localhost:5200
```

## Hành vi

- `Add`, `Subtract`, `Multiply` và `Divide` là các lời gọi unary. Chia cho 0 trả `InvalidArgument`.
- `MultiplicationTable` gửi 10 dòng bằng server streaming, kiểm tra số từ 1 đến 9 và dùng `ServerCallContext.CancellationToken` khi chờ giữa các dòng.
- Client minh họa `DeadlineExceeded` bằng deadline đã hết hạn và `Cancelled` bằng token đã hủy.
- Luồng bảng cửu chương thứ hai có deadline 700 ms. Client giữ lại và in các dòng đã nhận trước khi deadline kết thúc luồng.

Máy chủ lắng nghe HTTP/2 không TLS, vì vậy `appsettings.json` đặt Kestrel `Protocols` thành `Http2`. Mở URL bằng trình duyệt không phải cách gọi dịch vụ gRPC.
