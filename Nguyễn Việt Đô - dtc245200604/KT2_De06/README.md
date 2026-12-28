# Bài kiểm tra số 2 – Mã đề 06: Cấp vé hội thảo

Giải nén toàn bộ gói rồi mở `Test02Starter.slnx`. Hợp đồng gRPC dùng chung nằm ở `Shared/tickets.proto`.

Máy cần có .NET 10 SDK và RabbitMQ trên localhost. Trong thư mục chứa solution, chạy:

    dotnet restore Test02Starter.slnx
    dotnet build Test02Starter.slnx --no-restore

NuGet chỉ sử dụng thư mục `offline-feed` đi kèm; không cần tải gói từ Internet.

Mở ba terminal tại thư mục chứa solution. Có thể chạy Worker trước Server:

```text
dotnet run --project Worker --no-build
dotnet run --project Server --no-build
dotnet run --project Client --no-build -- "Đơn vị Ánh Dương" 3
```

Client in mã phiếu; Worker in cùng mã phiếu, tên đơn vị và số vé. Thử số vé `0` để kiểm tra lỗi dữ liệu.
