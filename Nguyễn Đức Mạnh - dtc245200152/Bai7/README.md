# Bài 7 – Event-driven và pub/sub với RabbitMQ

Nguyễn Đức Mạnh – dtc245200152 · .NET 10 · RabbitMQ.Client 7.2.2 · SignalR.Client 10.0.15

| Thư mục | Nội dung |
|---|---|
| `PubSubDemo/` | 1 bên phát, nhiều bên nhận theo mẫu `order.*`, `user.*`, `#` |
| `EventDrivenNotificationSystem/` | Submission.Api :5200 → Grading.Worker → sự kiện `submission.graded` → Notification.Api :5300 → SignalR → máy khách |
| `anh/` | Ảnh chụp trên máy của em |

## 1. Cách chạy

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200152 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

PubSubDemo (mỗi lệnh một cửa sổ):

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher
```

EventDrivenNotificationSystem (mỗi lệnh một cửa sổ):

```powershell
dotnet run --project src/Submission.Api
dotnet run --project src/Notification.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Submission.RealtimeClient
```

## 2. Ảnh từng bước

| Ảnh | Nội dung | Kết quả trên máy em |
|---|---|---|
| B1 | RabbitMQ `rabbit@rmq-dtc245200152` | ![B1](anh/B1.png) |
| B2 | 4 cửa sổ PubSubDemo, nhận 3 / 2 / 5 | Cùng mã `EVT-0152-c81b79` có ở `order.*` và `#` ![B2](anh/B2.png) |
| B3 | 3 dòng Bindings của `demo.events` | ![B3](anh/B3.png) |
| B4 | 4 cửa sổ EduSubmit, máy khách nhận SignalR | Bài 15201: nộp 08:58:39, có điểm 08:58:41 ![B4](anh/B4.png) |
| B5 | Connections: Grading.Worker, Notification.Api | ![B5](anh/B5.png) |
| B6 | requests.http ca 5: 200 Graded | ![B6](anh/B6.png) |

## 3. Phá thử

Cột Dự đoán được ghi theo lý thuyết, sau khi đã chạy.

| Ca | Thao tác | Dự đoán | Kết quả | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Bật `order.*`, `order.#`, `#`, phát `order.created.v2` | `order.*` không nhận; `order.#` và `#` nhận | `EVT-0152-60b722` có ở `order.#` và `#` lúc 09:01:43; `order.*` không có dòng `Nhan` nào | Khóa này có 3 từ. `*` thay đúng một từ nên `order.*` chỉ khớp khóa 2 từ; `#` thay không hoặc nhiều từ nên vẫn khớp. Không có lỗi nào báo ra, nên thêm `.v2` vào khóa có thể làm bên nhận cũ mất sự kiện mà không ai biết | ![PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp 2 bài, bật lại | Worker vẫn chấm; sự kiện nằm chờ, bật lại thì nhận đủ | Bài 15202, 15203 vẫn được chấm (09:03:22, 09:03:24). Hàng đợi thông báo: Ready 2, Consumers 0. Bật lại: nhận đủ 2 sự kiện, Ready về 0 | Hàng đợi `edusubmit.notifications.submission-graded` là durable, không autoDelete nên vẫn còn và vẫn được bind khi dịch vụ tắt. Hàng đợi tạm của PubSubDemo thì mất khi subscriber tắt | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker gõ sai `routingKey: "submission.grade"` | Worker không báo lỗi; máy khách không nhận được điểm | Worker in `Da cham submission 15204 ... Da phat event submission.graded` (09:04:25), không lỗi. Máy khách in `Qua thoi gian cho thong bao SubmissionGraded` | Không binding nào khớp `submission.grade` nên exchange bỏ sự kiện; `mandatory: false` nên không báo lại. Dòng log ghi `submission.graded` là chữ viết cứng, không phải khóa thật. Nên dùng hằng trong Contracts thay vì gõ tay | ![PT3](anh/PT3.png) |
| PT4 | Phát `dup` khi có và không có khối `TryAdd` | Có khối: xử lý 1 lần. Không có: xử lý 2 lần | Có khối: `EVT-0152-7261b6` được `Nhan` một lần, lần hai `Bo qua trung lap`. Không có khối: `EVT-0152-35f3ff` được `Nhan` hai lần lúc 09:02:28 | RabbitMQ chỉ giao tin, không biết tin trùng về nghĩa. Subscriber phải nhớ `EventId` đã xử lý. Với sự kiện thanh toán, xử lý hai lần có thể thành trừ tiền hoặc giao hàng hai lần | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## 4. Ba câu giải thích

**Câu 1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?**

Yêu cầu là nhờ một bên cụ thể làm việc rồi chờ trả lời, ví dụ `POST /api/submissions`. Sự kiện là thông báo một việc đã xảy ra, ví dụ "bài 15201 đã chấm xong": bên phát không biết ai nhận và không chờ.

Nếu worker gọi HTTP thì worker phải biết địa chỉ Notification.Api, và khi dịch vụ đó tắt thì lời gọi lỗi. Ở PT2, Notification.Api tắt mà worker vẫn chấm xong 15202 và 15203, hai sự kiện chờ trong hàng đợi. Muốn thêm dịch vụ thống kê hay gửi SMS chỉ cần thêm hàng đợi và bind, không sửa worker.

Luồng của bài 15201 (ảnh B4):

```
Máy khách --POST--> Submission.Api --> hàng đợi edusubmit.grading.jobs --> Grading.Worker
   ^    ◄--202, 15201 (08:58:39)--                                              |
   |                                                                  submission.graded
   |                                                                            v
   |                                                    exchange edusubmit.submission.events
   |                                                                            v
   +--SignalR nhóm submission:15201 (08:58:41)-- Notification.Api ◄-- hàng đợi notifications
```

**Câu 2. Vì sao mỗi subscriber một hàng đợi riêng? So với Bài 6.**

Exchange chép mỗi sự kiện vào mọi hàng đợi có mẫu khớp, nên mỗi bên có hàng đợi riêng thì mỗi bên nhận một bản sao. Ở B2, phát 5 sự kiện thì `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5, và `EVT-0152-c81b79` có ở cả `order.*` và `#`. Ở PT1, cùng `EVT-0152-60b722` đến cả `order.#` và `#`.

Ở Bài 6, nhiều worker nghe chung một hàng đợi nên chia nhau, mỗi việc chỉ đến một worker. Cách đó hợp với việc cần làm một lần như chấm bài. Nếu Notification và Analytics dùng chung một hàng đợi thì mỗi bên chỉ thấy một phần sự kiện.

**Câu 3. Vì sao worker phát trước, ack sau? Subscriber phải làm gì?**

Nếu ack trước rồi worker sập trước khi phát, job đã bị xóa khỏi hàng đợi và sự kiện không bao giờ được phát, sinh viên mất kết quả. Nếu phát trước rồi sập trước khi ack, RabbitMQ giao lại job, worker chấm và phát lần nữa, nên bên nhận có thể nhận trùng. Trùng thì xử lý được, mất thì không.

Vì RabbitMQ giao "ít nhất một lần", subscriber phải chống trùng: nhớ mã đã xử lý, gặp lại thì bỏ qua nhưng vẫn ack. Ở PT4a, `EVT-0152-7261b6` đến lần hai bị bỏ qua. Ở PT4b, bỏ khối chống trùng thì `EVT-0152-35f3ff` bị xử lý hai lần. Bài này lưu mã trong RAM nên tắt chương trình là mất; hệ thống thật nên lưu vào CSDL hoặc Redis.
