# Bài kiểm tra số 2 – Mã đề 05: Chuẩn bị suất ăn

Solution gồm `Client`, `Server`, `Worker` và hợp đồng gRPC dùng chung tại `Contracts/meals.proto`. Server nhận yêu cầu `OrderMeals`, kiểm tra đầu vào, tạo mã phiếu, gửi JSON vào RabbitMQ queue bền `kitchen.orders`, rồi mới trả mã phiếu. Worker chạy độc lập, có thể khởi động trước server; worker chỉ ack sau khi in xong phiếu, JSON sai bị nack với `requeue=false`. Client đặt deadline 3 giây và phân biệt lỗi timeout với `InvalidArgument`.

## Mở bài

Mở thư mục chứa `Test02Starter.slnx`. Đọc `README.md` để chạy theo hướng dẫn hoặc mở solution trong IDE để xem toàn bộ project.

## Yêu cầu môi trường

- .NET 10 SDK.
- Docker đang chạy.
- Gói NuGet dùng `offline-feed` đi kèm.

## Khởi động RabbitMQ

Mở PowerShell tại thư mục solution. Lệnh dưới đây khởi động container nếu đã có, hoặc tạo container RabbitMQ lần đầu:

```powershell
$exists = docker ps -a --format "{{.Names}}" | Where-Object { $_ -eq "test02-rabbitmq" }
if ($exists) { docker start test02-rabbitmq } else { docker run -d --name test02-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management }
Test-NetConnection localhost -Port 5672
```

Chỉ tiếp tục khi kết quả có `TcpTestSucceeded : True`. Giao diện RabbitMQ: `http://localhost:15672` (đăng nhập `guest` / `guest`).

## Restore và build

Tại thư mục chứa `Test02Starter.slnx`:

```powershell
dotnet restore .\Test02Starter.slnx
dotnet build .\Test02Starter.slnx --no-restore
```

## Chạy thử

Mở ba cửa sổ PowerShell tại thư mục solution. Giữ Worker và Server chạy trong suốt lúc gửi yêu cầu.

**Cửa sổ 1 – Worker (chạy trước Server):**

```powershell
dotnet run --project .\Worker --no-build
```

Mong đợi: `Worker dang nghe kitchen.orders; Ctrl+C de dung.`

**Cửa sổ 2 – gRPC Server:**

```powershell
dotnet run --project .\Server --no-build
```

Server lắng nghe gRPC HTTP/2 không TLS tại `http://localhost:5107`.

**Cửa sổ 3 – Client hợp lệ:**

```powershell
dotnet run --project .\Client --no-build -- "Doan Thuc Hanh" 4
```

Client in `Ma phieu: MEAL-...`; cửa sổ Worker in cùng mã phiếu, tên đoàn và số suất.

**Thử lỗi InvalidArgument:**

```powershell
dotnet run --project .\Client --no-build -- "   " 4
dotnet run --project .\Client --no-build -- "Doan Thuc Hanh" 0
```

Client sẽ hiện `Loi du lieu InvalidArgument`. Client tự đặt deadline 3 giây; nếu server không phản hồi kịp, client hiện thông báo hết thời gian chờ.

Dừng Worker và Server bằng `Ctrl+C`. Khi muốn dừng RabbitMQ container:

```powershell
docker stop test02-rabbitmq
```

