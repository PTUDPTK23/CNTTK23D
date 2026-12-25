# Bài 7 – Event-driven, Pub/Sub với RabbitMQ và SignalR

Sinh viên: **Dương Ngô Hùng** – MSSV **dtc245200279** – lớp CNTT K23D

| Thư mục | Nội dung |
|---|---|
| `PubSubDemo/` | PI 7.2: publisher phát sự kiện lên topic exchange `demo.events`, mỗi subscriber một hàng đợi riêng, chống trùng theo `EventId` |
| `EventDrivenNotificationSystem/` | PI 7.3: EduSubmit – nộp bài, worker chấm và phát `submission.graded`, `Notification.Api` nhận rồi đẩy SignalR tới máy khách |
| `anh/` | Ảnh các bước B1–B6, phá thử PT1–PT4, ảnh chạy đúng CD1, BT1 B7 |

Build cả hai solution: 0 Warning, 0 Error. MSSV đặt trong `StudentInfo.cs` của mỗi solution, nên mã sự kiện có dạng `EVT-0279-…` và mã bài nộp bắt đầu từ `27901`.

## 1. Cách chạy

RabbitMQ (trang quản trị http://localhost:15672, guest / guest):

```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200279 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

PubSubDemo – đứng ở `PubSubDemo/`, mỗi lệnh một cửa sổ:

```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher            # 5 sự kiện; thêm "-- dup", "-- v2" hoặc "-- <routing key>"
```

EduSubmit – đứng ở `EventDrivenNotificationSystem/`, mỗi lệnh một cửa sổ, chạy máy khách sau cùng:

```powershell
dotnet run --project src/Submission.Api            # cổng 5200
dotnet run --project src/Notification.Api          # cổng 5300
dotnet run --project src/Grading.Worker
dotnet run --project src/Analytics.Worker           # BT1, không bắt buộc
dotnet run --project src/Submission.RealtimeClient
```

## 2. Ảnh chạy được

**CD1 – Hệ thống chạy đúng.** Bốn chương trình cùng chạy: nộp bài 27901 lúc 09:49:46, chấm xong và máy khách nhận SignalR lúc 09:49:48, score=8.

![CD1](anh/CD1.png)

**B1 – RabbitMQ mang MSSV.** Container chạy với hostname `rmq-dtc245200279`, trang Overview hiện `rabbit@rmq-dtc245200279`.

![B1](anh/B1.png)

**B2 – PubSubDemo.** Phát 5 sự kiện: `order.*` nhận 3, `user.*` nhận 2, `#` nhận đủ 5. Sự kiện `EVT-0279-7168e9` có mặt ở cả cửa sổ `order.*` và `#`.

![B2](anh/B2.png)

**B3 – Bindings của `demo.events`.** Exchange kiểu topic, durable; ba hàng đợi riêng gắn với `#`, `order.*`, `user.*`.

![B3](anh/B3.png)

**B4 – EduSubmit.** Nộp bài 27901 lúc 09:08:58, SignalR báo điểm lúc 09:09:00, score=8. Worker và `Notification.Api` in cùng mã 27901.

![B4](anh/B4.png)

**B5 – Connections.** Hai kết nối `Grading.Worker-dtc245200279` và `Notification.Api-dtc245200279`.

![B5](anh/B5.png)

**B6 – requests.http.** Phản hồi ca 5: 200, `"status": "Graded"`, bài 27901, `"studentId": "dtc245200279"`.

![B6](anh/B6.png)

**B6b – Ca 4 và ca 5 cạnh nhau** (gửi lại bằng PowerShell). Cùng bài 27901, cùng lúc 10:50:16: `Submission.Api` trả 200 `Processing`, `Notification.Api` trả 200 `Graded`, score 8. Kết quả chấm đi theo sự kiện tới `Notification.Api`, không quay về `Submission.Api`.

![B6b](anh/B6b.png)

## 3. requests.http

Tệp [requests.http](EventDrivenNotificationSystem/requests.http), 9 ca, đã gửi hết bằng REST Client:

| Ca | Nội dung | Mong đợi | Kết quả thật |
|---|---|---|---|
| 1 | `Submission.Api` đang chạy | 200, có MSSV | 200, có MSSV |
| 2 | `Notification.Api` đang chạy | 200, có MSSV | 200, có MSSV |
| 3 | Nộp bài | 202 Processing | 202, bài 27901, Processing |
| 4 | Hỏi trạng thái ở `Submission.Api` | 200 Processing | 200, Processing |
| 5 | Hỏi kết quả ở `Notification.Api` | 200 Graded | 200, Graded, score 8 |
| 6 | Bài chưa có sự kiện | 404 | 404 |
| 7 | Bài nộp không tồn tại | 404 | 404 |
| 8 | JSON hỏng | 400 | 400 |
| 9 | Hub SignalR sẵn sàng | 200, có connectionId | 200, có connectionId |

## 4. Phá thử

Sau PT3 và PT4 mã nguồn đã được sửa lại như ban đầu.

| Ca | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | Bật thêm subscriber `order.#`, phát `order.created.v2` | `order.#` và `#` nhận | `order.#` và `#` nhận `EVT-0279-76162f`; `order.*` không nhận | `order.created.v2` có 3 từ. `*` chỉ thay cho đúng một từ nên `order.*` chỉ khớp key có 2 từ, thừa chữ `v2` là không khớp. `#` thay cho không hoặc nhiều từ nên `order.#` và `#` đều khớp | ![PT1](anh/PT1.png) |
| PT2 | Tắt `Notification.Api`, nộp 2 bài, rồi bật lại | Chờ sẵn, nhận đủ | Worker không báo lỗi; hàng đợi Ready 2, Consumers 0. Bật lại: nhận đủ 27901 và 27902, Ready về 0 | Worker chỉ gửi sự kiện lên exchange, không cần `Notification.Api` đang chạy. Hàng đợi `edusubmit.notifications.submission-graded` là hàng đợi bền, đã bind từ trước nên giữ hộ 2 sự kiện. Khác với lúc phát ở PubSubDemo khi chưa có hàng đợi nào: 5 sự kiện mất hết | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker gõ sai `routingKey: "submission.grade"` | Chưa đoán được | Worker vẫn in "Da phat event", không có lỗi; `Notification.Api` không nhận gì; máy khách in "Qua thoi gian cho thong bao" sau 15 giây | Exchange không tìm thấy hàng đợi nào bind với `submission.grade` nên bỏ sự kiện mà không báo lại cho bên gửi. Vì vậy routing key nên dùng hằng số chung `SubmissionGradedRoutingKey`, không gõ tay | ![PT3](anh/PT3.png) |
| PT4 | Phát `-- dup` khi có, rồi khi bỏ khối `TryAdd` | Có khối: 1 lần. Bỏ khối: 2 lần | Có khối: `EVT-0279-9857e3` xử lý 1 lần, lần sau "Bo qua trung lap". Bỏ khối: `EVT-0279-61f8ce` xử lý 2 lần | Hai tin có cùng `EventId`. `TryAdd` lần hai trả về false nên bỏ qua, nhưng vẫn ack để RabbitMQ không giao lại. Bỏ khối này thì sự kiện "đã thanh toán" bị xử lý hai lần, hệ thống thật có thể trừ tiền hoặc giao hàng hai lần | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## 5. Giải thích (3 câu)

### Câu 1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?

Luồng thật của bài nộp **27901** (ảnh B4):

```text
Máy khách ──(1) POST, nhận 202 lúc 09:08:58──> Submission.Api
Submission.Api ──(2) job──> hàng đợi edusubmit.grading.jobs ──> Grading.Worker (chấm 2 giây, score=8)
Grading.Worker ──(3) sự kiện submission.graded──> exchange edusubmit.submission.events
exchange ──(4)──> hàng đợi edusubmit.notifications.submission-graded ──> Notification.Api
Notification.Api ──(5) SignalR, nhóm submission:27901, lúc 09:09:00──> Máy khách
```

**Yêu cầu** là nhờ một bên cụ thể làm việc rồi chờ trả lời, ví dụ máy khách gọi `POST /api/submissions`. **Sự kiện** là báo một việc đã xảy ra, ví dụ `submission.graded` nghĩa là bài đã chấm xong; bên phát không biết ai nhận và không chờ ai.

Nếu `Grading.Worker` gọi `Notification.Api` bằng HTTP thì khi `Notification.Api` tắt, worker sẽ gặp lỗi và phải tự lo gửi lại. Ở PT2, `Notification.Api` tắt mà worker vẫn chấm xong 27901 và 27902, bật lại thì `Notification.Api` nhận đủ. Dùng sự kiện còn có lợi khi thêm dịch vụ mới: dịch vụ đó tự tạo hàng đợi và bind vào exchange, không phải sửa worker.

### Câu 2. Vì sao mỗi subscriber một hàng đợi riêng? So với Bài 6.

Số liệu: ở B2, `EVT-0279-7168e9` đến cả hàng đợi `demo.subscriber.order.star` và `demo.subscriber.hash`. Ở PT1, `EVT-0279-76162f` đến cả `demo.subscriber.order.hash` và `demo.subscriber.hash`.

Exchange chép sự kiện vào **từng hàng đợi** khớp mẫu, còn trong một hàng đợi thì mỗi tin chỉ giao cho **một** bên nhận. Vì mỗi subscriber có hàng đợi riêng nên ai cũng có bản sao của mình: ở B2 phát 5 sự kiện thì `order.*` nhận 3, `user.*` nhận 2, `#` nhận đủ 5.

Ở Bài 6 các bên dùng chung một hàng đợi nên chia nhau tin. Khi em cho `Notification.Worker` nghe chung với `Grading.Worker`, nó lấy mất 3 trong 4 bài và 3 bài đó không được chấm. Dùng chung hàng đợi hợp với nhiều worker làm cùng một việc; còn các dịch vụ làm việc khác nhau thì mỗi dịch vụ cần một hàng đợi.

### Câu 3. Vì sao worker phát trước, ack sau? Subscriber phải làm gì?

Số liệu: ở PT4, cùng một `EventId` được giao 2 lần. Có khối `TryAdd` thì `EVT-0279-9857e3` xử lý 1 lần; bỏ khối thì `EVT-0279-61f8ce` xử lý 2 lần.

Trong `Grading.Worker`, lệnh phát sự kiện đứng trước lệnh ack. Nếu ack trước rồi worker sập, RabbitMQ đã xóa job mà sự kiện chưa được phát, sinh viên không bao giờ nhận được điểm. Nếu phát trước rồi sập khi chưa ack, RabbitMQ giao lại job, bài được chấm lại và sự kiện có thể phát hai lần. Trùng thì còn xử lý được, mất thì không, nên chọn phát trước.

RabbitMQ giao "ít nhất một lần" nên subscriber phải chịu được tin trùng: nhớ `EventId` đã xử lý, gặp lại thì bỏ qua và vẫn ack. Trong bài, tin trùng được tạo bằng chế độ `dup`; em chưa thử làm worker sập giữa lúc phát và lúc ack.

## 6. BT1 – Analytics.Worker (cộng điểm)

Dịch vụ thứ ba đếm số bài đã nhận và số bài đã chấm.

- `Submission.Api`: sau khi đẩy job thì phát thêm sự kiện `submission.received` lên exchange `edusubmit.submission.events`.
- `Analytics.Worker`: hàng đợi bền riêng `edusubmit.analytics.submission-events`, bind hai routing key `submission.received` và `submission.graded`.
- `Grading.Worker` và `Notification.Api`: **không sửa dòng nào**. Hàng đợi riêng nên `Notification.Api` vẫn nhận đủ sự kiện của mình.

Kết quả (ảnh B7): nộp 27901 và 27902, `Analytics.Worker` in đủ hai loại sự kiện cho từng bài, cuối cùng "da nhan 2 bai, da cham 2 bai"; máy khách vẫn nhận điểm qua SignalR sau 2 giây.

Số đếm dựa trên mã bài đã gặp, không cộng dồn, nên tin bị giao trùng không làm sai kết quả. Đã thử gửi lại sự kiện `submission.graded` của bài 27901: số bài đã chấm vẫn là 2. Hạn chế: số đếm chỉ lưu trong bộ nhớ, tắt `Analytics.Worker` thì đếm lại từ 0.

![B7](anh/B7.png)
