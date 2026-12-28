# Bài kiểm tra số 2

Giải nén toàn bộ gói rồi mở Test02Starter.slnx. Viết bài trong ba project Client, Server và Worker theo mã đề được giao. Tự chọn vị trí, tạo hợp đồng .proto và cấu hình sinh mã cho máy khách và máy chủ.

Máy cần có .NET 10 SDK và RabbitMQ trên localhost. Trong thư mục chứa solution, chạy:

    dotnet restore Test02Starter.slnx
    dotnet build Test02Starter.slnx --no-restore

NuGet sử dụng thư mục offline-feed đi kèm. Nộp mã nguồn cả solution theo đề.

## Chạy bài làm

RabbitMQ phải chạy trên localhost. Mở ba cửa sổ terminal tại thư mục solution:

1. Khởi động worker: `dotnet run --project Worker`
2. Khởi động dịch vụ gRPC: `dotnet run --project Server`
3. Gửi yêu cầu: `dotnet run --project Client -- "Khoa Công nghệ" 12`

Dịch vụ gRPC nghe HTTP/2 tại `http://localhost:5000`. Có thể đổi địa chỉ client bằng biến môi trường `TICKET_SERVER_URL`.
