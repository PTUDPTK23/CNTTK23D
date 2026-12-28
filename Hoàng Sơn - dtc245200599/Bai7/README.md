# Bài 7 – Event-driven Pub/Sub

**Sinh viên:** Hoàng Sơn  
**MSSV:** `dtc245200599`  
**Tài liệu làm theo:** `Bai7_Hướng_dẫn_SV.pdf`; dùng `Bai7_Event-driven-PubSub_Bai-giang.pdf` để đối chiếu khái niệm và mã nguồn.

## Cấu trúc bài

```text
Bai7/
├── PubSubDemo/                         # Phần 2 – Topic Pub/Sub
├── EventDrivenNotificationSystem/     # Phần 3 – EduSubmit 7.3
├── anh/                               # Ảnh minh chứng B1–B7 và PT1–PT4
└── README.md
```

## Bước 0 – Kiểm tra máy và bật RabbitMQ (hướng dẫn mục 1.3)

Ảnh minh chứng của bước chuẩn bị được đánh mã `B1`; Phần 2, Bước 1 dùng mã `P2-B1` để không trùng tên.

- [x] .NET 10, Docker và REST Client đã được kiểm tra.
- [x] RabbitMQ chạy với hostname `rmq-dtc245200599`; trang quản trị xác nhận đúng node và exchange mặc định.
- [x] Đã lưu hai ảnh minh chứng: PowerShell và RabbitMQ Overview.

