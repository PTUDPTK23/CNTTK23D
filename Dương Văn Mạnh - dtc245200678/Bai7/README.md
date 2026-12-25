# Bài 7 – Event-Driven và Pub/Sub với RabbitMQ

- **Sinh viên:** Dương Văn Mạnh
- **MSSV:** `dtc245200678`
- **4 số cuối MSSV:** `0678` → `SubmissionId` bắt đầu từ `67801`, `EventId` dạng `EVT-0678-xxxxxx`
- **RabbitMQ Node:** `rabbit@rmq-dtc245200678`

---

## 1. Cấu trúc thư mục

- `PubSubDemo/` (Phần 2):
  - `src/EventContracts`: `StudentInfo` (`dtc245200678`), `EventNames.Exchange = "demo.events"`, `RoutingKeys`, `DemoEvent`.
  - `src/EventPublisher`: Phát sự kiện vào topic exchange `demo.events` (hỗ trợ chế độ mặc định 5 sự kiện, `dup`, `v2`, và routing key tùy ý).
  - `src/EventSubscriber`: Tạo hàng đợi riêng (`exclusive: true, autoDelete: true`), bind theo pattern (`order.*`, `user.*`, `#`, `order.#`), chống xử lý trùng bằng `ConcurrentDictionary`.
- `EventDrivenNotificationSystem/` (Phần 3 & Phần 5):
  - `src/EduSubmit.Contracts`: `StudentInfo`, `MessagingNames`, các record thông điệp & sự kiện (`GradingJobMessage`, `SubmissionReceivedEvent`, `SubmissionGradedEvent`, `SubmissionNotification`, ...).
  - `src/Submission.Api` (cổng `5200`): Nhận `POST /api/submissions`, đẩy job vào `edusubmit.grading.jobs`, phát thêm sự kiện `submission.received` (BT1), trả `202 Accepted`.
  - `src/Grading.Worker`: Lắng nghe `edusubmit.grading.jobs`, chấm bài (2 giây), phát `submission.graded` lên exchange `edusubmit.submission.events` rồi mới `BasicAckAsync`.
  - `src/Notification.Api` (cổng `5300`):
    - `BackgroundService` nghe hàng đợi bền `edusubmit.notifications.submission-graded` bind `submission.graded`.
    - Lưu thông báo vào `NotificationStore`, ghi dòng JSON vào `notifications.jsonl` (BT3), đẩy thông báo qua SignalR hub `/hubs/submissions` tới nhóm `submission:{id}`.
  - `src/Submission.RealtimeClient`: Kết nối SignalR tới `Notification.Api`, nộp bài qua REST tới `Submission.Api`, gọi `WatchSubmission(id)` và chờ sự kiện `SubmissionGraded`.
  - `src/Analytics.Worker` (BT1): Dịch vụ thứ ba độc lập, tạo hàng đợi riêng `edusubmit.analytics.submission-events` bind `submission.received` và `submission.graded`, thống kê số bài đã nhận và số bài đã chấm.
  - `requests.http`: 9 ca kiểm thử HTTP/SignalR với `@id = 67801`.
- `anh/`: Thư mục lưu ảnh chụp màn hình nộp bài (`B1.png`–`B7.png`, `PT1.png`, `PT2a.png`, `PT2b.png`, `PT3.png`, `PT4a.png`, `PT4b.png`).

---

## 2. Hướng dẫn chạy nhanh

### Khởi động RabbitMQ mang MSSV
```powershell
docker run --name edusubmit-rabbitmq --hostname rmq-dtc245200678 --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```
Trang quản trị: `http://localhost:15672` (`guest` / `guest`).

### Chạy Phần 2 – `PubSubDemo` (trong `PubSubDemo/`)
```powershell
dotnet run --project src/EventSubscriber -- "order.*"
dotnet run --project src/EventSubscriber -- "user.*"
dotnet run --project src/EventSubscriber -- "#"
dotnet run --project src/EventPublisher
```

### Chạy Phần 3 & BT1 – `EventDrivenNotificationSystem` (trong `EventDrivenNotificationSystem/`)
```powershell
dotnet run --project src/Submission.Api
dotnet run --project src/Notification.Api
dotnet run --project src/Grading.Worker
dotnet run --project src/Analytics.Worker
dotnet run --project src/Submission.RealtimeClient
```

---

## 3. Kết quả kiểm thử tiêu biểu

