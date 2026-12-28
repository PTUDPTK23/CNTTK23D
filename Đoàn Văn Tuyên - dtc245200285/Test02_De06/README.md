# Test02Starter — Mã đề 06: Cấp vé hội thảo

Ba tiến trình độc lập: gRPC server, RabbitMQ worker, và console client. Hợp đồng dùng chung nằm ở `Contracts/conference.proto`.

## Điều kiện

- .NET 10 SDK
- RabbitMQ trên `localhost:5672` (guest/guest mặc định)

## Build

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

## Chạy

Mở ba terminal tại thư mục solution:

```powershell
dotnet run --project Worker/Worker.csproj
dotnet run --project Server/Server.csproj
dotnet run --project Client/Client.csproj -- "Đơn vị A" 4
```

Client gửi deadline 3 giây. Có thể đổi địa chỉ gRPC bằng đối số thứ ba:

```powershell
dotnet run --project Client/Client.csproj -- "Đơn vị A" 4 http://localhost:5001
```

Server kiểm tra dữ liệu trước khi gửi JSON tới hàng đợi `conference.tickets`; mã phiếu trong JSON cũng là mã trả về gRPC. Worker dùng manual ack, xác nhận sau khi ghi thông tin hợp lệ; JSON lỗi bị nack với `requeue=false`.
