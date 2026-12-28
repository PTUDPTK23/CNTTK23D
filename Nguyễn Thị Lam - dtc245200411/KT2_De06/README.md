# KT2 – Đề 06: Cấp vé hội thảo

Solution gồm ba project `Client`, `Server`, `Worker` và hợp đồng dùng chung trong `Protos/tickets.proto`. Server kiểm tra dữ liệu, tạo mã phiếu, gửi JSON vào RabbitMQ queue `conference.tickets` rồi trả mã phiếu. Worker dùng manual acknowledgment: xác nhận sau khi xử lý JSON hợp lệ và từ chối JSON lỗi để tiếp tục nhận phiếu tiếp theo.

## Chạy

Cần .NET 10 SDK và RabbitMQ chạy tại `localhost` (cổng mặc định 5672). Mở PowerShell tại thư mục `KT2_De06`:

```powershell
dotnet restore .\Test02Starter.slnx
dotnet build .\Test02Starter.slnx --no-restore
```

Chạy mỗi lệnh sau trong một terminal riêng, theo thứ tự Worker, Server, rồi Client:

```powershell
dotnet run --project .\Worker\Worker.csproj
```

```powershell
dotnet run --project .\Server\Server.csproj
```

```powershell
dotnet run --project .\Client\Client.csproj -- "Đơn vị A" 5
```

Client in mã phiếu khi thành công; Worker in mã phiếu, đơn vị và số vé sau khi nhận thông điệp.
