# Bài kiểm tra số 2 — Mã đề 05: Chuẩn bị suất ăn

Sinh viên: Tạ Hoàng Anh — dtc245200117.

## Cấu trúc

- `Shared/meals.proto`: hợp đồng unary `MealService.OrderMeals`, dùng chung cho Client và Server.
- `Shared/KitchenOrder.cs`: JSON phiếu gồm `TicketId`, `GroupName`, `MealCount`.
- `Server`: gRPC HTTP/2 tại `http://localhost:5000`, kiểm tra dữ liệu trước khi kết nối RabbitMQ, tạo mã GUID và gửi JSON qua default exchange vào `kitchen.orders`. Chờ publish và xác nhận broker trước khi trả cùng mã phiếu.
- `Client`: nhận hai đối số tên đoàn và số suất ăn; deadline 3 giây; phân biệt `DeadlineExceeded`, `InvalidArgument` và các lỗi gRPC khác.
- `Worker`: tự khai báo queue bền `kitchen.orders`, có thể chạy trước Server; `autoAck=false`, ACK sau khi ghi console, NACK `requeue=false` khi JSON sai hoặc phiếu không hợp lệ.

## Chuẩn bị

Cần .NET 10 và RabbitMQ trên localhost:5672, tài khoản mặc định guest/guest. Các package được restore từ `offline-feed` theo `NuGet.Config`.

```powershell
dotnet restore Test02Starter.slnx
dotnet build Test02Starter.slnx --no-restore
```

Nếu chưa có RabbitMQ:

```powershell
docker run -d --name test02-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Nếu đã có RabbitMQ dùng cổng 5672 thì dùng container đó.

## Chạy trong ba terminal tại thư mục solution

Terminal 1 — Worker (có thể mở trước Server):

```powershell
dotnet run --project Worker
```

Terminal 2 — Server:

```powershell
dotnet run --project Server
```

Terminal 3 — Client:

```powershell
dotnet run --project Client -- "Doan dtc245200117" 12
```

Client hiển thị mã phiếu; Worker in cùng mã phiếu, tên đoàn và số suất ăn. Dùng Ctrl+C để dừng Worker/Server.

Kiểm tra dữ liệu sai:

```powershell
dotnet run --project Client -- "   " 12
dotnet run --project Client -- "Doan dtc245200117" 0
```

Kết quả: `Du lieu khong hop le`, không phát phiếu vào queue. Số suất không phải số nguyên bị Client từ chối ngay tại dòng lệnh. Nếu lời gọi vượt 3 giây, Client hiển thị thông báo hết hạn; deadline không bảo đảm hủy được phiếu đã gửi tới broker, vì vậy không tự động gửi lại yêu cầu khi chưa biết kết quả.

## Đối chiếu 10 yêu cầu

| Mục | Triển khai |
| --- | --- |
| 1 | Proto định nghĩa unary OrderMeals với tên đoàn, số suất và mã phiếu |
| 2 | Server sinh lớp cơ sở, kế thừa trong MealService, AddGrpc và MapGrpcService |
| 3 | Client nhận đối số, gọi stub và in mã phiếu |
| 4 | Server trả InvalidArgument khi tên trống/whitespace hoặc số suất dưới 1 |
| 5 | GUID mới được dùng chung trong JSON và reply |
| 6 | Khai báo kitchen.orders, default exchange, routing key kitchen.orders, await publish |
| 7 | Worker độc lập tự khai báo queue trước khi consume |
| 8 | Giải mã JSON và in đủ ba trường |
| 9 | Deadline 3 giây và thông báo riêng cho hết hạn/dữ liệu sai |
| 10 | ACK thủ công sau khi ghi; JSON lỗi NACK requeue=false rồi nhận tin tiếp |
