# Bài kiểm tra số 2 — Mã đề 06

Solution C#/.NET thực hiện yêu cầu 1–10 của bài cấp vé hội thảo.

## Cấu trúc

- `Shared/tickets.proto` là hợp đồng gRPC dùng chung.
- `Shared/TicketMessage.cs` định nghĩa dữ liệu JSON và tên hàng đợi.
- `Server` cung cấp dịch vụ gRPC tại `http://localhost:5187`, kiểm tra đầu vào và gửi JSON đến RabbitMQ.
- `Client` nhận tên đơn vị và số vé từ dòng lệnh.
- `Worker` nhận thông điệp từ `conference.tickets` và ghi thông tin ra console.

## Chạy chương trình

Cần .NET 10 SDK và RabbitMQ trên localhost, cổng 5672. Mặc định dùng tài khoản RabbitMQ `guest` / `guest`.

Tại thư mục chứa solution, chạy

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

Mở ba cửa sổ terminal tại thư mục solution. Có thể chạy worker trước server.

```powershell
dotnet run --project Worker --no-launch-profile
```

```powershell
dotnet run --project Server --no-launch-profile
```

```powershell
dotnet run --project Client --no-launch-profile -- "Khoa CNTT" 3
```

Máy khách hiển thị mã phiếu. Worker hiển thị cùng mã, tên đơn vị và số vé. Có thể kiểm tra dữ liệu không hợp lệ bằng lệnh

```powershell
dotnet run --project Client --no-launch-profile -- "Khoa CNTT" 0
```

Máy chủ trả `InvalidArgument` và không gửi thông điệp trong trường hợp này.

## Phần nâng cao

Client đặt deadline 3 giây và hiển thị thông báo riêng cho `DeadlineExceeded` và `InvalidArgument`.

Worker dùng `autoAck: false`. Sau khi in phiếu hợp lệ, Worker gửi `BasicAckAsync`. JSON sai cú pháp hoặc thông tin phiếu không hợp lệ được từ chối bằng `BasicRejectAsync` với `requeue: false`, sau đó Worker tiếp tục nhận phiếu.

## Cấu hình tùy chọn

Mặc định gRPC dùng cổng 5187 và RabbitMQ dùng localhost:5672. Có thể đặt `CONFERENCE_GRPC_PORT` cho cả Client và Server, hoặc `CONFERENCE_RABBITMQ_URI` cho cả Server và Worker nếu cần đổi địa chỉ kết nối RabbitMQ.
