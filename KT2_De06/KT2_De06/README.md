# Bài kiểm tra số 2 — Mã đề 06: Cấp vé hội thảo

Solution gồm ba project `Client`, `Server`, `Worker` và hợp đồng gRPC dùng chung tại `Contracts/conference.proto`.

## Yêu cầu môi trường

- .NET 10 SDK.
- RabbitMQ đang chạy trên `localhost` (mặc định cổng 5672).
- NuGet dùng nguồn offline trong thư mục `offline-feed` đi kèm.

## Build

Mở terminal tại thư mục chứa `Test02Starter.slnx`:

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

## Chạy chương trình

Mở 3 terminal tại thư mục solution và chạy theo thứ tự dưới đây. Worker có thể chạy trước dịch vụ gRPC vì worker tự khai báo queue.

Terminal 1 — Worker:

```powershell
dotnet run --project Worker/Worker.csproj
```

Terminal 2 — Server gRPC:

```powershell
dotnet run --project Server/Server.csproj
```

Terminal 3 — Client (tên đơn vị và số vé là tham số dòng lệnh):

```powershell
dotnet run --project Client/Client.csproj -- "Trường Đại học ABC" 5
```

Client đặt deadline 3 giây. Server kiểm tra dữ liệu, tạo mã phiếu, khai báo queue `conference.tickets`, rồi gửi JSON qua default exchange với routing key `conference.tickets`. Worker dùng manual acknowledgement: ack sau khi in phiếu; JSON lỗi bị nack với `requeue=false`.

## Kiểm tra lỗi dữ liệu

```powershell
dotnet run --project Client/Client.csproj -- "   " 2
dotnet run --project Client/Client.csproj -- "Trường Đại học ABC" 0
```

Hai trường hợp trên được server trả về `InvalidArgument` và client hiển thị thông báo lỗi dữ liệu.
