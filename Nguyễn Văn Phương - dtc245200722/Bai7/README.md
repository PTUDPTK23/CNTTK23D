# Bài 7 – Event-driven và pub/sub với RabbitMQ

Sinh viên: Nguyễn Văn Phương – dtc245200722

MSSV nằm trong `StudentInfo.cs` của cả hai solution, nên hiện ở mọi dòng log `[dtc245200722]`, mã sự kiện `EVT-0722-…`, mã bài nộp `722xx`, tên kết nối `…-dtc245200722` và tên máy RabbitMQ `rabbit@rmq-dtc245200722`.

```
Bai7/
├─ PubSubDemo/                       một bên phát, nhiều bên nhận
│  └─ src/
│     ├─ EventContracts/             tên exchange, routing key, DemoEvent, StudentInfo
│     ├─ EventPublisher/             BÊN PHÁT: all | dup | v2 | <routing key> [số lượng]
│     └─ EventSubscriber/            BÊN NHẬN: đối số là mẫu đăng ký (order.*, user.*, #)
├─ EventDrivenNotificationSystem/    EduSubmit 7.3
│  ├─ requests.http                  9 ca, ca nào cũng có dòng "# Mong đợi: ..."
│  └─ src/
│     ├─ EduSubmit.Contracts/        tên kênh, job, sự kiện, DTO, StudentInfo
│     ├─ Submission.Api/             :5200, nhận bài, đẩy job, trả 202
│     ├─ Grading.Worker/             chấm bài, phát submission.graded
│     ├─ Notification.Api/           :5300, nghe sự kiện, đẩy SignalR
│     ├─ Submission.RealtimeClient/  nộp bài qua REST, chờ điểm qua SignalR
│     └─ Analytics.Worker/           BT1: đếm bài đã nhận / đã chấm
└─ anh/
```

Môi trường: .NET SDK 10.0.405, Docker Desktop, RabbitMQ 3.13.7, `RabbitMQ.Client 7.2.2`, `Microsoft.AspNetCore.SignalR.Client 10.0.15`.

## Cách chạy

```powershell
# RabbitMQ mang MSSV, trang quản trị http://localhost:15672 (guest / guest)
docker run -d --name edusubmit-rabbitmq --hostname rmq-dtc245200722 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# PubSubDemo: mỗi lệnh một cửa sổ, subscriber bật trước
cd PubSubDemo
dotnet build
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher

# EduSubmit 7.3: mỗi lệnh một cửa sổ, máy khách chạy cuối
cd EventDrivenNotificationSystem
dotnet build
dotnet run --project src/Submission.Api
dotnet run --project src/Notification.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Analytics.Worker            # BT1, không bắt buộc
dotnet run --project src/Submission.RealtimeClient
```

## Ảnh từng bước

| Ảnh | Bước | Kết quả thấy trong ảnh |
|---|---|---|
| ![B1](anh/B1.png) | B1 – RabbitMQ mang MSSV | Lệnh `docker run … --hostname rmq-dtc245200722`; trang Overview có `rabbit@rmq-dtc245200722`; lúc đầu chỉ có các exchange mặc định |
| ![B2](anh/B2.png) | B2 – PubSubDemo | Publisher phát 5 sự kiện. `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. `EVT-0722-2e7380` có ở cả cửa sổ `order.*` và `#` |
| ![B3](anh/B3.png) | B3 – Bindings | Exchange `demo.events` có 3 binding: `#`, `order.*`, `user.*`, mỗi binding một hàng đợi riêng |
| ![B4](anh/B4.png) | B4 – EduSubmit 7.3 | Máy khách nộp bài **72201** lúc 08:34:22, nhận `SignalR: submission 72201 da cham xong, score=8` lúc 08:34:24. Worker và Notification.Api in cùng mã 72201 |
| ![B5](anh/B5.png) | B5 – Connections | `Notification.Api-dtc245200722` và `Grading.Worker-dtc245200722` đang nối. Submission.Api chỉ mở kết nối ngắn mỗi lần gửi nên không thấy ở đây |
| ![B6](anh/B6.png) | B6 – requests.http, ca 5 | `GET :5300/api/submissions/72201/notifications` trả 200, `"status": "Graded"`, `"studentId": "dtc245200722"` |
| ![B6b](anh/B6b.png) | B6 – requests.http, ca 4 | Cùng bài 72201 nhưng hỏi Submission.Api thì vẫn `Processing` |
| ![B7](anh/B7.png) | B7 – BT1 Analytics.Worker | Nhận đủ `submission.received` và `submission.graded` của bài 72208, đếm 1 bài nhận, 1 bài chấm |
| ![CD1](anh/CD1.png) | CD1 – chạy đúng | Bài 72202 được chấm và báo về máy khách sau 2 giây; hai hàng đợi bền (D) đều Ready 0, mỗi hàng đợi 1 consumer |

