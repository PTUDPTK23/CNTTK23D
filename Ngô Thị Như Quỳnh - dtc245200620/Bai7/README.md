# Bài 7 – Event-driven và Pub/Sub

Ngô Thị Như Quỳnh · dtc245200620

## Chạy bài

Bước 0. Mở Docker Desktop. Nếu container `bai7-rabbitmq` chưa chạy, dùng lệnh sau.

```powershell
docker run -d --name bai7-rabbitmq --hostname rmq-dtc245200620 --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Trang quản trị RabbitMQ ở http://localhost:15672, tài khoản demo `guest / guest`.

### PubSubDemo

Từ thư mục `PubSubDemo`, build bằng `dotnet build`. Mở ba cửa sổ và chạy ba subscriber. Khi cả ba đã in dòng đang nghe, mở cửa sổ thứ tư để chạy publisher.

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher
```

### EduSubmit 7.3

Từ thư mục `EventDrivenNotificationSystem`, build bằng `dotnet build`. Chạy mỗi lệnh trong một cửa sổ riêng, theo thứ tự sau.

```powershell
dotnet run --project src/Submission.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Notification.Api
dotnet run --project src/Submission.RealtimeClient
```

Cổng mặc định của Submission.Api là 5200 và Notification.Api là 5300. Khi chụp ảnh, cổng 5300 đang được dùng nên bài chạy Notification.Api bằng `dotnet run --project src/Notification.Api -- --urls=http://127.0.0.1:5307`. Trước khi chạy client trong cửa sổ của client, đặt `$env:NotificationUrl = "http://127.0.0.1:5307"`. Nếu chạy REST Client với cổng 5307, đổi biến `@notification` tương ứng trong `requests.http`.

Trong REST Client, chạy ca 3 trước ca 4 và 5 để lấy mã bài. Chờ khoảng 2 giây sau khi nộp rồi chạy ca 5. Dãy trạng thái đã kiểm tra là **200, 200, 202, 200, 200, 404, 404, 400**.

## Ảnh từng bước

| Ảnh | Kết quả |
|---|---|
| ![B1](anh/B1.png) | ![Overview](anh/B1-overview.png) Docker và RabbitMQ chạy với node `rabbit@rmq-dtc245200620`. |
| ![B2](anh/B2.png) | Publisher phát 5 sự kiện. `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. |
| ![B3](anh/B3.png) | Trang Exchanges của RabbitMQ hiển thị ba binding của exchange `demo.events`. |
| ![B4](anh/B4.png) | Client nộp bài 62001, nhận 202 và nhận điểm 8 qua SignalR. |
| ![B5](anh/B5.png) | Tab Connections hiển thị kết nối của Grading.Worker và Notification.Api có MSSV. |
| ![B6](anh/B6.png) | VS Code hiển thị requests.http và kết quả REST thực tế lấy bằng PowerShell, có `Processing` và `Graded` cho cùng mã bài. |
| ![CD1](anh/CD1.png) | Luồng EduSubmit chạy đúng. |

## Phá thử

| Ca | Thao tác | Dự đoán trước khi chạy | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Mở thêm subscriber `order.#`, rồi chạy publisher với `order.created.v2`. | `order.*` không nhận, `order.#` và `#` nhận. | Mã `EVT-0620-c4c1f9f4` tới `order.#` và `#`. | `*` khớp đúng một phần. `#` khớp từ 0 phần trở lên. | ![PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api bằng Ctrl+C, nộp hai bài rồi bật lại. | Hai tin nằm chờ, bật lại sẽ nhận cả hai. | Ready = 2, Consumers = 0. Ảnh PT2a chụp lại trên tab Queues. Ảnh PT2b ghi lần chạy trước đó, khi bật lại nhận 62003 và 62004. | Hàng đợi bền vẫn được bind khi dịch vụ tắt. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Chạy worker với đối số `submission.grade`, sau đó chạy client. | Worker vẫn in đã phát, client hết thời gian chờ. | Worker in đã phát bài 62005 với khóa `submission.grade`. Client đợi 15 giây rồi hết giờ. | Binding nghe `submission.graded`. Khóa sai không khớp và publisher dùng `mandatory: false`. Sau khi thử chạy lại worker với cấu hình mặc định. | ![PT3](anh/PT3.png) |
| PT4 | Phát `dup` khi subscriber chạy mặc định, rồi chạy lại subscriber với `--allow-duplicates` và phát `dup` lần nữa. | Lần đầu xử lý một lần. Lần sau xử lý hai lần cùng mã. | `EVT-0620-557ddd37` được nhận một lần, lần lặp bị bỏ qua. `EVT-0620-8fa3ac45` được xử lý hai lần khi tắt chống trùng. | Subscriber dùng `TryAdd` để nhớ EventId và vẫn ack bản lặp. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Ba câu giải thích

1. Job yêu cầu worker chấm một bài. Sự kiện báo bài đã được chấm. Với bài **62001**, luồng chạy là Client → Submission.Api → hàng đợi job → Grading.Worker → `submission.graded` → hàng đợi Notification.Api → SignalR → Client nhận điểm 8. Worker chỉ phát sự kiện nên có thể thêm subscriber mà không phải sửa worker.
2. Mỗi subscriber có hàng đợi riêng để nhận bản sao sự kiện khớp mẫu. B2 phát 5 tin, `order.*` nhận 3, `user.*` nhận 2 và `#` nhận cả 5. PT1 cho thấy cùng mã tin đến `order.#` và `#`. Ở Bài 6, nhiều worker dùng chung một hàng đợi để chia việc nên mỗi job được giao cho một worker trong mỗi lần giao.
3. Worker phát kết quả trước rồi mới ack job. Nếu worker dừng trước ack, RabbitMQ có thể giao lại job để xử lý. Vì một sự kiện có thể tới nhiều lần, subscriber cần nhớ mã đã xử lý. Trong PT4, với `TryAdd`, mã `EVT-0620-557ddd37` được xử lý một lần và bản lặp vẫn được ack. Kho mã của demo nằm trong bộ nhớ nên mất khi khởi động lại.
