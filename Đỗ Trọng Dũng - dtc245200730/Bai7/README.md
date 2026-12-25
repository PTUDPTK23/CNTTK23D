# Bài 7 – Event-driven, pub/sub với RabbitMQ

**Đỗ Trọng Dũng · dtc245200730**

| Solution | Luồng chạy |
|---|---|
| `PubSubDemo` | EventPublisher → `demo.events` → hàng đợi riêng của mỗi EventSubscriber |
| `EventDrivenNotificationSystem` | Submission.Api (5200) → hàng đợi chấm → Grading.Worker → `edusubmit.submission.events` → Notification.Api (5300) → SignalR. Analytics.Worker nhận sự kiện qua hàng đợi riêng. |

## Cách chạy

Dùng .NET 10, RabbitMQ.Client 7.2.2 và Docker trong WSL Ubuntu. Kiểm tra `docker ps` trong WSL. Nếu container `edusubmit-rabbitmq` đang chạy, giữ cửa sổ đó mở. Khi cần bật mới, chạy lệnh sau trong một PowerShell riêng. Hai cổng 5672 và 15672 cần còn trống.

```powershell
wsl -u root -d Ubuntu -- docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200730 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

Trang quản trị [RabbitMQ](http://localhost:15672/) dùng `guest` / `guest`.

Trong `Bai7/PubSubDemo`, build một lần rồi chạy mỗi lệnh `dotnet run` trong một cửa sổ PowerShell riêng. Đợi ba subscriber sẵn sàng rồi phát.

```powershell
dotnet build
dotnet run --no-build --project src/EventSubscriber -- "order.*"
dotnet run --no-build --project src/EventSubscriber -- "user.*"
dotnet run --no-build --project src/EventSubscriber -- "#"
dotnet run --no-build --project src/EventPublisher
```

Trong `Bai7/EventDrivenNotificationSystem`, build một lần rồi mở các cửa sổ theo thứ tự dưới đây. Chờ hai API báo `Now listening on`, đợi Notification.Api và worker báo đang nghe, rồi chạy client. Cửa sổ Analytics dùng cho B7.

```powershell
dotnet build
dotnet run --no-build --project src/Submission.Api
dotnet run --no-build --project src/Notification.Api
dotnet run --no-build --project src/Grading.Worker
dotnet run --no-build --project src/Submission.RealtimeClient
dotnet run --no-build --project src/Analytics.Worker
```

Mở [requests.http](EventDrivenNotificationSystem/requests.http) bằng VS Code với REST Client để gửi từng ca. Đọc `submissionId` từ phản hồi ca 3, cập nhật `@id` khi cần, rồi gửi ca 5 sau khi worker chấm xong.

## Thứ tự chụp ảnh

Chụp cả màn hình bằng chế độ toàn màn hình của Win+Shift+S, thấy MSSV `dtc245200730` và đồng hồ ở thanh tác vụ. Lưu PNG vào `Bai7/anh`, mỗi ảnh tối đa 1 MB. Điền kết quả và số liệu từ ảnh thật.

| Ảnh | Cửa sổ, thao tác và nội dung cần thấy | Kết quả hoặc mã từ ảnh |
|---|---|---|
| [B1](anh/B1.png) | Đặt PowerShell chạy `docker run` cạnh trình duyệt ở **Overview**. Cần thấy lệnh có `--hostname rmq-dtc245200730` và node `rabbit@rmq-dtc245200730`. Với container đã bật, có thể hiện lệnh khởi chạy bằng cách bên dưới. | TODO |
| [B2](anh/B2.png) | Xếp bốn PowerShell chạy PubSubDemo theo phần Cách chạy. Cần thấy publisher phát và `order.*`, `user.*`, `#` có lần lượt 3, 2, 5 dòng `Nhan`. Cùng một sự kiện có cùng mã ở các cửa sổ nhận. | TODO |
| [B3](anh/B3.png) | Giữ ba subscriber đang chạy. Mở **Exchanges → demo.events → Bindings**, thấy ba mẫu `order.*`, `user.*`, `#` và tên node có MSSV. Sau đó có thể dừng cả ba subscriber. | TODO |
| [B4](anh/B4.png) | Xếp bốn PowerShell chạy Submission.Api, Notification.Api, Grading.Worker và RealtimeClient. Cần thấy client in `SignalR: submission … da cham xong` và cùng mã bài trong log worker, API thông báo. | TODO |
| [B5](anh/B5.png) | Giữ worker và Notification.Api. Mở **Connections**, thấy `Grading.Worker-dtc245200730`, `Notification.Api-dtc245200730` và node có MSSV. | TODO |
| [B6](anh/B6.png) | Trong VS Code, đặt `requests.http` bên trái và phản hồi bên phải. Gửi ca 3, cập nhật `@id`; xem ca 4 trả `200 Processing`, rồi chụp phản hồi ca 5 có `200`, `Graded`, điểm, mã bài và MSSV. Giữ cả hai phản hồi trên màn hình nếu đủ chỗ. | TODO |
| [B7](anh/B7.png) | Mở PowerShell chạy Analytics.Worker. Đợi xử lý hết các sự kiện đang chờ nếu có, rồi gửi lại ca 3. Chụp hai dòng `submission.received` và `submission.graded` của cùng mã bài cùng hai dòng thống kê. | TODO |
| [PT1](anh/PT1.png) | Trong PubSubDemo, mở subscriber `order.*`, `order.#`, `#` và một cửa sổ publisher. Phát `order.created.v2` bằng lệnh dưới. Chụp cửa sổ phát và các cửa sổ nhận để đối chiếu. | TODO |
| [PT2a](anh/PT2a.png) | Chạy Notification.Api ít nhất một lần để tạo binding, rồi Ctrl+C riêng cửa sổ đó. Giữ Submission.Api và worker. Gửi ca 3 đúng hai lần và chờ worker chấm xong. Mở **Queues** cạnh worker, thấy hàng đợi `edusubmit.notifications.submission-graded`, `Ready` và `Consumers`. | TODO |
| [PT2b](anh/PT2b.png) | Chạy lại Notification.Api bằng lệnh ở phần Cách chạy. Cần thấy hai dòng nhận sự kiện mang mã hai bài vừa nộp. | TODO |
| [PT3](anh/PT3.png) | Mở VS Code tại dòng routing key sửa tạm, PowerShell worker và PowerShell client. Chạy theo hướng dẫn dưới. Chụp log worker cùng thông báo hết thời gian chờ của client. | TODO |
| [PT4a](anh/PT4a.png) | Trong PubSubDemo, chạy `order.*` và phát `dup` bằng lệnh dưới. Cần thấy một lần xử lý và dòng `Bo qua trung lap` có cùng `EventId`. | TODO |
| [PT4b](anh/PT4b.png) | Tắt subscriber, sửa tạm khối `TryAdd` theo hướng dẫn dưới rồi chạy lại, phát `dup` lần nữa. Chụp hai dòng `Nhan` cùng mã sự kiện. | TODO |
| [CD1](anh/CD1.png) | Sau khi khôi phục hai đoạn sửa tạm, build lại hai solution. Chạy ba dịch vụ EduSubmit và client như B4. Chụp toàn màn hình khi client nhận điểm, cùng mã bài xuất hiện ở worker và Notification.Api. | TODO |

