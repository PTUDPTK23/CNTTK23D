# KTTX2 · Đề số 5 – Chuẩn bị suất ăn

**Họ và tên** Nguyễn Danh Hùng  
**Học phần** Phát triển ứng dụng phân tán · C#/.NET 10

## Chạy trên Windows

Máy cần có .NET 10 SDK và RabbitMQ đang chạy trên localhost. Các gói NuGet đã có trong thư mục `offline-feed`.

1. Giải nén toàn bộ bài. Mở `KTTX2.slnx` để xem mã nguồn.
2. Nhấp đúp `ChayBai.cmd` một lần. Chương trình biên dịch bài và mở hai cửa sổ Worker, Server.
3. Đợi thông báo “Server đã sẵn sàng”. Trong cửa sổ Client, nhập tên đoàn, nhấn Enter, nhập số suất ăn và nhấn Enter.
4. Đối chiếu mã phiếu do Client nhận với dòng thông báo trong Worker. Chọn Y để đặt thêm hoặc N để thoát Client. Dừng Server và Worker bằng Ctrl+C trong mỗi cửa sổ.

Tệp chạy tự chọn cổng 5673 khi phát hiện container Docker `kttx2-rabbitmq-1` đang dùng cổng này. Cổng mặc định của ứng dụng là 5672. Biến môi trường `RABBITMQ_PORT` có ưu tiên cao nhất.

## Chạy bằng dòng lệnh

Mở PowerShell tại thư mục chứa solution, sau đó chạy

```powershell
dotnet restore KTTX2.slnx
dotnet build KTTX2.slnx --no-restore
```

Mở ba cửa sổ PowerShell tại cùng thư mục. Nếu dùng RabbitMQ cổng 5673, chạy `$env:RABBITMQ_PORT = '5673'` trong cả cửa sổ Worker và Server trước khi chạy các lệnh dưới đây.

| Cửa sổ | Lệnh |
| --- | --- |
| 1 · Worker | `dotnet run --project Worker --no-build` |
| 2 · Server | `dotnet run --project Server --no-build` |
| 3 · Client | `dotnet run --project Client --no-build -- "Đoàn A" 12` |

## Kiểm tra kết quả

| Đầu vào | Kết quả mong đợi |
| --- | --- |
| `"Đoàn A" 12` | Client nhận mã phiếu. Worker in đúng mã, tên đoàn và 12 suất. |
| `"   " 3` hoặc `"Đoàn A" 0` | Server trả `InvalidArgument`. Worker không nhận phiếu. |
| Dịch vụ không phản hồi trong 3 giây | Client báo `DeadlineExceeded`. |
| JSON sai cú pháp trong hàng đợi | Worker từ chối thông điệp, không đưa lại vào hàng đợi và tiếp tục nhận phiếu. |

## Luồng xử lý

- `Shared/meals.proto` định nghĩa RPC unary `OrderMeals`. Client và Server sinh mã từ cùng tệp này.
- Client kết nối gRPC qua HTTP/2 tại `http://localhost:5055`.
- Server kiểm tra dữ liệu, tạo mã phiếu và gửi JSON qua exchange mặc định với routing key `kitchen.orders`. Server đợi RabbitMQ xác nhận rồi trả mã phiếu.
- Worker tự khai báo hàng đợi nên có thể chạy trước Server. Với phiếu hợp lệ, Worker ghi một dòng ra console rồi mới gửi ACK. Hai chương trình dùng chung kiểu dữ liệu `MealTicket` trong `Shared/Kitchen.cs`.
