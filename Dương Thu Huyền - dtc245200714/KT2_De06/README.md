# Đề 06 - Cấp vé hội thảo

## Yêu cầu môi trường

- .NET 10 SDK
- RabbitMQ trên localhost, cổng 5672, tài khoản mặc định guest/guest.

## Chạy

Mở terminal tại thư mục chứa Test02Starter.slnx.

    dotnet restore Test02Starter.slnx -m:1
    dotnet build Test02Starter.slnx --no-restore -m:1

Mở ba terminal riêng, chạy lần lượt:

    dotnet run --project Worker
    dotnet run --project Server
    dotnet run --project Client -- "Khoa CNTT" 5

Máy khách mặc định gọi http://127.0.0.1:5080 qua HTTP/2.
Có thể đặt biến môi trường TICKET_PORT giống nhau ở Server và Client để đổi cổng.

Thử dữ liệu sai:

    dotnet run --project Client -- "Khoa CNTT" 0

Server xác thực trước khi gửi. Worker in mã phiếu, đơn vị và số vé rồi gửi ack.
JSON sai hoặc phiếu không hợp lệ bị nack với requeue=false.

## Cấu trúc

- Contracts/tickets.proto: hợp đồng gRPC unary.
- Contracts/TicketMessage.cs: cấu trúc JSON và tên hàng đợi.
- Server: dịch vụ gRPC và gửi vào default exchange.
- Client: máy khách dòng lệnh, deadline 3 giây.
- Worker: consumer độc lập, ack thủ công.
- offline-feed: các gói NuGet dùng để restore ngoại tuyến.

Đã kiểm tra build và trường hợp InvalidArgument. Cần RabbitMQ đang chạy để kiểm tra luồng gửi và nhận hoàn chỉnh.
