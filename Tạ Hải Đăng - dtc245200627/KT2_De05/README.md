# Bài kiểm tra số 2 — Mã đề 05

## Cấu hình
- Cần .NET 10 SDK và RabbitMQ đang chạy trên localhost.
- Đổi RabbitMQ host bằng biến môi trường `RABBITMQ_HOST` nếu cần.
- Server lắng nghe `http://localhost:5000` theo mặc định; client có thể đổi địa chỉ bằng `GRPC_SERVER`.

## Chạy
Mở ba terminal tại thư mục solution:

```powershell
dotnet run --project Server
```

```powershell
dotnet run --project Worker
```

```powershell
dotnet run --project Client -- "Đội A" 12
```

Client đặt deadline 3 giây và phân biệt lỗi hết hạn với `InvalidArgument`. Server từ chối tên đội trống hoặc số suất ăn nhỏ hơn 1. Với dữ liệu hợp lệ, server tạo JSON gồm mã phiếu, tên đội và số suất rồi publish qua direct exchange `meal.orders`, routing key `meal.order`, tới queue `kitchen.orders`. Worker tắt auto-ack, in một dòng và ack sau khi xử lý thành công; JSON lỗi được nack với `requeue=false`.

Trong VS Code, mở **Terminal → Run Task** rồi chọn `Build solution`, `Run gRPC server`, `Run RabbitMQ worker` hoặc `Send sample order`.
