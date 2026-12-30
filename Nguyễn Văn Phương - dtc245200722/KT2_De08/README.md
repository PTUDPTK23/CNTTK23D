# Bài kiểm tra số 2

Giải nén toàn bộ gói rồi mở Test02Starter.slnx. Viết bài trong ba project Client, Server và Worker theo mã đề được giao. Tự chọn vị trí, tạo hợp đồng .proto và cấu hình sinh mã cho máy khách và máy chủ.

Máy cần có .NET 10 SDK và RabbitMQ trên localhost. Trong thư mục chứa solution, chạy:

    dotnet restore Test02Starter.slnx
    dotnet build Test02Starter.slnx --no-restore

NuGet sử dụng thư mục offline-feed đi kèm. Nộp mã nguồn cả solution theo đề.

## Cách chạy bài làm (mã đề 08 – Cấp vật tư cho xưởng)

Chạy RabbitMQ trước, rồi mở 3 terminal tại thư mục này:

    dotnet run --project Worker
    dotnet run --project Server
    dotnet run --project Client -- VT-001 5

Worker có thể chạy trước Server vì cả hai cùng khai báo hàng đợi `workshop.materials`. Server nghe ở `http://localhost:5080` (HTTP/2).

Các ca thử:

| Lệnh | Kết quả |
|---|---|
| `dotnet run --project Client -- VT-001 5` | In mã phiếu; Worker in cùng mã đó |
| `dotnet run --project Client -- " " 5` | Lỗi dữ liệu: mã mặt hàng trống |
| `dotnet run --project Client -- VT-001 0` | Lỗi dữ liệu: số lượng nhỏ hơn 1 |
| Tạm dừng RabbitMQ (`docker pause`) rồi gọi Client | Lỗi hết hạn sau 3 giây |
| Gửi `{"ticketId":` vào hàng đợi từ trang quản trị | Worker từ chối, vẫn nhận phiếu sau |