- **P0-1 / P0-2:** RabbitMQ overview hiển thị `rabbit@rmq-dtc245200678`, các exchange mặc định `(AMQP default), amq.direct, amq.fanout, amq.headers, amq.match, amq.rabbitmq.trace, amq.topic`.
- **P3-4 (lệch loại exchange):** Khai báo `demo.events` kiểu `fanout` khi đã tồn tại kiểu `topic` → RabbitMQ từ chối với `406 PRECONDITION_FAILED`.
- **P6 (3 / 2 / 5):** `order.*` nhận 3 (`order.created`, `order.paid`, `order.shipped`), `user.*` nhận 2 (`user.registered`, `user.updated`), `#` nhận đủ 5 bản sao có cùng `EventId` (`EVT-0678-xxxxxx`).
- **P7-1 (`-- dup`):** Lần 1 `Nhan: EVT-0678-42ea03`, lần 2 `Bo qua trung lap: EVT-0678-42ea03`.
- **P7-2 (`-- v2`):** Sự kiện v2.0 có thêm trường `Priority`, subscriber cũ vẫn `Deserialize` thành công (`v2.0 - Don hang moi (phien ban 2.0, co Priority)`).
- **P7-3 (2 subscriber `order.*`):** Cửa sổ thứ 2 lỗi `405 RESOURCE_LOCKED - cannot obtain exclusive access to locked queue 'demo.subscriber.order.star'`.
- **E8 (SignalR end-to-end):**
  - Client nộp `67801` lúc `08:39:54` (`status=Processing`), nhận thông báo SignalR lúc `08:39:56` (`score=8`).
- **`requests.http` (Ca 1–9):**
  - Ca 1 (`GET 5200/`): `200` (`Submission.Api (Bai 7) [dtc245200678] dang chay.`)
  - Ca 2 (`GET 5300/`): `200` (`{"service":"Notification.Api","student":"dtc245200678","status":"running"}`)
  - Ca 3 (`POST /api/submissions`): `202` (`{"submissionId":67801,"status":"Processing","statusUrl":"/api/submissions/67801"}`)
  - Ca 4 (`GET 5200/api/submissions/67801`): `200` (`{"submissionId":67801,"status":"Processing"}`)
  - Ca 5 (`GET 5300/api/submissions/67801/notifications` sau 3s): `200` (`score: 8, status: "Graded"`)
  - Ca 6 (`GET 5300/.../99999/notifications`): `404`
  - Ca 7 (`GET 5200/.../99999`): `404`
  - Ca 8 (JSON hỏng): `400`
  - Ca 9 (`POST 5300/hubs/submissions/negotiate?negotiateVersion=1`): `200` (có `connectionId` và 3 transports)

---

## 4. Phần 4 – Phá thử PT1–PT4

### PT1 – Wildcard `*` và `#` với `order.created.v2`
- **Dự đoán trước khi chạy:** `order.created.v2` có 3 từ ngăn bằng dấu chấm. Mẫu `order.*` chỉ khớp `order.` theo sau bởi **đúng 1 từ** nên không nhận; mẫu `order.#` khớp `order.` theo sau bởi **0 hoặc nhiều từ** nên sẽ nhận được sự kiện.
- **Kết quả thật:**
  - `EventPublisher -- order.created.v2` phát `EVT-0678-11e35d`.
  - Cửa sổ `order.*`: không in dòng `Nhan` nào.
  - Cửa sổ `order.#`: in `[dtc245200678] [08:40:54] Nhan: EVT-0678-11e35d [order.created.v2] v1.0 - Su kien order.created.v2 #1`.
- **Giải thích:** Trong Topic exchange của RabbitMQ, `*` đại diện cho **đúng 1 từ**, còn `#` đại diện cho **0 hoặc nhiều từ** (các từ phân tách bởi dấu `.`). Vì `order.created.v2` có 2 từ sau `order.` (`created.v2`), chỉ `order.#` khớp.

### PT2 – Tắt `Notification.Api`, gửi Ca 3 hai lần rồi bật lại
- **Dự đoán trước khi chạy:** `Grading.Worker` không báo lỗi vì nó chỉ phát sự kiện lên exchange `edusubmit.submission.events` mà không gọi trực tiếp `Notification.Api`. Vì hàng đợi `edusubmit.notifications.submission-graded` là hàng đợi bền (`durable: true, autoDelete: false`) đã được bind sẵn, 2 sự kiện chấm xong sẽ nằm chờ trong hàng đợi này (`Ready = 2, Consumers = 0`), và khi bật lại `Notification.Api` thì dịch vụ sẽ nhận và xử lý ngay cả 2 sự kiện.
- **Kết quả thật:**
  - `Grading.Worker` chấm lần lượt `67801` và `67802` bình thường, không có lỗi.
  - Trên hàng đợi `edusubmit.notifications.submission-graded`: `Consumers = 0`, `Ready = 2` (do giao diện/API quản trị cập nhật chậm ~5 giây).
  - Khi khởi động lại `Notification.Api`, dịch vụ nhận ngay cả `67801` và `67802` (`Nhan event submission.graded: submission 67801 score=8` và `submission 67802 score=8`).