## Phá thử

| # | Thao tác | Dự đoán | Kết quả thật | Giải thích | Ảnh |
|---|---|---|---|---|---|
| PT1 | PubSubDemo: chạy `order.*`, `order.#`, `#` rồi phát `order.created.v2` | Cả ba cùng nhận, vì khóa đều bắt đầu bằng `order` | `order.*` **không** nhận. `order.#` và `#` nhận `EVT-0722-946453` | `order.created.v2` có 3 từ. `*` thay đúng **một** từ nên `order.*` chỉ khớp khóa 2 từ. `#` thay không hoặc nhiều từ nên khớp cả `created.v2` | ![PT1](anh/PT1.png) |
| PT2 | Tắt Notification.Api, nộp 2 bài, rồi bật lại | Worker báo lỗi hoặc sự kiện mất, vì không có ai nhận | **PT2a:** số tiến trình Notification.Api là 0; worker vẫn chấm và phát 72205, 72206, không lỗi; hàng đợi `edusubmit.notifications.submission-graded` Ready **2**, Consumers **0**. **PT2b:** bật lại thì nhận đủ 72205, 72206, Ready về 0 | Hàng đợi khai báo `durable: true`, `autoDelete: false` nên vẫn còn và vẫn được bind khi dịch vụ tắt; exchange cứ chép sự kiện vào đó. Khác PubSubDemo: phát khi chưa có hàng đợi nào thì tin mất hẳn, vì exchange không giữ tin | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Sửa tạm worker: `routingKey: "submission.grade"` (thiếu chữ d), chạy máy khách | Worker báo lỗi khi gửi sai khóa | Worker vẫn in `Da phat event submission.graded`, **không lỗi**. Notification.Api không có dòng `Nhan event`. Máy khách chờ bài 72201 hết 15 giây rồi in `Qua thoi gian cho thong bao SubmissionGraded` | Không binding nào khớp `submission.grade` nên exchange bỏ tin; `mandatory: false` nên cũng không báo lại. Dòng log của worker là chuỗi viết sẵn, không phải khóa thật đã dùng, nên còn gây hiểu nhầm. Cách phòng: dùng hằng `MessagingNames.SubmissionGradedRoutingKey`, không gõ tay. Đã sửa lại sau khi chụp | ![PT3](anh/PT3.png) |
| PT4 | PubSubDemo: phát `dup` khi có khối `TryAdd`, rồi khi đã comment khối đó | Có khối thì xử lý 1 lần, bỏ khối thì xử lý 2 lần | **PT4a:** `EVT-0722-5ff344` được `Nhan` 1 lần, lần sau `Bo qua trung lap`. **PT4b:** `EVT-0722-df9ff3` được `Nhan` **2 lần** | RabbitMQ không biết hai tin mang cùng `EventId`, nó giao cả hai. Bên nhận phải tự nhớ mã đã xử lý. Với sự kiện `order.paid`, xử lý hai lần có thể là ghi nhận thanh toán hoặc giao hàng hai lần. Đã bỏ comment sau khi chụp | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

## Giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?

- **Yêu cầu** là nhờ một bên cụ thể làm việc gì đó: "hãy chấm bài 72201" (`GradingJobMessage`). Bên gửi biết gửi cho ai và cần việc đó được làm.
- **Sự kiện** là thông báo một chuyện đã xảy ra: "bài 72201 đã chấm xong, được 8 điểm" (`SubmissionGradedEvent`). Bên phát không biết ai nhận, cũng không chờ trả lời.

Nếu worker gọi HTTP sang Notification.Api thì:
- worker phải biết địa chỉ `:5300`, và mỗi lần thêm bên nhận lại phải sửa worker;
- Notification.Api tắt thì worker lỗi hoặc mất kết quả.

Dùng sự kiện thì tránh được cả hai. Ở PT2, Notification.Api tắt mà worker vẫn chấm xong 72205 và 72206. Ở BT1, thêm Analytics.Worker mà không sửa dòng nào trong worker.

Luồng thật của bài 72201 (ảnh B4):

```
Máy khách ──① POST :5200 (08:34:22)──▶ Submission.Api ──② job──▶ [edusubmit.grading.jobs]
          ◀── 202, submissionId 72201 ──┘                                   │ ③
                                                                            ▼
                                                                     Grading.Worker
                                                                 chấm 2 giây, score=8
                                                                            │ ④ submission.graded
                                                                            ▼
                                                        (exchange edusubmit.submission.events)
                                                                            │ ⑤ chép theo binding
                                                                            ▼
                                                 [edusubmit.notifications.submission-graded]
                                                                            │ ⑥
                                                                            ▼
Máy khách ◀──⑦ SignalR nhóm submission:72201 (08:34:24)────────── Notification.Api :5300
```