Trang quản trị: [RabbitMQ Management](http://localhost:15672/) — tài khoản mặc định `guest` / `guest`.

![RabbitMQ Overview với hostname MSSV](anh/B1-overview.png)

![PowerShell khởi động RabbitMQ](anh/B1-powershell.png)

## Phần 2 – PubSubDemo

Thư mục dự án: [`PubSubDemo/`](PubSubDemo/)

### P1 – Tạo solution và ba project

Tạo `EventContracts`, `EventPublisher`, `EventSubscriber`; thêm project reference và gói `RabbitMQ.Client` theo hướng dẫn. Build solution.

Minh chứng: [Bước 1 – Tạo solution và ba project.png](<anh/Bước 1 – Tạo solution và ba project.png>) — solution có đủ ba project; build thành công với 0 warning, 0 error.

![Phần 2, Bước 1: solution có ba project và build thành công](<anh/Bước 1 – Tạo solution và ba project.png>)

### P2 – Hợp đồng sự kiện và MSSV

Khai báo `StudentInfo` với MSSV `dtc245200599`, exchange `demo.events`, năm routing key và record `DemoEvent`. Chạy Publisher kiểm tra log có MSSV, số routing key bằng 5 và EventId bắt đầu `EVT-0599-`.

Minh chứng: [Bước 2 – Hợp đồng chung.png](<anh/Bước 2 – Hợp đồng chung.png>) — PowerShell hiện đủ ba dòng kết quả kiểm tra hợp đồng.

![Phần 2, Bước 2: kiểm tra MSSV, exchange, routing key và EventId](<anh/Bước 2 – Hợp đồng chung.png>)

### P3 – Publisher kết nối và khai báo topic exchange

Publisher kết nối RabbitMQ và khai báo durable topic exchange `demo.events`; kiểm tra exchange trên trang quản trị.

Minh chứng: [Bước 3 – Publisher khai báo topic exchange.png](<anh/Bước 3 – Publisher khai báo topic exchange.png>) cho kết quả Publisher; [Bước 3 – RabbitMQ nhận kết nối Publisher.png](<anh/Bước 3 – RabbitMQ nhận kết nối Publisher.png>) cho log RabbitMQ nhận kết nối.

![Phần 2, Bước 3: Publisher khai báo exchange demo.events](<anh/Bước 3 – Publisher khai báo topic exchange.png>)

![Phần 2, Bước 3: RabbitMQ nhận kết nối từ EventPublisher](<anh/Bước 3 – RabbitMQ nhận kết nối Publisher.png>)

### P4 – Publisher phát 5 sự kiện

Publisher phát 5 sự kiện với EventId mang 4 số cuối MSSV, routing key và phiên bản. PowerShell hiển thị 5 dòng phát.

![Phần 2, Bước 4](<anh/Bước 4 – Publisher phát 5 sự kiện.png>)

### P5 – Subscriber tạo hàng đợi và bind theo mẫu

Subscriber khai báo queue riêng và bind order.*. Chế độ --bind-only giữ kết nối để kiểm tra queue trước khi nhận tin.

![Phần 2, Bước 5](<anh/Bước 5 – Subscriber tạo hàng đợi và bind.png>)

### P6 – Subscriber nhận tin và ACK

Subscriber nhận ba sự kiện order.created, order.paid, order.shipped phù hợp order.* và ACK sau khi xử lý.

![Phần 2, Bước 6](<anh/Bước 6 – Subscriber nhận tin và ACK.png>)

### P7 – Chống xử lý trùng và các chế độ phát

Phát hai lần cùng EventId bằng --dup. Subscriber xử lý một lần, bỏ qua bản trùng và ACK. Publisher cũng hỗ trợ v2 và routing key tùy chọn.

![Phần 2, Bước 7](<anh/Bước 7 – Chống xử lý trùng.png>)

## Phần 3 – EduSubmit 7.3

Thư mục dự án: [`EventDrivenNotificationSystem/`](EventDrivenNotificationSystem/)

### E1 – Tạo solution và năm project

Tạo `EventDrivenNotificationSystem.slnx` cùng năm project: `EduSubmit.Contracts`, `Submission.Api`, `Grading.Worker`, `Notification.Api` và `Submission.RealtimeClient`.

### E2 – Hợp đồng chung

Khai báo MSSV, request/response, grading job, sự kiện `SubmissionGradedEvent` và tên queue, exchange, routing key trong `EduSubmit.Contracts`.

### E3 – `Submission.Api`: nhận bài, đẩy job, trả 202

API tạo submission ở trạng thái `Processing`, publish job vào queue chấm bài bền vững và trả `202 Accepted` kèm mã bài nộp cùng `statusUrl`.

### E4 – `Grading.Worker`: nhận job và chấm (chưa phát sự kiện)

Worker đọc job từ `edusubmit.grading.jobs`, chấm trong 2 giây rồi ACK; ở bước này **chưa phát sự kiện**. Kết quả thử: submission `59903` được chấm 6 điểm; queue về Ready 0, Unacked 0. Ảnh minh chứng: [Bước 4 – Grading.Worker nhận job và chấm (chưa phát sự kiện).png](<anh/Bước 4 – Grading.Worker nhận job và chấm (chưa phát sự kiện).png>).

![Bước 4 – Grading.Worker nhận job và chấm, chưa phát sự kiện](<anh/Bước 4 – Grading.Worker nhận job và chấm (chưa phát sự kiện).png>)

### E5 – Worker phát sự kiện `submission.graded`

Sau khi chấm xong, worker publish `SubmissionGradedEvent` lên topic exchange bền `edusubmit.submission.events` với routing key `submission.graded`, rồi mới ACK job. Kết quả chạy thật: submission `59909` được chấm 8 điểm và worker báo đã phát sự kiện `submission.graded`; RabbitMQ xác nhận queue `edusubmit.grading.jobs` đã về Ready 0, Unacked 0 sau khi xử lý. Ảnh minh chứng: [Bước 5 – Grading.Worker phát submission.graded.png](<anh/Bước 5 – Grading.Worker phát submission.graded.png>).

![Bước 5 – Grading.Worker chấm bài và phát submission.graded](<anh/Bước 5 – Grading.Worker phát submission.graded.png>)

### E6 – `Notification.Api` nhận sự kiện

`Notification.Api` chạy `BackgroundService` để khai báo queue bền `edusubmit.notifications.submission-graded`, bind routing key `submission.graded`, lưu event vào `NotificationStore`, rồi ACK. GET `/api/submissions/{id}/notifications` trả `404` khi chưa có event và `200` kèm điểm sau khi nhận được. Test thật: submission `59910`, score `8`; GET trả `Graded`, queue notification Ready 0 / Unacked 0. Ảnh cần lưu tại `anh/Bước 6 – Notification.Api nhận sự kiện submission.graded.png`.

![Bước 6 – Notification.Api nhận và lưu submission.graded](<anh/Bước 6 – Notification.Api nhận sự kiện submission.graded.png>)

### E7 – SignalR hub và nhóm theo submission

Notification.Api có hub `/hubs/submissions`; client gọi `WatchSubmission(submissionId)` để vào nhóm `submission:<id>`. Khi nhận `submission.graded`, BackgroundService lưu kết quả rồi gửi SignalR `SubmissionGraded` tới đúng nhóm. Test thật: negotiate trả HTTP 200 với `connectionId` và WebSockets/ServerSentEvents/LongPolling; submission `59913` được chấm 10 điểm và Notification.Api ghi log gửi thông báo tới nhóm `submission:59913`. Ảnh minh chứng: [Bước 7 – Notification.Api gửi SignalR theo submission.png](<anh/Bước 7 – Notification.Api gửi SignalR theo submission.png>).

![Bước 7 – Notification.Api gửi SignalR theo submission](<anh/Bước 7 – Notification.Api gửi SignalR theo submission.png>)

### E8 – Kiểm tra end-to-end

`Submission.RealtimeClient` kết nối hub của Notification.Api, đăng ký xử lý `SubmissionGraded`, nộp bài qua REST, gọi `WatchSubmission` để vào nhóm bài vừa nộp và chờ tối đa 15 giây. Khi nhận đúng mã bài, máy khách in điểm và kết thúc.

Build cả solution thành công với 0 lỗi, 0 cảnh báo. Chạy thật submission `59914` từ trạng thái `Processing` đến dòng `SignalR: submission 59914 da cham xong, score=8` sau khoảng 2 giây. RabbitMQ ghi nhận kết nối `Grading.Worker-dtc245200599` và `Notification.Api-dtc245200599`.

Ảnh máy khách đã chạy cho thấy kết nối SignalR, mã bài `59915`, trạng thái `Processing` và điểm 8 sau khi chấm.

![Bước 8 – Máy khách nhận SignalR](<anh/Bước 8 – Máy khách nhận SignalR.png>)

Ảnh B4 dưới đây ghép từ bốn ảnh PowerShell của cùng lượt chạy. Submission 59901 được chấm 8 điểm và máy khách nhận SignalR. Ảnh Connections và Queues của RabbitMQ được bổ sung ở mục CD1, CD2.

![B4 – Bốn cửa sổ PowerShell](anh/B4.png)

### E9 – Kiểm thử bằng `requests.http`

Tệp [requests.http](EventDrivenNotificationSystem/requests.http) có tám ca. Chạy ca 3 trước ca 4 và 5 để REST Client lấy mã từ phản hồi `submit`. Chờ khoảng 3 giây trước khi gửi ca 5.

Ảnh phản hồi ca 5 trong lần kiểm tra tiếp theo (HTTP 200, Graded).

![Bước 9 – B6 – phản hồi ca 5](anh/Bước%209%20–%20B6%20–%20requests.http%20ca%205%20Graded.png)

Kết quả chạy thật với MSSV `dtc245200599` và submission `59901`.

| Ca | HTTP | Kết quả |
|---|---|---|
| 1 | 200 | Submission.Api chạy |
| 2 | 200 | Notification.Api trả MSSV |
| 3 | 202 | Processing, có statusUrl |
| 4 | 200 | Processing |
| 5 | 200 | Graded, score 8 |
| 6 | 404 | Chưa có thông báo |
| 7 | 404 | Mã bài không tồn tại |
| 8 | 400 | JSON không hợp lệ |


## Chạy được CD1 và CD2

CD1 ghép từ bốn ảnh PowerShell của Submission.Api, Notification.Api, Grading.Worker và máy khách SignalR. Máy khách nhận kết quả chấm 8 điểm.

![CD1 – Bốn cửa sổ PowerShell](anh/CD1.png)

CD2 chụp trang Queues của RabbitMQ khi Notification.Api tạm dừng. Hàng đợi thông báo có Ready 2, Unacked 0. Ảnh Connections cho thấy kết nối của Notification.Api và Grading.Worker mang MSSV.

![CD2 – RabbitMQ Queues](anh/CD2.png)

![RabbitMQ Connections](anh/CD2-connections.png)

## Phá thử PT1–PT4

Các ảnh dưới đây là bản ghi đầu ra chạy thật được trình bày thành PNG. Chúng chưa phải ảnh chụp cửa sổ PowerShell hoặc trang RabbitMQ. Có thể dùng chúng để đối chiếu khi chụp màn hình theo hướng dẫn.

| Ca | Dự đoán | Kết quả chạy | Giải thích | Ảnh |
|---|---|---|---|---|
| PT1 | `order.#` nhận `order.created.v2`, `order.*` không nhận | Publisher phát một sự kiện, chỉ subscriber `order.#` in Nhan | `*` khớp đúng một từ, `#` khớp từ không đến nhiều từ. Khóa có thêm `v2` | [PT1](anh/PT1.png) |
| PT2 | Worker vẫn chấm khi Notification.Api tắt, sự kiện chờ trong queue | Hai bài 59901 và 59902 được chấm 8 điểm. Queue Ready 2, Unacked 0, Consumers 0. Bật lại API, GET hai thông báo trả 200 | Queue bền đã bind với exchange giữ sự kiện đến khi consumer nhận. Worker không gọi trực tiếp API | [PT2a](anh/PT2a.png) và [PT2b](anh/PT2b.png) |
| PT3 | Khóa `submission.grade` khiến máy khách hết thời gian chờ | Worker chấm bài 59903, máy khách báo quá thời gian chờ sau 15 giây | Topic exchange không định tuyến khóa sai tới queue bind `submission.graded`. Publish không bắt buộc nên worker không báo lỗi | [PT3](anh/PT3.png) |
| PT4 | Bật chống trùng chỉ xử lý một lần, tắt sẽ xử lý hai lần | Cùng EventId được bỏ qua lần thứ hai khi bật. Khi tắt, subscriber in Nhan hai lần | Lặp sự kiện thanh toán có thể gây trừ tiền hai lần. Cần lưu khóa chống trùng bền vững trong hệ thống thật | [PT4a](anh/PT4a.png) và [PT4b](anh/PT4b.png) |

PT3 chạy worker từ bản sao tạm với khóa sai, mã nguồn chính giữ khóa đúng. PT4 tắt chống trùng bằng biến môi trường `DEMO_DISABLE_DEDUPE=1` chỉ cho tiến trình thử. Khi chạy bình thường biến này không được đặt.

### Minh chứng phá thử

![PT1](anh/PT1.png)
![PT2a](anh/PT2a.png)
![PT2b](anh/PT2b.png)
![PT3](anh/PT3.png)
![PT4a](anh/PT4a.png)
![PT4b](anh/PT4b.png)

## Bài tập

### BT1 – Analytics.Worker

Đã thêm dịch vụ `Analytics.Worker` vào solution. Submission.Api phát `submission.received` sau khi gửi job. Worker thống kê dùng queue bền riêng, bind hai khóa `submission.received` và `submission.graded`, tăng bộ đếm theo routing key rồi ACK. Grading.Worker và Notification.Api giữ nguyên.

Chạy RabbitMQ, sau đó chạy `dotnet run --project src/Analytics.Worker`, `dotnet run --project src/Grading.Worker` và `dotnet run --project src/Submission.Api` trong thư mục EventDrivenNotificationSystem. Gửi một bài bằng ca 3 trong requests.http.

Kiểm tra thật với MSSV dtc245200599, submission 59901. Worker nhận cả hai sự kiện, thống kê từ 1 bài nhận, 0 bài chấm thành 1 bài nhận, 1 bài chấm. Build thành công với 0 lỗi và 0 cảnh báo.

Ảnh B7 chụp cửa sổ PowerShell của Analytics.Worker, hiển thị MSSV, hai sự kiện và bộ đếm sau khi chấm.

![B7 – Kết quả Analytics.Worker](anh/B7.png)
### BT3 – Ghi nhật ký thông báo

Ghi mỗi sự kiện thông báo vào `notifications.jsonl`; giải thích cách xử lý khi ghi file lỗi và vì sao chọn NACK không requeue.

### Câu hỏi giải thích

#### 1. Sự kiện khác yêu cầu thế nào? Vì sao Grading.Worker không gọi Notification.Api bằng HTTP?

Yêu cầu giao cho bên nhận một việc cần làm. Sự kiện báo một việc đã xảy ra. Với bài 59901, luồng chạy là Submission.Api gửi job vào `edusubmit.grading.jobs`, Grading.Worker chấm và phát `submission.graded` lên `edusubmit.submission.events`, Notification.Api nhận rồi gửi SignalR tới nhóm `submission:59901`. Máy khách nhận điểm 8 sau khoảng 2 giây. Worker không cần biết địa chỉ HTTP của Notification.Api nên hai dịch vụ có thể thay đổi độc lập.

#### 2. Vì sao mỗi subscriber có một hàng đợi riêng?

Nhiều worker cùng đọc một queue theo mô hình competing consumers sẽ chia nhau các job. Một job được một worker xử lý trong một lần giao. Pub/sub cần mỗi bên quan tâm nhận một bản sao, nên mỗi subscriber bind queue riêng vào exchange. Trong [PT1](anh/PT1.png), khóa `order.created.v2` khớp `order.#` nhưng không khớp `order.*`. Hai mẫu được bind vào hai queue riêng nên chỉ bên khớp nhận tin.

#### 3. Vì sao worker phát trước rồi ACK? Subscriber làm gì khi nhận trùng?

Nếu ACK job trước rồi worker dừng trước khi phát, kết quả có thể mất. Phát trước rồi ACK giúp job được giao lại nếu worker dừng trước ACK, nhưng cũng có thể tạo sự kiện trùng. Trong [PT4a](anh/PT4a.png), cùng EventId được bỏ qua lần hai và vẫn ACK. Trong [PT4b](anh/PT4b.png), tắt chống trùng khiến cùng EventId được xử lý hai lần. Subscriber cần lưu dấu EventId đã xử lý và xử lý nghiệp vụ theo cách idempotent.

### Trả lời ba câu hỏi đầu giờ

- **Sinh viên thấy điểm ngay?** Bài 59901 đi từ Grading.Worker qua `submission.graded`, Notification.Api và SignalR tới máy khách. Điểm nhận được là 8, thời gian xử lý khoảng 2 giây trong lượt thử.
- **Thêm ba dịch vụ phải sửa worker mấy chỗ?** Với mỗi dịch vụ đăng ký queue riêng vào exchange hiện có, Grading.Worker không cần sửa. BT1 thêm Analytics.Worker nhận sự kiện mà giữ nguyên Grading.Worker.
- **Notification.Api tắt 10 phút thì sao?** Nếu queue bền đã được bind và sự kiện được lưu bền, tin tiếp tục chờ trong queue. [PT2](anh/PT2a.png) ghi nhận Ready 2, Consumers 0 khi tắt API. Bật lại, API nhận hai sự kiện. Queue tạm bị xóa khi mất chủ có thể làm mất tin chưa nhận.

## Ảnh minh chứng

| Tên ảnh | Nội dung | Trạng thái |
|---|---|---|
| `anh/B1-powershell.png` | PowerShell khởi động RabbitMQ | Đã lưu |
| `anh/B1-overview.png` | RabbitMQ Overview hiện hostname MSSV | Đã lưu |
| `anh/Bước 1 – Tạo solution và ba project.png` | Ba project trong solution và build thành công | Đã thêm vào README |
| `anh/Bước 2 – Hợp đồng chung.png` | MSSV, 5 routing key và EventId | Đã thêm vào README |
| `anh/Bước 3 – Publisher khai báo topic exchange.png` | Phần 2, Bước 3: Publisher khai báo topic exchange `demo.events` | Đã thêm vào README |
| `anh/Bước 3 – RabbitMQ nhận kết nối Publisher.png` | Phần 2, Bước 3: RabbitMQ nhận kết nối từ EventPublisher | Đã thêm vào README |
| `anh/B2.png` | PubSubDemo: kiểm tra subscriber/routing | Chưa bổ sung |
| `anh/B3.png` | PubSubDemo: chống trùng hoặc phiên bản event | Chưa bổ sung |
| [anh/B4.png](anh/B4.png) | Bốn cửa sổ PowerShell, ảnh ghép | Đã thêm vào README |
| `anh/B5.png` | EduSubmit: luồng SignalR end-to-end | Chưa bổ sung |
| [Bước 9 – B6](anh/Bước%209%20–%20B6%20–%20requests.http%20ca%205%20Graded.png) | Phản hồi ca 5 `200 Graded` | Đã thêm vào README |
| `anh/Bước 4 – Grading.Worker nhận job và chấm (chưa phát sự kiện).png` | Worker nhận job, chấm xong và ACK | Đã thêm vào README |
| [anh/B7.png](anh/B7.png) | BT1 Analytics.Worker, ảnh chụp PowerShell | Đã thêm vào README |

Ảnh PT1–PT4 được liệt kê trong bảng phá thử phía trên. Chỉ đổi trạng thái thành hoàn tất sau khi ảnh thật đã được lưu và kết quả khớp với nội dung mô tả.

## Ghi chú Git

Commit từng mốc nhỏ theo hướng dẫn: B0, P1–P7, E1–E9 và phần PT/bài tập. Chưa có commit hoặc push nào được thực hiện cho README này.