- **Giải thích:** Khác với `P4-3` (exchange chưa có hàng đợi nào bind nên sự kiện bị mất hẳn), ở đây `Notification.Api` đã tạo sẵn hàng đợi bền và bind vào exchange từ trước. Khi `Notification.Api` tắt, exchange vẫn chép bản sao sự kiện vào hàng đợi bền để giữ lại; khi dịch vụ bật lại thì consumer đọc tiếp các sự kiện còn tồn.

### PT3 – Sửa sai routing key ở `Grading.Worker` thành `"submission.grade"` (thiếu chữ `d`)
- **Dự đoán trước khi chạy:** `Grading.Worker` vẫn chấm bài và phát sự kiện không báo lỗi (vì `mandatory: false`), nhưng không có binding nào khớp `"submission.grade"` nên sự kiện bị bỏ đi. `Notification.Api` không nhận được gì và `Submission.RealtimeClient` sẽ chờ hết 15 giây rồi báo quá giờ.
- **Kết quả thật:**
  - Worker in `[dtc245200678] [08:41:51] Da cham submission 67801: score=8. Da phat event submission.graded.`, không có lỗi.
  - `Notification.Api` chỉ có dòng kết nối SignalR theo dõi `submission:67801`, không nhận được event nào.
  - Client sau 15 giây in `[dtc245200678] Qua thoi gian cho thong bao SubmissionGraded.`.
- **Giải thích:** Vì publish đặt `mandatory: false`, RabbitMQ âm thầm loại bỏ thông điệp không khớp binding nào. Routing key là hợp đồng giữa bên phát và bên nhận; lệch một ký tự làm mất liên kết giữa hai dịch vụ mà không sinh exception. *(Đã sửa lại `MessagingNames.SubmissionGradedRoutingKey` sau khi thử xong.)*

### PT4 – Chống xử lý trùng (`processedIds`) với `-- dup`
- **Dự đoán trước khi chạy:** Khi còn khối `if (!processedIds.TryAdd(...))`, sự kiện đầu được nhận, sự kiện thứ 2 cùng `EventId` bị bỏ qua và ack. Khi comment bỏ khối này, cả 2 lần gửi cùng `EventId` đều được xử lý và in `Nhan`.
- **Kết quả thật:**
  - **PT4a (có khối chống trùng):**
    - `[08:42:43] Nhan: EVT-0678-f0a5e5 [order.paid] v1.0 - Thanh toan don hang (lan 1)`
    - `[08:42:43] Bo qua trung lap: EVT-0678-f0a5e5`
  - **PT4b (đã comment khối chống trùng):**
    - `[08:43:15] Nhan: EVT-0678-cb7919 [order.paid] v1.0 - Thanh toan don hang (lan 1)`
    - `[08:43:15] Nhan: EVT-0678-cb7919 [order.paid] v1.0 - Thanh toan don hang (lan 2 - TRUNG)`
- **Giải thích:** RabbitMQ đảm bảo giao tin **ít nhất một lần** (*at-least-once*), nên cùng một `EventId` có thể được giao lại. Nếu không có cơ chế **idempotency** (nhớ `EventId` đã xử lý), với sự kiện `"đã thanh toán"` trong hệ thống thật, bên nhận có thể trừ tiền khách hàng 2 lần, cộng điểm/số dư 2 lần hoặc tạo 2 hóa đơn/đơn giao hàng cho cùng một giao dịch. *(Đã bỏ comment khôi phục code sau khi thử xong.)*

---

## 5. Phần 5 – Bài tập & Thảo luận