Hệ quả: hỏi Submission.Api thì bài 72201 vẫn `Processing` (ảnh B6b), vì điểm đi theo sự kiện tới Notification.Api chứ không quay về API. Muốn API cập nhật thì API cũng phải tự đăng ký nghe `submission.graded`, worker vẫn không phải sửa.

### 2. Vì sao mỗi subscriber một hàng đợi riêng?

- Exchange **chép** tin vào mọi hàng đợi có mẫu khớp. Mỗi subscriber có hàng đợi riêng thì mỗi bên được một bản sao. Ở B2, `EVT-0722-2e7380` (order.created) xuất hiện ở cả `order.*` và `#`; phát 5 sự kiện nhưng tổng số lần nhận là 3 + 2 + 5 = 10.
- Ở Bài 6, nhiều worker **chung một** hàng đợi nên chia nhau: 10 bài, 3 worker, mỗi bài đúng một worker chấm. Như vậy hợp với chia việc, nhưng không hợp với thông báo: nếu Analytics dùng chung hàng đợi với Notification.Api thì mỗi sự kiện chỉ một bên nhận được, bên kia mất.
- Hàng đợi riêng còn cho mỗi bên chọn mẫu riêng. Ở PT1, cùng một tin `order.created.v2` mà `order.#` và `#` nhận, còn `order.*` thì không.

| | Bài 6 | Bài 7 |
|---|---|---|
| Bên gửi biết | tên hàng đợi | tên exchange và routing key |
| Nhiều bên nhận | chung hàng đợi, chia việc | mỗi bên một hàng đợi, nhận bản sao |
| Thêm một loại bên nhận | tranh mất tin của nhau | thêm một binding, không ảnh hưởng ai |

### 3. Vì sao worker phát trước, ack sau? Subscriber phải làm gì?

Xét trường hợp worker sập ở giữa hai bước:

| Thứ tự | Sập ở giữa thì sao | Hậu quả |
|---|---|---|
| Phát → ack (đang dùng) | Job chưa ack nên quay lại hàng đợi, được chấm lại và phát lại | Có thể **trùng** sự kiện |
| Ack → phát | RabbitMQ đã xóa job, sự kiện chưa phát | **Mất** kết quả, không ai biết bài đã chấm |

Trùng thì chữa được, mất thì không, nên chọn phát trước.

Đổi lại, RabbitMQ giao tin **ít nhất một lần**, nên subscriber phải tự chống trùng: nhớ `EventId` đã xử lý, gặp lại thì bỏ qua nhưng **vẫn ack** để RabbitMQ xóa tin. PT4 cho thấy khác biệt: có `TryAdd` thì `EVT-0722-5ff344` chỉ xử lý một lần, bỏ `TryAdd` thì `EVT-0722-df9ff3` bị xử lý hai lần.

Hạn chế của bản này: kho mã đã xử lý nằm trong RAM, tắt chương trình là quên. Hệ thống thật nên lưu vào cơ sở dữ liệu hoặc Redis.

## BT1 – Analytics.Worker

- `Submission.Api` phát thêm sự kiện `submission.received` lên cùng exchange `edusubmit.submission.events`, ngay sau khi đẩy job.
- `Analytics.Worker` có hàng đợi bền riêng `edusubmit.analytics.submission-events`, bind **hai lần** (`submission.received` và `submission.graded`), đếm theo routing key.
- **Không sửa dòng nào** ở `Grading.Worker` và `Notification.Api`: ảnh B7 có danh sách tệp thay đổi của commit BT1.
- Kết quả: bài 72208 cho `da nhan 1 bai, da cham 0 bai`, 2 giây sau là `da nhan 1 bai, da cham 1 bai`. Notification.Api vẫn nhận sự kiện như thường và máy khách vẫn có điểm.
- Số đếm nằm trong RAM nên bật lại là đếm từ 0.

## requests.http

| Ca | Yêu cầu | Kết quả thật |
|---|---|---|
| 1 | `GET :5200/` | 200, có MSSV |
| 2 | `GET :5300/` | 200, `"student":"dtc245200722"` |
| 3 | `POST :5200/api/submissions` | 202, `submissionId` 72201, `Processing` |
| 4 | `GET :5200/api/submissions/72201` | 200 `Processing` |
| 5 | `GET :5300/api/submissions/72201/notifications` | 200 `Graded`, score 8 |
| 6 | `GET :5300/api/submissions/99999/notifications` | 404 |
| 7 | `GET :5200/api/submissions/99999` | 404 |
| 8 | `POST` với JSON hỏng | 400 |
| 9 | `POST :5300/hubs/submissions/negotiate` | 200, có `connectionId` |