### Lệnh bổ sung khi chụp

Nếu B1 dùng container đã bật, mở PowerShell cạnh trang Overview và lấy dòng lệnh đang chạy.

```powershell
Get-CimInstance Win32_Process -Filter "Name='wsl.exe'" |
    Where-Object CommandLine -like '*docker run --name edusubmit-rabbitmq*' |
    Select-Object -ExpandProperty CommandLine -Unique
```

PT1 chạy các lệnh sau từ `PubSubDemo`, mỗi lệnh một cửa sổ. Đợi subscriber sẵn sàng trước khi phát.

```powershell
dotnet run --no-build --project src/EventSubscriber -- "order.*"
dotnet run --no-build --project src/EventSubscriber -- "order.#"
dotnet run --no-build --project src/EventSubscriber -- "#"
dotnet run --no-build --project src/EventPublisher -- order.created.v2
```

PT3 dừng Grading.Worker. Trong `EventDrivenNotificationSystem/src/Grading.Worker/Program.cs`, tại `PublishGradedEventAsync`, đổi tạm đối số `routingKey` thành `"submission.grade"`. Từ thư mục solution, chạy `dotnet run --project src/Grading.Worker` để build và chạy lại. Giữ hai API chạy, mở cửa sổ khác chạy `dotnet run --no-build --project src/Submission.RealtimeClient`. Chờ client hết 15 giây. Chụp xong, dừng worker, đổi lại `MessagingNames.SubmissionGradedRoutingKey` và chạy lại worker có build.

PT4a chạy `dotnet run --no-build --project src/EventSubscriber -- "order.*"`, rồi chạy `dotnet run --no-build --project src/EventPublisher -- dup` trong cửa sổ khác. Ở PT4b, dừng subscriber, mở `PubSubDemo/src/EventSubscriber/Program.cs`, dùng Ctrl+/ để chú thích toàn bộ khối `if (!processedIds.TryAdd(evt.EventId, 0))` tới dấu đóng khối. Build lại bằng `dotnet run --project src/EventSubscriber -- "order.*"` và phát lại `dup`. Chụp xong, dừng subscriber và bỏ chú thích để khôi phục khối kiểm tra. Giữ hai bản sửa tạm ngoài lịch sử commit.

## Bảng phá thử

Điền dự đoán trước khi chạy từng ca, rồi bổ sung kết quả thật và giải thích sau khi chụp.

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Phát khóa `order.created.v2` với các mẫu `order.*`, `order.#` và `#`. | TODO (Dũng tự viết) | TODO | TODO (Dũng tự viết) | [PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp hai bài, rồi bật lại. | TODO (Dũng tự viết) | TODO | TODO (Dũng tự viết) | [PT2a](anh/PT2a.png), [PT2b](anh/PT2b.png) |
| PT3 | Sửa tạm routing key mà worker dùng để phát kết quả. | TODO (Dũng tự viết) | TODO | TODO (Dũng tự viết) | [PT3](anh/PT3.png) |
| PT4 | Phát `dup` có và bỏ tạm kiểm tra `TryAdd`. | TODO (Dũng tự viết) | TODO | TODO (Dũng tự viết) | [PT4a](anh/PT4a.png), [PT4b](anh/PT4b.png) |

## Ba câu giải thích

1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker phát sự kiện thay vì gọi Notification.Api qua HTTP? Vẽ luồng với mã bài nộp thật.

   TODO (Dũng tự viết)

2. Vì sao mỗi subscriber dùng hàng đợi riêng? So sánh với nhiều worker chung hàng đợi ở Bài 6 và dẫn kết quả B2, PT1.

   TODO (Dũng tự viết)

3. Vì sao worker phát sự kiện trước khi ack job? Khi RabbitMQ giao ít nhất một lần, subscriber cần làm gì? Dẫn PT4.

   TODO (Dũng tự viết)