### BT1: `Analytics.Worker` (dịch vụ thứ ba)
- Thêm `SubmissionReceivedRoutingKey = "submission.received"`, `AnalyticsQueue = "edusubmit.analytics.submission-events"`, và `SubmissionReceivedEvent` vào `EduSubmit.Contracts/Messages.cs`.
- `Submission.Api` sau khi đẩy job sẽ phát thêm sự kiện `submission.received` lên exchange `edusubmit.submission.events` (không biết ai nhận).
- `Grading.Worker` và `Notification.Api` không cần sửa đổi cho BT1.
- `Analytics.Worker` tạo hàng đợi riêng `edusubmit.analytics.submission-events` bind hai routing key `submission.received` và `submission.graded`. Kết quả chạy thật:
  ```text
  [dtc245200678] Analytics.Worker dang nghe submission.received + submission.graded
  [dtc245200678] Nhan Ctrl+C de dung worker.
  [dtc245200678] [08:44:43] submission.received  {"SubmissionId":67801,"AssignmentId":1,"StudentId":"dtc245200678","ReceivedAt":"2026-12-25T01:44:42.8592286+00:00"}
  [dtc245200678]   Thong ke: da nhan 1 bai, da cham 0 bai
  [dtc245200678] [08:44:45] submission.graded  {"SubmissionId":67801,"AssignmentId":1,"StudentId":"dtc245200678","Score":8,"Status":"Graded","GradedAt":"2026-12-25T01:44:44.99738+00:00"}
  [dtc245200678]   Thong ke: da nhan 1 bai, da cham 1 bai
  ```

### BT3: Ghi nhật ký `notifications.jsonl` trong `Notification.Api`
- Trong `RabbitMqGradedEventSubscriber`, mỗi khi nhận `SubmissionGradedEvent`, `Notification.Api` ghi một dòng JSON vào `src/Notification.Api/notifications.jsonl` bằng `File.AppendAllTextAsync`.
- Nếu ghi tệp lỗi, catch exception và gọi `BasicNackAsync(..., requeue: false)`.
- **Vì sao không để `requeue: true`?** Nếu để `requeue: true` khi nguyên nhân lỗi là lỗi cố định hoặc môi trường (ví dụ thiếu quyền ghi tệp, ổ đĩa đầy, đường dẫn sai hoặc JSON lỗi), RabbitMQ sẽ đẩy lại đúng thông điệp đó về đầu hàng đợi và giao lại ngay lập tức cho consumer, tạo ra **vòng lặp tin độc (poison-message loop)** làm treo/ngốn CPU và chặn các tin hợp lệ phía sau. Dùng `requeue: false` (và trong hệ thống thật kết hợp Dead-Letter Exchange – DLX) giúp loại tin lỗi ra khỏi luồng chính để xử lý riêng.

### Thảo luận mở rộng (E6-5)
- **Muốn `Submission.Api` đổi trạng thái `Processing` → `Graded` mà không để worker gọi API:**
  - Vì mọi kết quả chấm đã được `Grading.Worker` phát lên topic exchange `edusubmit.submission.events` với routing key `submission.graded`, `Submission.Api` chỉ cần đóng vai trò một **subscriber nữa**: thêm một `BackgroundService` trong `Submission.Api` tự tạo hàng đợi riêng (ví dụ `edusubmit.submissions.submission-graded`), bind vào `submission.graded`, khi nhận được `SubmissionGradedEvent` thì cập nhật trạng thái trong `SubmissionStore` từ `Processing` sang `Graded` (hoặc lưu kèm điểm). Như vậy `Grading.Worker` vẫn hoàn toàn không biết `Submission.Api` hay `Notification.Api` tồn tại.

---

## 6. Ghi chú ảnh chụp nộp bài (`anh/`)
Nếu cần nộp bộ ảnh giao diện VS Code & trình duyệt RabbitMQ, hãy mở VS Code chạy lại các cửa sổ tương ứng và lưu vào thư mục `anh/`:
- `B1.png`: PowerShell chạy `docker run ... --hostname rmq-dtc245200678` + trang Overview RabbitMQ có `rabbit@rmq-dtc245200678`.
- `B2.png`: 4 cửa sổ terminal `PubSubDemo` (`order.*`, `user.*`, `#`, `EventPublisher`).
- `B3.png`: Trang quản trị RabbitMQ tab Exchanges → `demo.events` → bảng Bindings (3 dòng).
- `B4.png`: 4 cửa sổ `EduSubmit` (`Submission.Api`, `Notification.Api`, `Grading.Worker`, `Submission.RealtimeClient` với mã `67801`).
- `B5.png`: Tab Connections có `Grading.Worker-dtc245200678` và `Notification.Api-dtc245200678`.
- `B6.png`: VS Code mở `requests.http` bên trái và phản hồi Ca 5 (`200`, `"status": "Graded"`, `67801`) bên phải.
- `B7.png`: Cửa sổ `Analytics.Worker` in đủ `submission.received` và `submission.graded` với mã bài `67801`.
- `PT1.png`, `PT2a.png`, `PT2b.png`, `PT3.png`, `PT4a.png`, `PT4b.png`: Ảnh minh họa 4 ca phá thử.
