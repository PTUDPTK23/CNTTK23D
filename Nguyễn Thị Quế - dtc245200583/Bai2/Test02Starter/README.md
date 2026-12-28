# Cấp vé hội thảo

Solution gồm ba ứng dụng .NET 8: dịch vụ gRPC `Server`, ứng dụng gọi `Client` và consumer `Worker`. Hợp đồng dùng chung nằm tại `Proto/tickets.proto`.

## Chạy

Yêu cầu .NET 8 SDK và RabbitMQ trên `localhost`.

```powershell
dotnet restore Test02Starter.sln
dotnet build Test02Starter.sln --no-restore
```

Mở ba terminal tại thư mục chứa solution, khởi động worker trước hoặc sau server:

```powershell
dotnet run --project Worker
dotnet run --project Server
dotnet run --project Client -- "Đại học A" 5
```

Dịch vụ gRPC lắng nghe `http://localhost:51908` qua HTTP/2. Client đặt deadline 3 giây. Worker nhận queue `conference.tickets` với manual ack; JSON lỗi bị loại khỏi queue.

## Lệnh minh chứng nâng cao

Để tái hiện deadline, dừng Server thường rồi chạy trong PowerShell:

```powershell
$env:TicketRequestDelayMs = '4000'
dotnet run --project Server
```

Gọi Client hợp lệ từ terminal khác; Client sẽ báo hết hạn sau 3 giây. Dừng Server sau phép thử. Khi chạy lại trong cùng terminal, xóa biến bằng `Remove-Item Env:TicketRequestDelayMs`.

Để phát JSON sai vào queue trong lúc Worker thường đang chạy:

```powershell
dotnet run --project Worker -- --publish-invalid-json
```

Worker đang chờ sẽ ghi lỗi parse và nack message với `requeue=false`.
