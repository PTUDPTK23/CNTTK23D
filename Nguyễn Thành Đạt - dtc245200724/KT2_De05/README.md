# Bài kiểm tra số 2 — Mã đề 05

Ứng dụng đặt suất ăn qua gRPC, gửi phiếu JSON vào RabbitMQ và xử lý tại worker.

## Chạy

Cần .NET 10 SDK và RabbitMQ đang chạy tại `localhost`.

Tại thư mục chứa solution, khôi phục và build:

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

Mở ba terminal tại thư mục này và chạy theo thứ tự bất kỳ:

```powershell
dotnet run --project Worker
```

```powershell
dotnet run --project Server
```

```powershell
dotnet run --project Client -- "Đoàn thực hành" 12
```

Client gọi `OrderMeals` tại `http://localhost:5000`, đặt deadline 3 giây và in mã phiếu. Server từ chối dữ liệu sai bằng `InvalidArgument`; với yêu cầu hợp lệ, server gửi JSON qua default exchange đến hàng đợi `kitchen.orders` rồi trả cùng mã phiếu. Worker dùng manual ack, in phiếu hợp lệ rồi ack; JSON lỗi bị nack với `requeue=false`.

Hợp đồng gRPC dùng chung nằm tại `Shared/orders.proto`.
