# Bài 7 · Event-driven và pub/sub với RabbitMQ

**Trương Văn Đức Trung · dtc245200314 · CNTT K23D**

[Ảnh B1–B7](#anh) · [Phá thử PT1–PT4](#pt) · [Ba câu giải thích](#giai-thich) · [Chạy lại](#chay) · [BT1–BT4](#bt) · [requests.http](EventDrivenNotificationSystem/requests.http)

Trong lần chạy lúc **09:32:23 ngày 25/12/2026**, Submission.Api trả `202 Processing` cho bài **31401**. Hai giây sau, máy khách nhận **8 điểm** qua SignalR. Bốn tiến trình cùng ghi mã bài trong [ảnh B4](anh/B4.jpg).

<a id="anh"></a>
## 1. Ảnh các bước chạy

Mở từng ảnh để đọc ở kích thước gốc. Ảnh log chụp cửa sổ theo dõi gồm bốn cửa sổ con, mỗi cửa sổ đọc đầu ra của tiến trình hoặc tệp kết quả tương ứng. Thanh dưới hiển thị giờ hệ thống và mã Git. Ảnh quản trị là giao diện thật của RabbitMQ trong Chrome, kèm tên thư mục, mã Git và đồng hồ ở phía trên. Hai ảnh REST Client chụp trực tiếp trong VS Code. Ảnh chụp trọn cửa sổ ứng dụng nên không có thanh tác vụ Windows.

| Bước | Thao tác và kết quả đo được | Ảnh |
|---|---|---|
| B1 | Khởi động RabbitMQ 3.13.7 trên Windows. Overview hiện `rabbit@rmq-dtc245200314`, ban đầu có 7 exchange mặc định, 0 queue. Docker Desktop trên máy báo thiếu khóa cài đặt. Phiên này chạy `rabbitmq-server.bat` với `RABBITMQ_NODENAME`. Lệnh Docker trong ảnh là lệnh tương đương để chạy lại. | ![B1](anh/B1.jpg) |
| B2 | Mở ba subscriber rồi phát 5 sự kiện lên `demo.events`. `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. | ![B2](anh/B2.jpg) |
| B3 | Trong Exchanges → demo.events → Bindings có ba đích `demo.subscriber.order.star`, `demo.subscriber.user.star` và `demo.subscriber.hash`. | ![B3](anh/B3.jpg) |
| E3–E5 | Thử riêng trước khi có dịch vụ thông báo. Bài 31401 chờ tại queue với Ready 1, chưa có consumer. Worker mở sau vẫn chấm được 8 điểm. Khi ấy exchange sự kiện chưa có binding nên Notification.Api mở sau tra cứu trả 404. Sau phép thử khởi động lại API để bắt đầu phiên B4. | ![E3](anh/E3.jpg) |
| B4 | Nộp 31401, vào nhóm `submission:31401`, nhận `SignalR: submission 31401 da cham xong, score=8`. | ![B4](anh/B4.jpg) |
| B5 | Connections có `Grading.Worker-dtc245200314`, `Notification.Api-dtc245200314` và `Submission.Api-dtc245200314`. | ![B5](anh/B5.jpg) |
| B6 | Chạy các yêu cầu HTTP. Ca 2 cho biết `student` là `dtc245200314`. Ca 4 và 5 cùng hỏi mã 31401. Cả hai trả 200, lần lượt là Processing và Graded. Ca 3 tạo thêm bài 31402. | ![B6](anh/B6.jpg) ![REST ca 4](anh/B6-REST4.jpg) ![REST ca 5](anh/B6-REST5.jpg) |
| B7 · BT1 | Phát bài 31406. Analytics nhận `submission.received` lúc 09:36:49 rồi `submission.graded` lúc 09:36:51. Số nhận/chấm đổi từ 1/0 sang 1/1. Notification.Api vẫn báo điểm cho client. | ![B7](anh/B7.jpg) |
| CD1 | Mở hai client cùng lúc. Client A nhận 31407 lúc 09:37:03, client B nhận 31408 lúc 09:37:05. Mỗi client nhận đúng nhóm đăng ký. | ![CD1](anh/CD1.jpg) |

<a id="pt"></a>
## 2. Phá thử

Dự đoán lưu trước khi thử trong commit `67811a8`. Ảnh PT3 và PT4b chụp khi tạm thay đổi mã. Phiên bản nộp đã khôi phục khóa đúng và khối `TryAdd`.

| Ca và thao tác | Dự đoán trước khi chạy | Kết quả thực tế | Giải thích | Ảnh |
|---|---|---|---|---|
| PT1 · Thêm `order.#`, phát `order.created.v2` | `order.*` bỏ qua. `order.#` và `#` cùng nhận. | Lúc 09:28:30, `EVT-0314-fa88db` xuất hiện ở `order.#` và `#`. Cửa sổ `order.*` vẫn dừng ở 3 sự kiện trước đó. | Sau `order` còn hai từ. Dấu `*` khớp đúng một từ, dấu `#` khớp từ không đến nhiều từ. | ![PT1](anh/PT1.jpg) |
| PT2 · Tắt Notification.Api sau khi đã bind, gửi hai bài | Hai sự kiện chờ và được nhận khi dịch vụ trở lại. | Worker chấm 31403 lúc 09:34:39 và 31404 lúc 09:34:41. Ready 2, Unacked 0, Consumers 0. Bật lại lúc 09:35:18, nhận đủ cả hai, Ready 0, Consumers 1. Hai GET cùng trả 200 Graded, điểm 8. | Queue thông báo bền, không tự xóa, binding vẫn còn. Lúc worker phát đã có nơi giữ sự kiện. | ![PT2a](anh/PT2a.jpg) ![PT2b](anh/PT2b.jpg) |
| PT3 · Tạm đổi khóa thành `submission.grade` | Worker phát được nhưng client chờ hết 15 giây. | Bài 31405 nộp lúc 09:35:42. Worker in `Da phat event submission.grade` lúc 09:35:44. Lúc 09:35:57 client báo hết giờ, tra thông báo trả 404. | Thiếu chữ d nên không khớp binding. Khi `mandatory=false`, exchange vẫn có thể xác nhận đã tiếp nhận một bản tin không có đích. | ![PT3](anh/PT3.jpg) |
| PT4 · Chạy `dup` có và không có khối `TryAdd` | Có kiểm tra thì xử lý một lần. Bỏ kiểm tra thì xử lý hai lần. | 09:28:42, cùng mã `EVT-0314-83e4d6` được nhận rồi báo `Bo qua trung lap`. 09:29:08, mã `EVT-0314-a17aad` được xử lý hai lần, bộ đếm tăng lên 2. | Hai lần chạy sinh hai mã khác nhau. Trong từng lần, hai bản có cùng EventId. Nếu bỏ kiểm tra, một đơn hàng có thể bị ghi nhận thanh toán hai lần. | ![PT4a](anh/PT4a.jpg) ![PT4b](anh/PT4b.jpg) |

### Kiểm tra thêm

- **Chưa có subscriber.** Lúc 09:26:31 phát ba `order.created`. Exchange ghi nhận ba lần phát, số queue bằng 0. Những subscriber kết nối lúc 09:27:04 chỉ nhận lô mới lúc 09:27:07.
- **Tương thích phiên bản.** `v2` giữ routing key `order.created` và thêm trường `Priority` vào JSON. Bên nhận cũ vẫn đọc được `EVT-0314-0e90b2` với phiên bản 2.0. PT1 thay đổi chính routing key nên kết quả khác.
- **Lỗi cấu hình.** Mở thêm một `order.*` gặp 405 RESOURCE_LOCKED do queue độc quyền. Khai báo lại `demo.events` là fanout gặp 406 PRECONDITION_FAILED do khác loại. Sau khi dừng broker, publisher báo BrokerUnreachableException. Chạy lại khi đã phục hồi `TryAdd`, mã `EVT-0314-818dea` được xử lý một lần.

![Kiểm tra 405, 406, dừng broker và chống trùng](anh/P3.jpg)

<a id="giai-thich"></a>
## 3. Ba câu giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao worker không gọi thẳng Notification.Api?

Khi nộp bài, máy khách yêu cầu một API cụ thể tiếp nhận và chờ câu trả lời. Job trên `edusubmit.grading.jobs` yêu cầu một worker làm việc chấm. Ngược lại, `submission.graded` mô tả việc đã xảy ra và mang sẵn mã bài, sinh viên, điểm và giờ chấm. Worker chỉ cần biết exchange và hợp đồng sự kiện. Trong PT2, dịch vụ thông báo tắt mà worker vẫn hoàn thành hai bài.

~~~mermaid
sequenceDiagram
    participant C as RealtimeClient
    participant A as Submission.Api
    participant Q as RabbitMQ
    participant W as Grading.Worker
    participant N as Notification.Api
    C->>N: Kết nối SignalR
    C->>A: POST bài của dtc245200314
    A->>Q: Gửi job 31401
    A-->>C: 202 Processing lúc 09:32:23
    C->>N: WatchSubmission(31401)
    Q->>W: Giao job
    W->>Q: submission.graded, 31401, điểm 8
    Q-->>W: Publisher confirm
    W-->>Q: ACK job
    Q->>N: Giao sự kiện qua queue thông báo
    N-->>C: SubmissionGraded lúc 09:32:25
~~~

### 2. Vì sao mỗi subscriber cần queue riêng?

Trong Bài 6, nhiều worker đọc chung một queue để chia tải. Ở đây một đơn hàng có thể cần cả dịch vụ đơn hàng và bên thống kê. B2 cho thấy `EVT-0314-a4b502` xuất hiện ở cả `order.*` và `#`. Năm sự kiện sinh ra 3 + 2 + 5 = 10 lượt nhận. PT1 cho thấy mỗi queue có thể chọn mẫu khác nhau. Nếu các dịch vụ chung queue thì dịch vụ nhận trước có thể lấy mất thông điệp mà dịch vụ khác cũng cần.

### 3. Vì sao phát trước, ack sau? Xử lý giao lại thế nào?

Nếu ack job trước rồi mất điện trước lúc phát, job đã bị xóa và kết quả chưa đi đâu cả. Worker đợi broker xác nhận lần phát rồi mới ack. Nếu worker dừng giữa hai bước, job có thể được chấm lại. PT4 cho thấy phải nhận diện bản trùng trước khi tạo tác dụng phụ. Demo dùng EventId. Notification.Api dùng mã bài trong phiên. Analytics tách hai tập mã cho hai loại sự kiện. Các tập này chỉ ở bộ nhớ. Khi triển khai thật cần khóa duy nhất bền vững và ghi dấu đã xử lý cùng giao dịch với thay đổi nghiệp vụ. Cờ giao lại không thay thế kiểm tra này.

<a id="chay"></a>
## 4. Chạy lại từ thư mục Bai7

Cần .NET SDK 10, RabbitMQ có plugin Management và VS Code với REST Client nếu muốn bấm Send Request. Có thể mở hai tệp `.slnx` trong Visual Studio hỗ trợ .NET 10. Ví dụ PowerShell dưới đây dùng các cửa sổ cùng đứng ở thư mục `Bai7`.

### Khởi động

Nếu đã chạy broker cục bộ, bỏ qua Docker. Khi dùng Docker, chọn **một** trong hai cách khởi động dưới đây. Chờ [Overview](http://localhost:15672/) hoạt động, dùng tài khoản thực hành cục bộ `guest` / `guest`.

~~~powershell
docker compose up -d --wait
# Hoặc chạy riêng
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200314 --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
~~~

~~~powershell
dotnet build PubSubDemo/PubSubDemo.slnx
dotnet build EventDrivenNotificationSystem/EventDrivenNotificationSystem.slnx
~~~

### PubSubDemo

Ba dòng đầu chạy ở ba cửa sổ khác nhau. Đợi thấy `Bind` cả ba lần, kiểm tra [Bindings](http://localhost:15672/#/exchanges/%2F/demo.events), sau đó chạy publisher ở cửa sổ thứ tư.

~~~powershell
dotnet run --no-build --project PubSubDemo/src/EventSubscriber -- "order.*"
dotnet run --no-build --project PubSubDemo/src/EventSubscriber -- "user.*"
dotnet run --no-build --project PubSubDemo/src/EventSubscriber -- "#"
dotnet run --no-build --project PubSubDemo/src/EventPublisher
~~~

~~~powershell
# PT1, chạy subscriber ở cửa sổ mới rồi mới phát
dotnet run --no-build --project PubSubDemo/src/EventSubscriber -- "order.#"
dotnet run --no-build --project PubSubDemo/src/EventPublisher -- order.created.v2

# Phiên bản JSON 2.0, sau đó PT4
dotnet run --no-build --project PubSubDemo/src/EventPublisher -- v2
dotnet run --no-build --project PubSubDemo/src/EventPublisher -- dup
~~~

Để lặp PT4b, dừng các subscriber rồi tạm chú thích toàn bộ khối `if (!seen.TryAdd(...))` trong [EventSubscriber](PubSubDemo/src/EventSubscriber/Program.cs). Chạy lại `order.*` **bỏ `--no-build`** và phát `dup`. Sau thử nghiệm, khôi phục khối kiểm tra và build lại.

### EduSubmit 7.3

Chạy lần lượt từng dòng ở một cửa sổ riêng. Đợi Notification.Api báo `dang nghe` để chắc chắn queue thông báo đã bind. Lần đầu, nếu muốn thống kê ngay từ bài đầu tiên, khởi động Analytics trước client.

~~~powershell
dotnet run --no-build --project EventDrivenNotificationSystem/src/Submission.Api
dotnet run --no-build --project EventDrivenNotificationSystem/src/Notification.Api
dotnet run --no-build --project EventDrivenNotificationSystem/src/Grading.Worker
dotnet run --no-build --project EventDrivenNotificationSystem/src/Analytics.Worker
dotnet run --no-build --project EventDrivenNotificationSystem/src/Submission.RealtimeClient
~~~

Bốn số cuối `0314` được chuyển thành số 314. Mỗi phiên API cấp mã đầu tiên là 314 × 100 + 1 = **31401**. Điểm dựa trên số ký tự sau khi bỏ khoảng trắng hai đầu, từ 80 được 10 điểm, từ 40 được 8, từ 12 được 6, ngắn hơn được 3.

Mở [requests.http](EventDrivenNotificationSystem/requests.http). Đặt `@id` bằng mã vừa nhận nếu muốn thử một bài khác. Trong ảnh, ca 4 và 5 tra bài 31401 do client nộp, ca 3 tạo thêm 31402. Đợi khoảng hai giây rồi tra 31402 cũng được 8 điểm.

| Ca | Thử nghiệm | HTTP đã đo |
|---|---|---|
| 1, 2 | Trạng thái Submission.Api và Notification.Api | 200, 200 |
| 3 | POST bài hợp lệ | 202 kèm statusUrl |
| 4, 5 | Trạng thái nhận bài và kết quả thông báo | 200 Processing, 200 Graded |
| 6, 7 | Tra mã chưa có 99999 ở hai API | 404, 404 |
| 8, 9 | JSON hỏng, thiếu answerText | 400, 400 |
| 10 | Thương lượng kết nối SignalR | 200 |

**PT2.** Dừng riêng Notification.Api bằng Ctrl+C. Gửi ca 3 hai lần. Chờ worker in hai dòng đã chấm rồi xem [Queues](http://localhost:15672/#/queues). Bật lại Notification.Api, tra từng mã bằng ca 5.

**PT3.** Dừng Grading.Worker. Trong [Program.cs](EventDrivenNotificationSystem/src/Grading.Worker/Program.cs), tạm đặt `const string routingKey = "submission.grade";`, chạy lại worker không kèm `--no-build`. Chạy client và chờ 15 giây. Dừng worker, trả lại `SubmissionGradedRoutingKey`, build lại và thử với mã mới.

<a id="bt"></a>
## 5. Bài tập mở rộng

- **BT1.** [Analytics.Worker](EventDrivenNotificationSystem/src/Analytics.Worker/Program.cs) bind `edusubmit.analytics.submission-events` với hai khóa chính xác. Thêm một lần phát `submission.received` tại Submission.Api. Worker chấm và dịch vụ thông báo không phải biết địa chỉ Analytics. Xem ảnh B7.
- **BT2.** Thí nghiệm ngừng và mở lại dịch vụ thông báo chính là PT2 trong bảng trên.
- **BT3.** Mỗi kết quả hợp lệ mới được ghi thành một dòng trong `EventDrivenNotificationSystem/src/Notification.Api/notifications.jsonl` trước khi gửi SignalR. Nhật ký sinh lúc chạy nên được bỏ qua trong Git. Phiên thử lưu được các mã 31401, 31402, 31403, 31404, 31406, 31407, 31408. Thiếu 31405 vì PT3. Nếu thao tác ghi tệp thất bại, subscriber nack với `requeue=false`. Khi đĩa đầy, trả lại ngay sẽ tạo vòng lặp lỗi. Bản này chưa cấu hình hàng đợi lưu thư lỗi (DLQ), nên thông điệp bị loại. Trong hệ thống thực nên có DLQ và cảnh báo để xử lý lại sau.
- **BT4.** [RestComparison](EventDrivenNotificationSystem/src/RestComparison/Program.cs) là worker đối chứng chạy một job và dịch vụ nhận HTTP giản lược. Khi không có dịch vụ ở cổng 5300, POST thất bại với HttpRequestException. Worker nack, trả job và dừng. Khi bật dịch vụ rồi chạy lại, cùng mã 31401 của phiên thử riêng được giao lại với `redelivered=True`, POST trả 200 và worker ack.

![BT4](anh/BT4.jpg)

| So sánh | Gọi REST trực tiếp | Pub/sub |
|---|---|---|
| Thêm Analytics nhận điểm | Phải thêm lời gọi, cấu hình nơi nhận và xử lý lỗi ở worker. | Không sửa dòng nào của worker chấm. Analytics tự bind queue. |
| Notification tắt | POST lỗi, cần thử lại và có thể phải chấm lại như BT4. | Queue đã bind giữ sự kiện chờ như PT2. |
| Worker phụ thuộc | Địa chỉ, giao thức, thời gian phản hồi của từng nơi nhận. | Broker, exchange, khóa định tuyến và hợp đồng sự kiện. |

Muốn chạy BT4, giữ Submission.Api, dừng Grading.Worker và Notification.Api, đợi queue công việc trống rồi gửi một lần ca 3. Thử `once` trước. Mở `listen` ở một cửa sổ khác, sau đó thử lại `once`.

~~~powershell
dotnet run --no-build --project EventDrivenNotificationSystem/src/RestComparison -- once
dotnet run --no-build --project EventDrivenNotificationSystem/src/RestComparison -- listen
dotnet run --no-build --project EventDrivenNotificationSystem/src/RestComparison -- once
~~~

**Giới hạn.** API và dịch vụ thông báo giữ trạng thái tra cứu trong RAM, không đọc lại JSONL khi khởi động. Queue bền giữ các tin chưa ack. Khởi động lại API khi còn bài đang chờ có thể làm trùng mã. Các lần gửi job và sự kiện nhận bài chưa gộp thành giao dịch. Để API cũng trả Graded, có thể cho API đăng ký `submission.graded` bằng một queue bền riêng rồi cập nhật trạng thái theo mã. Cách này không cần worker gọi ngược API.
