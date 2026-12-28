# Bài kiểm tra số 2 · Mã đề 05 · Chuẩn bị suất ăn

Solution gồm **Client**, **Server**, **Worker** và hợp đồng dùng chung `Shared/meals.proto`.
Cần .NET SDK hỗ trợ `net10.0`, .NET 10 Runtime, ASP.NET Core 10 Runtime và RabbitMQ.
NuGet dùng gói trong `offline-feed`.

Từ thư mục chứa solution, chạy:

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

Khi RabbitMQ đã chạy trên `localhost:5672`, mở ba terminal và chạy mỗi lệnh ở một terminal:

```powershell
dotnet run --project Worker
dotnet run --project Server
dotnet run --project Client -- "Đoàn Hoa Sen" 25
```

Client in mã phiếu. Worker in cùng mã phiếu, tên đoàn và số suất ăn.
Có thể chạy Worker trước Server vì cả hai đều khai báo hàng đợi `kitchen.orders`.

Để thử lỗi dữ liệu, chạy `dotnet run --project Client -- "Đoàn Hoa Sen" 0`.
Client hiển thị lỗi InvalidArgument và Server không gửi phiếu vào hàng đợi.
