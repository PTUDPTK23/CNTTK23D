# Bài kiểm tra số 2 - Chuẩn bị suất ăn (gRPC + RabbitMQ)

## Cấu trúc solution

- `Protos/meals.proto`: Hợp đồng gRPC dùng chung (`OrderMeals`).
- `Server/`: Dịch vụ gRPC (`MealOrderGrpcService`) và bộ gửi RabbitMQ (`RabbitMqOrderPublisher`).
- `Client/`: Ứng dụng console gọi `OrderMeals` với deadline 3 giây và phân biệt lỗi `DeadlineExceeded` / `InvalidArgument`.
- `Worker/`: Worker độc lập lắng nghe hàng đợi `kitchen.orders`, tắt auto-ack, xử lý JSON và từ chối (`requeue=false`) khi payload lỗi.

## Lưu ý về gói offline

Gói `.zip` này **không kèm thư mục `offline-feed/`** (~47 MB) để giảm dung lượng. Khi giải nén, hãy giữ lại thư mục `offline-feed/` từ gói `Test02Starter.zip` ban đầu nằm cùng cấp với `NuGet.Config` và `Test02Starter.slnx`.

## Biên dịch và chạy thử

Yêu cầu: .NET 10 SDK và RabbitMQ đang chạy trên `localhost`.

```bash
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

1. Khởi động Worker trước (có thể chạy trước Server):
   ```bash
   dotnet run --project Worker --no-build
   ```
2. Khởi động Server (HTTP/2 trên `http://localhost:5000`):
   ```bash
   dotnet run --project Server --no-build
   ```
3. Gọi từ Client:
   ```bash
   dotnet run --project Client --no-build -- "Doan KTX A" 25
   ```
4. Kiểm thử dữ liệu sai (server trả `InvalidArgument`):
   ```bash
   dotnet run --project Client --no-build -- "   " 5
   dotnet run --project Client --no-build -- "Doan KTX B" 0
   ```
