# Bài 7 · Event-driven và Pub/Sub với RabbitMQ

Trần Trung Dũng · dtc245200478 · CNTT K23D

## Chuẩn bị

Dùng .NET 10 và Docker Desktop. Từ PowerShell, khởi động RabbitMQ rồi mở [trang quản trị](http://localhost:15672) bằng tài khoản guest / guest.

```powershell
docker run -d --name edusubmit-rabbitmq --hostname rmq-dtc245200478 --rm -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
```

Các hàng đợi bền chỉ giữ được dữ liệu khi còn container này. Chạy `docker stop edusubmit-rabbitmq` sau buổi thực hành sẽ xóa container do tùy chọn `--rm`.

## Chạy hai ví dụ

### 1. PubSubDemo

Trong [PubSubDemo](PubSubDemo), chạy `dotnet build` một lần. Mở bốn terminal ở cùng thư mục, mỗi cửa sổ một lệnh. Đợi ba subscriber báo đang nghe rồi mới chạy publisher.

```powershell
dotnet run --no-build --project src/EventSubscriber -- "order.*"
dotnet run --no-build --project src/EventSubscriber -- "user.*"
dotnet run --no-build --project src/EventSubscriber -- "#"
dotnet run --no-build --project src/EventPublisher
```

Mỗi mẫu dùng một hàng đợi exclusive, tự xóa khi ngắt kết nối. Hai tiến trình chạy cùng mẫu sẽ tranh cùng tên hàng đợi. Để thử thêm, chạy từng lệnh dưới đây trong terminal của publisher.

```powershell
dotnet run --no-build --project src/EventPublisher -- order.created 3
dotnet run --no-build --project src/EventPublisher -- v2
dotnet run --no-build --project src/EventPublisher -- dup
dotnet run --no-build --project src/EventPublisher -- order.created.v2
```

Chế độ `v2` giữ khóa `order.created` và thêm trường `Priority` vào JSON. Subscriber đọc được `EVT-0478-9fb9af` với phiên bản 2.0 vì bộ giải mã bỏ qua thuộc tính lạ. Lệnh cuối thay đổi chính routing key. Để lặp lại PT1, mở thêm subscriber với đối số `"order.#"` trước khi phát.

### 2. EduSubmit 7.3

Trong [EventDrivenNotificationSystem](EventDrivenNotificationSystem), chạy `dotnet build`. Mỗi lệnh sau dùng một terminal riêng. Chờ các dịch vụ báo sẵn sàng và hai subscriber đã bind rồi chạy máy khách.

```powershell
dotnet run --no-build --project src/Submission.Api
dotnet run --no-build --project src/Notification.Api
dotnet run --no-build --project src/Grading.Worker
dotnet run --no-build --project src/Analytics.Worker
dotnet run --no-build --project src/Submission.RealtimeClient
```

API nhận bài ở cổng 5200. Hub nằm tại `http://localhost:5300/hubs/submissions`. Dùng Ctrl+C để dừng từng tiến trình. Analytics.Worker là phần mở rộng, có thể bỏ qua khi chỉ thử luồng chính.

### 3. Kiểm thử HTTP

Mở [requests.http](EventDrivenNotificationSystem/requests.http) và gửi lần lượt khi ba dịch vụ chính đang chạy. Đặt `@id` theo phản hồi của ca 3. Bài đầu tiên sau mỗi lần khởi động Submission.Api có mã `478 × 100 + 1 = 47801`. Nếu đã chạy máy khách, lần nộp kế tiếp là 47802. Chờ worker chấm xong trước ca 5.

Có thể chạy cả 9 ca với PowerShell 7 bằng `pwsh -File ./Test-Requests.ps1` từ thư mục EventDrivenNotificationSystem. [Script](EventDrivenNotificationSystem/Test-Requests.ps1) đọc từng yêu cầu trong cùng tệp, lấy mã trả về ở ca 3, chờ thông báo tối đa 15 giây và dừng nếu kết quả sai.

| Ca | Kết quả kiểm tra |
|---|---|
| 1–2 | Cả hai trả 200. Dịch vụ thông báo trả `student = dtc245200478`. |
| 3 | 202 Accepted, có Location và `statusUrl` cùng trỏ đến `/api/submissions/47801`. |
| 4 | 200 Processing ở cổng 5200, kể cả khi gửi lại sau ca 5. |
| 5 | 200 Graded ở cổng 5300, điểm 8. |
| 6–7 | Hai truy vấn mã 99999 đều trả 404. |
| 8 | JSON bị thiếu giá trị trả 400. |
| 9 | Hub trả 200, có connectionId và các phương thức truyền dữ liệu. |

## Minh chứng chạy trên máy

Các ảnh chụp toàn màn hình khi chạy trên Windows. Trang kiểm thử cục bộ hiển thị đầu ra của từng tiến trình .NET trong các ô riêng, kèm lệnh chạy, thư mục và mã commit tại thời điểm kiểm tra. B6 mở song song trong VS Code tệp `requests.http` và đầu ra của `Test-Requests.ps1`. Màu đỏ và xanh là màu so sánh hai tệp. [Ảnh kiểm tra HTTP riêng](anh/B6-http.png) cho thấy cùng kết quả ở lần chạy trước. Thanh tác vụ đang ẩn, thời gian lấy từ log ứng dụng và trang quản trị RabbitMQ. B4, B6 và B7 là các lần khởi động riêng.

| Bước | Kết quả | Ảnh |
|---|---|---|
| B1 | RabbitMQ 3.13.7, node `rabbit@rmq-dtc245200478`, ban đầu có 7 exchange mặc định và 0 queue. | ![B1](anh/B1.png) |
| B2 | Publisher phát 5 sự kiện. `order.*` nhận 3, `user.*` nhận 2, `#` nhận 5. | ![B2](anh/B2.png) |
| B3 | Exchange `demo.events` loại topic, durable, có 3 binding. | ![B3](anh/B3.png) |
| B4 | Máy khách nhận kết quả 8 điểm của bài 47801 qua SignalR sau 2 giây. | ![B4](anh/B4.png) |
| B5 | Hai kết nối `Grading.Worker-dtc245200478` và `Notification.Api-dtc245200478` cùng ở trạng thái running. | ![B5](anh/B5.png) |
| B6 | Cùng mã 47801 có trạng thái Processing ở API nhận bài và Graded ở API thông báo. | ![B6](anh/B6.png) |
| B7 | Analytics nhận sự kiện nộp bài lúc 09:25:33 và chấm xong lúc 09:25:35. | ![B7](anh/B7.png) |
| CD1 | Chạy lại sau phá thử. Đối chiếu kết quả qua SignalR, GET và tệp JSONL. | ![CD1](anh/CD1.png) |

## Dự đoán trước khi phá thử

| Ca | Thao tác | Dự đoán |
|---|---|---|
| PT1 | Phát `order.created.v2` | `order.*` không nhận. `order.#` và `#` nhận cùng mã sự kiện. |
| PT2 | Dừng Notification.Api sau khi đã bind, nộp hai bài rồi bật lại | Worker chấm cả hai. Hàng đợi thông báo có Ready 2, Consumers 0 rồi chuyển về Ready 0 khi dịch vụ đọc lại. |
| PT3 | Worker phát nhầm `submission.grade` | Worker vẫn báo đã phát. Máy khách không nhận được điểm trong 15 giây. |
| PT4 | Phát hai tin có cùng EventId, so sánh khi bật và tắt TryAdd | Khi bật chỉ xử lý một lần và ack cả hai. Khi tắt sẽ xử lý hai lần. |

## Kết quả phá thử

| Ca | Quan sát trên máy | Giải thích | Ảnh |
|---|---|---|---|
| PT1 | Lúc 09:20:39, `EVT-0478-580a8e` xuất hiện ở `order.#` và `#`. Cửa sổ `order.*` chỉ hiện dòng đang nghe. | Sau `order` còn hai từ `created` và `v2`. Dấu `*` khớp đúng một từ, còn `#` khớp từ 0 đến nhiều từ. | ![PT1](anh/PT1.png) |
| PT2 | Worker chấm 47802 lúc 09:23:15 và 47803 lúc 09:23:17. Hàng đợi có Ready 2, Consumers 0. Lúc 09:23:31 dịch vụ nhận đủ hai kết quả 8 điểm. Ready về 0, Consumers lên 1. | Hàng đợi thông báo đã bind trước khi dịch vụ dừng, không độc quyền và không tự xóa. RabbitMQ giữ bản sao khi mất consumer. Nếu chưa bind lần nào, exchange sẽ bỏ sự kiện như ở bước P4. | ![PT2a](anh/PT2a.png) ![PT2b](anh/PT2b.png) |
| PT3 | Worker phát `submission.grade` và ack 47801 lúc 09:24:03. Máy khách đợi từ 09:24:01 đến 09:24:16 rồi hết giờ. API thông báo trả 404. | Binding yêu cầu đúng `submission.graded`. Với `mandatory: false`, broker vẫn xác nhận đã nhận bản tin dù không có hàng đợi khớp. Không có thông báo để đẩy qua SignalR. | ![PT3](anh/PT3.png) |
| PT4 | Bật TryAdd, `EVT-0478-0f6a73` được xử lý một lần, lần sau in “Bo qua trung lap”. Tạm comment khối kiểm tra rồi chạy lại, `EVT-0478-601fe5` được xử lý hai lần. | Hai lần chạy dùng hai mã khác nhau. Trong mỗi lần chạy, hai bản phát dùng chung một mã. Thiếu kiểm tra có thể khiến một giao dịch được cộng tiền hai lần. | ![PT4a](anh/PT4a.png) ![PT4b](anh/PT4b.png) |

Đã khôi phục `submission.graded` ở worker và khối `TryAdd` ở subscriber sau khi thử.

## Ba câu giải thích

### 1. Sự kiện khác yêu cầu thế nào? Vì sao worker không gọi thẳng Notification.Api?

Khi gửi `GradingJobMessage`, API yêu cầu một worker chấm bài. Khi phát `submission.graded`, worker công bố kết quả đã có, gồm mã bài, người nộp, điểm và thời gian. Tại B4, máy khách được báo đã nhận bài lúc 09:22:07, sau đó nhận điểm qua SignalR lúc 09:22:09.

```mermaid
sequenceDiagram
    participant C as RealtimeClient
    participant A as Submission.Api
    participant R as RabbitMQ
    participant W as Grading.Worker
    participant N as Notification.Api
    C->>N: Kết nối /hubs/submissions
    C->>A: POST /api/submissions
    A->>R: edusubmit.grading.jobs (47801)
    A-->>C: 202 Processing, 47801
    C->>N: WatchSubmission(47801)
    R->>W: Giao job 47801
    W->>R: submission.graded (47801, 8)
    R-->>W: Xác nhận đã nhận sự kiện
    W->>R: Ack job
    R->>N: Bản sao từ hàng đợi thông báo
    N-->>C: SubmissionGraded cho nhóm submission:47801
    N->>R: Ack sự kiện
```

Worker chỉ cần tên exchange và routing key. Thêm Analytics không làm thay đổi mã chấm bài. Nếu worker gọi thẳng `POST :5300/notify`, nó phải biết địa chỉ dịch vụ, xử lý lỗi khi dịch vụ tắt và thêm lời gọi khi có nơi nhận mới. Trong PT2, dù bên nhận tắt, hai kết quả vẫn chờ sẵn trong hàng đợi đã bind.

### 2. Vì sao mỗi subscriber dùng hàng đợi riêng?

B2 có 5 tin phát nhưng tổng cộng 10 lượt nhận. Mã `EVT-0478-1192bf` xuất hiện ở cả `order.*` và `#` lúc 09:19:17. PT1 cho thấy cùng một khóa ba từ có thể khớp hai hàng đợi và bỏ qua hàng đợi còn lại. Mỗi hàng đợi giữ một bản và ack độc lập. Nếu dùng chung một hàng đợi như các worker ở Bài 6, các consumer sẽ chia nhau xử lý, một tin thường chỉ được giao cho một consumer tại một thời điểm.

### 3. Vì sao phát trước rồi mới ack? Nếu RabbitMQ giao lại thì sao?

Ack job trước khi phát có thể làm mất kết quả nếu worker dừng giữa hai bước. Worker ở đây chờ broker xác nhận publish, sau đó mới ack job. Nếu worker dừng sau publish và trước ack, RabbitMQ có thể giao lại job và tạo thêm một bản kết quả. Xác nhận publish cũng không bảo đảm có binding phù hợp như PT3 đã cho thấy.

Ở PT4a, `TryAdd` nhận ra mã `EVT-0478-0f6a73` đã gặp. Subscriber bỏ qua nghiệp vụ lần hai nhưng vẫn ack bản lặp. Ở PT4b, khi tắt kiểm tra, cùng mã `EVT-0478-601fe5` được xử lý hai lần. Với EduSubmit, MessageId của kết quả gắn với mã và thời điểm nộp gốc nên không đổi khi chấm lại cùng job. Các mã đã xử lý chỉ được lưu trong RAM. Để chống trùng qua lần khởi động lại, có thể lưu khóa duy nhất trong cơ sở dữ liệu cùng giao dịch cập nhật nghiệp vụ.

## Bài tập mở rộng và giới hạn

- **BT1** — [Analytics.Worker](EventDrivenNotificationSystem/src/Analytics.Worker/Program.cs) bind hàng đợi riêng `edusubmit.analytics.submission-events` vào hai khóa. Mỗi tiến trình đếm các MessageId khác nhau từ lúc khởi động. Submission.Api gửi job trước rồi phát `submission.received`. Hai lần gửi này chưa cùng một giao dịch nên có thể thiếu số liệu thống kê khi mất kết nối giữa hai lần gửi.
- **BT2** — Kết quả dừng và khởi động lại dịch vụ nằm ở PT2.
- **BT3** — [Notification.Api](EventDrivenNotificationSystem/src/Notification.Api/Program.cs) ghi mỗi kết quả thành một dòng trong `notifications.jsonl` tại thư mục chạy. Lỗi ghi tệp khiến consumer nack với `requeue: false`. Nếu đĩa đầy mà cứ trả tin lại hàng đợi, worker sẽ lặp lại cùng lỗi. Bản thực hành chưa cấu hình hàng đợi lưu tin lỗi nên tin bị từ chối sẽ bị bỏ. Tệp nhật ký chỉ sinh khi chạy và được loại khỏi Git.
- **Trạng thái** — Submission.Api chỉ lưu trạng thái tiếp nhận trong RAM. Để cập nhật thành Graded, có thể thêm hàng đợi riêng cho API này, bind `submission.graded` rồi cập nhật bản ghi theo mã bài. Khi máy khách kết nối SignalR muộn và lỡ thông báo, có thể dùng ca 5 để xem lại kết quả trong lúc Notification.Api vẫn chạy.
