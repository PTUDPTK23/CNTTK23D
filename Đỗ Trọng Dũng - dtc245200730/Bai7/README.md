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

## Ảnh từng bước

| Ảnh | Nội dung | Kết quả |
|---|---|---|
| ![B1](anh/B1.png) | RabbitMQ chạy với `--hostname rmq-dtc245200730`, trang Overview | 10:15, node rabbit@rmq-dtc245200730; PowerShell hiện lệnh docker run. |
| ![B2](anh/B2.png) | PubSubDemo: publisher phát 5 sự kiện, ba subscriber `order.*`, `user.*`, `#` | 10:16, order.* nhận 3, user.* nhận 2, # nhận 5. order.created có mã EVT-0730-592253. |
| ![B3](anh/B3.png) | Exchange `demo.events`, bảng Bindings có 3 dòng | 10:29, demo.events có ba binding #, order.*, user.*. |
| ![B4](anh/B4.png) | EduSubmit: Submission.Api, Notification.Api, Grading.Worker và client nhận điểm qua SignalR | 10:24:38–10:24:40, bài 73001 được chấm 8 điểm và client nhận SignalR. |
| ![B5](anh/B5.png) | Tab Connections: tên kết nối của worker và Notification.Api có MSSV | 10:26, Connections có Notification.Api-dtc245200730 và Grading.Worker-dtc245200730. |
| ![B6](anh/B6.png) | `requests.http`: ca 4 trả Processing, ca 5 trả Graded | 10:36, ca 5 trả 200 Graded, submissionId 73001, score 8, studentId dtc245200730. |
| ![B7](anh/B7.png) | BT1: Analytics.Worker nhận `submission.received` và `submission.graded` | 10:33 và 10:34, Analytics nhận submission.received và submission.graded của bài 73001. Thống kê cuối là 2 bài nhận, 2 bài chấm. |
| ![CD1](anh/CD1.png) | Chạy đúng toàn hệ thống sau khi trả lại code của PT3 và PT4 | 10:43:17–10:43:19, client nhận SignalR của bài 73001, score 8; worker và Notification.Api cùng ghi mã 73001. |

## Phá thử

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Bật thêm subscriber `order.#`, phát `order.created.v2` | `order.*` sẽ không nhận tin ba từ; `order.#` và `#` sẽ nhận. | 10:22, EVT-0730-699625 đến order.# và #; order.* không nhận. | Khóa `order.created.v2` có ba từ. `*` khớp đúng một từ nên `order.*` chỉ hợp với khóa hai từ. `#` khớp không hoặc nhiều từ nên `order.#` và `#` đều hợp. | ![PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp 2 bài, rồi bật lại | Hai sự kiện sẽ nằm trong hàng đợi khi tắt Notification.Api và được nhận khi bật lại. | 11:16, PT2a có Ready 2, Consumers 0; worker chấm bài 73007 và 73008. PT2b nhận cả hai bài, mỗi bài 8 điểm. | Hàng đợi `edusubmit.notifications.submission-graded` là hàng đợi bền và vẫn bind vào exchange khi Notification.Api tắt, nên sự kiện được giữ lại. Worker không biết bên nhận đang tắt nên không báo lỗi. Nếu chưa từng có hàng đợi nào bind thì sự kiện mất, vì exchange không lưu tin. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker phát với routing key sai `submission.grade` | Worker vẫn báo đã phát, nhưng client sẽ chờ hết giờ vì khóa định tuyến bị sai. | 10:40:51 nộp bài 73004, worker báo chấm lúc 10:40:53. Client báo hết thời gian chờ. | Không binding nào khớp `submission.grade` nên exchange bỏ sự kiện. Do `mandatory: false`, RabbitMQ không báo lại cho worker, và log vẫn in `submission.graded` vì đó là chuỗi viết sẵn. Dùng hằng số trong `EduSubmit.Contracts` thì tránh được lỗi gõ sai. | ![PT3](anh/PT3.png) |
| PT4 | Phát `dup`, có và không có khối `TryAdd` | Có `TryAdd` thì tin trùng bị bỏ qua. Bỏ khối này thì cùng một sự kiện được xử lý hai lần. | 10:22, EVT-0730-0d3ca3 được bỏ qua lần trùng. 10:23, EVT-0730-d1d65f có hai dòng Nhan khi bỏ TryAdd. | Hai tin có cùng `EventId`. Có `TryAdd` thì subscriber nhận ra mã đã xử lý, bỏ qua nhưng vẫn ack. Bỏ khối này thì mỗi tin được xử lý như tin mới. Với sự kiện thanh toán, xử lý hai lần có thể trừ tiền hoặc giao hàng hai lần. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Ba câu giải thích

**1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?**

Yêu cầu là nhờ một bên cụ thể làm một việc và chờ trả lời, ví dụ client gọi `POST /api/submissions` và nhận 202. Sự kiện là báo một việc đã xảy ra, ví dụ `submission.graded`, bên phát không biết ai nhận và không chờ. Nếu worker gọi HTTP thì khi Notification.Api tắt, worker gặp lỗi hoặc mất kết quả, và mỗi lần thêm bên nhận lại phải sửa worker. Với sự kiện, PT2 cho thấy Notification.Api tắt mà worker vẫn chấm bình thường, và BT1 thêm Analytics.Worker mà không sửa dòng nào ở worker.

Luồng của bài 73001 (ảnh B4):

```text
Client --POST--> Submission.Api --202, mã 73001--> Client
Submission.Api --job 73001--> [edusubmit.grading.jobs] --> Grading.Worker (chấm 2 giây)
Grading.Worker --submission.graded--> (edusubmit.submission.events)
    --> [edusubmit.notifications.submission-graded] --> Notification.Api --SignalR nhóm submission:73001--> Client
    --> [edusubmit.analytics.submission-events] --> Analytics.Worker
```

**2. Vì sao mỗi subscriber có một hàng đợi riêng?**

Exchange chép sự kiện vào từng hàng đợi có binding khớp, nên mỗi subscriber có một bản sao riêng. Ở Bài 6, nhiều worker cùng nghe một hàng đợi thì chia nhau việc, mỗi tin chỉ một worker nhận. Ở ảnh B2, publisher phát 5 sự kiện, `order.*` nhận 3, `user.*` nhận 2 và `#` nhận đủ 5: tổng 10 lượt nhận từ 5 sự kiện, nên đây là chép chứ không phải chia. Ảnh PT1 cho thấy mỗi hàng đợi chỉ nhận những gì khớp mẫu của nó. Nếu các subscriber dùng chung một hàng đợi thì mỗi bên chỉ thấy một phần sự kiện.

**3. Vì sao worker phát sự kiện trước rồi mới ack?**

Nếu ack trước mà worker sập khi chưa kịp phát thì job đã bị xóa, bài đã chấm nhưng không ai biết điểm. Phát trước, ack sau thì khi sập ở giữa, RabbitMQ giao lại job, worker chấm và phát lại. Cách này không mất kết quả nhưng có thể phát trùng. RabbitMQ giao ít nhất một lần nên bên nhận phải chống trùng bằng mã sự kiện. Ở PT4, có `TryAdd` thì sự kiện trùng bị bỏ qua, bỏ `TryAdd` thì cùng một `EventId` bị xử lý hai lần.
